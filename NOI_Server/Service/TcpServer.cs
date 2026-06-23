// 服务端 TCP 监听器 — 管理所有客户端连接、心跳、消息分发
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Google.Protobuf;
using NOI_Common.Net;
using NOI_Common.Proto;

namespace NOI_Server;

/// <summary>已连接的客户端会话</summary>
public class ClientSession
{
    public string        SessionId  { get; } = Guid.NewGuid().ToString("N")[..12];
    public TcpClient     Client     { get; }
    public NetworkStream Stream     { get; }
    public string        Ip         { get; set; } = "";
    public string        Mac        { get; set; } = "";   // MAC 地址（心跳中获取）
    public string        Hostname   { get; set; } = "";
    public string        TicketId   { get; set; } = "";
    public string        Name       { get; set; } = "";
    public string        SeatNo     { get; set; } = "";
    public string        ExamRoom   { get; set; } = "";
    public string        Phase      { get; set; } = "已连接";
    public DateTime      LastHb     { get; set; } = DateTime.Now;
    public bool          IsAlive    { get; set; } = true;

    /// <summary>答题文件是否已提交（防重复接收：时间到自动上传后考生不能再手动上传）</summary>
    public bool AnswerSubmitted { get; set; } = false;
    /// <summary>电子签名是否已上传</summary>
    public bool SignatureUploaded { get; set; } = false;
    /// <summary>答题文件保存路径（用于关联签名）</summary>
    public string AnswerFilePath { get; set; } = "";

    private readonly object _lock = new();

    public ClientSession(TcpClient client)
    {
        Client = client;
        Stream = client.GetStream();
        Ip     = (client.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString() ?? "";
    }

    /// <summary>线程安全发送</summary>
    public void Send(MsgType type, byte[] payload)
    {
        lock (_lock)
        {
            try { TcpFrame.Send(Stream, type, payload); }
            catch { IsAlive = false; }
        }
    }
}

/// <summary>服务端 TCP 服务器（单例运行于后台线程）</summary>
public class TcpServer
{
    public const int Port = 9527;

    private TcpListener?  _listener;
    private bool          _running;
    private string        _currentPhase   = "未激活";
    private string        _pendingNotice  = "";
    /// <summary>当前考试剩余秒数（由 MainForm 每秒更新；-1 表示未启动）</summary>
    public int ExamRemainingSeconds { get; set; } = -1;

    // 全局考场安排（导入后写入，只读查询）
    private List<Student> _students = new();
    private readonly object _studentsLock = new();

    // 当前下发的 ProblemInfo（供登录时随 ACK 一起下发）
    private ProblemInfo? _problemInfo;

    // 在线会话表（key = Guid，支持同一 IP 多设备）
    public ConcurrentDictionary<string, ClientSession> Sessions { get; } = new();
    // 考生登录映射（key = ticketId，value = sessionId）—— 保证一个考生只在一台设备登录
    private readonly ConcurrentDictionary<string, string> _ticketSessionMap = new();
    private readonly object _ticketMapLock = new();

    // 事件：UI 刷新
    public event Action? OnClientsChanged;
    public event Action<string, string, string, string, string, DateTime>? OnClientUpdated; // ip,host,id,name,seat,hbTime

    // ── 数据库（服务端 SQLite）
    private ServerDb? _db;

    public void Start(ServerDb db)
    {
        _db      = db;
        _running = true;
        _listener = new TcpListener(IPAddress.Any, Port);
        _listener.Start();
        Task.Run(AcceptLoop);
    }

    /// <summary>
    /// 广播磁盘清理命令并等待客户端完成，然后关闭服务端
    /// </summary>
    public async Task StopWithDiskCleanAsync()
    {
        // 1. 广播清理命令
        if (Sessions.Count > 0)
        {
            BroadcastCleanDisk();
            Console.WriteLine("[Server] 等待客户端完成磁盘清理...");
            await Task.Delay(3000); // 等待客户端执行清理（缩短到3秒）
        }
        // 2. 主动关闭所有客户端连接，避免 HandleSession 卡在 Receive 上
        StopAllSessions();
        // 3. 停止监听器
        Stop();
    }

    /// <summary>
    /// 主动关闭所有客户端连接
    /// </summary>
    private void StopAllSessions()
    {
        foreach (var session in Sessions.Values.ToList())
        {
            try
            {
                session.IsAlive = false;
                session.Client.Close();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[StopAllSessions] 关闭连接失败: {ex.Message}");
            }
        }
        Sessions.Clear();
        Console.WriteLine("[Server] 所有客户端连接已关闭");
    }

    public void Stop()
    {
        _running = false;
        _listener?.Stop();
    }

    public void SetPhase(string phase)
    {
        _currentPhase = phase;
        BroadcastHeartbeatAck();
    }

    public void SetProblemInfo(ProblemInfo info) => _problemInfo = info;

    public void SetNotice(string text)
    {
        _pendingNotice = text;
        BroadcastHeartbeatAck();
        // 发送一次后清空
        _pendingNotice = "";
    }

    public void LoadStudents(List<Student> students)
    {
        lock (_studentsLock) { _students = students; }
    }

    // ── 服务端广播（心跳 ACK）
    private void BroadcastHeartbeatAck()
    {
        var ack = new HeartbeatAckMsg
        {
            Phase      = _currentPhase,
            NoticeText = _pendingNotice,
            ServerTime = DateTime.Now.ToString("HH:mm:ss"),
            ExamRemainingSeconds = ExamRemainingSeconds
        };
        var data = HeartbeatSerializer.SerializeAck(ack);
        foreach (var session in Sessions.Values)
            session.Send(MsgType.HeartbeatAck, data);
    }

    // ── 向指定会话或广播发送试题包（大文件，逐个发）
    public async Task BroadcastPackageAsync(byte[] fileBytes, ProblemPackage meta)
    {
        var req = new PushProblemPackageReq
        {
            Header      = new Header { SeqId = Guid.NewGuid().ToString("N")[..8] },
            Pkg         = meta,
            FileContent = Google.Protobuf.ByteString.CopyFrom(fileBytes)
        };
        var data = req.ToByteArray();
        foreach (var session in Sessions.Values)
        {
            await Task.Run(() => session.Send(MsgType.PushPackage, data));
        }
    }

    // ── 广播解压密码（同时广播题目名称和个数）
    public void BroadcastPwd(string pwd, string workRoot, int problemCount = 0, List<string>? problemNames = null)
    {
        // 1. 广播密码
        var pwdReq  = new PushUnpackPwdReq { Header = new Header { SeqId = "srv" }, Pwd = new PwdInfo { UnpackPwd = pwd, PwdSavePath = workRoot } };
        var pwdData = pwdReq.ToByteArray();
        foreach (var s in Sessions.Values) s.Send(MsgType.PushUnpackPwd, pwdData);

        // 2. 同步广播题目信息（ProblemInfo）
        if (problemCount > 0)
        {
            var info = _problemInfo ?? new ProblemInfo();
            info.ProblemCount = problemCount;

            // 填充题目名称列表
            info.ProblemNames.Clear();
            if (problemNames != null && problemNames.Count > 0)
                info.ProblemNames.AddRange(problemNames);
            else
                info.ProblemNames.AddRange(Enumerable.Range(1, problemCount).Select(i => $"problem{i}"));

            _problemInfo = info;

            var infoReq  = new PushProblemInfoReq { Header = new Header { SeqId = "srv" }, Info = info };
            var infoData = infoReq.ToByteArray();
            foreach (var s in Sessions.Values) s.Send(MsgType.PushProblemInfo, infoData);
        }
    }

    // ════════════════════════ 连接接收循环 ════════════════════════
    private async Task AcceptLoop()
    {
        while (_running)
        {
            try
            {
                var client = await _listener!.AcceptTcpClientAsync();
                client.NoDelay    = true;
                client.ReceiveTimeout = 30_000;
                var session = new ClientSession(client);
                Sessions[session.SessionId] = session;
                OnClientsChanged?.Invoke();
                _ = Task.Run(() => HandleSession(session));
            }
            catch when (!_running) { break; }
            catch (Exception ex)
            {
                Console.WriteLine($"[Accept] {ex.Message}");
            }
        }
    }

    // ════════════════════════ 单客户端消息处理 ════════════════════════
    private void HandleSession(ClientSession session)
    {
        try
        {
            while (session.IsAlive && _running)
            {
                var (type, payload) = TcpFrame.Receive(session.Stream);
                switch (type)
                {
                    case MsgType.Heartbeat:
                        HandleHeartbeat(session, payload);
                        break;
                    case MsgType.StudentLogin:
                        HandleLogin(session, payload);
                        break;
                    case MsgType.CheckAnswer:
                        HandleCheckAnswer(session, payload);
                        break;
                    case MsgType.UploadAnswer:
                        HandleUpload(session, payload);
                        break;
                    case MsgType.UploadSignature:
                        HandleSignatureUpload(session, payload);
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Session {session.Ip}] 断开: {ex.Message}");
        }
        finally
        {
            session.IsAlive = false;
            Sessions.TryRemove(session.SessionId, out _);
            // 清理考生登录映射（仅当该映射仍指向本会话时才清理，防止误删新登录）
            if (!string.IsNullOrEmpty(session.TicketId))
            {
                lock (_ticketMapLock)
                {
                    if (_ticketSessionMap.TryGetValue(session.TicketId, out var sid) && sid == session.SessionId)
                        _ticketSessionMap.TryRemove(session.TicketId, out _);
                }
            }
            try { session.Client.Close(); } catch { }
            OnClientsChanged?.Invoke();
        }
    }

    // ── 心跳处理
    private void HandleHeartbeat(ClientSession session, byte[] data)
    {
        var msg = HeartbeatSerializer.DeserializeMsg(data);
        if (msg == null) return;

        session.Ip       = msg.Ip;
        session.Mac      = msg.Mac;
        session.Hostname = msg.Hostname;
        session.TicketId = msg.TicketId;
        session.Name     = msg.Name;
        session.SeatNo   = msg.SeatNo;
        session.ExamRoom = msg.ExamRoom;
        session.Phase    = msg.Phase;
        session.LastHb   = DateTime.Now;

        // 回 ACK
        var ack = new HeartbeatAckMsg
        {
            Phase      = _currentPhase,
            NoticeText = _pendingNotice,
            ServerTime = DateTime.Now.ToString("HH:mm:ss"),
            ExamRemainingSeconds = ExamRemainingSeconds
        };
        session.Send(MsgType.HeartbeatAck, HeartbeatSerializer.SerializeAck(ack));
        // 发一次就清
        _pendingNotice = "";

        OnClientsChanged?.Invoke();
    }

    // ── 登录处理
    private void HandleLogin(ClientSession session, byte[] data)
    {
        var req = StudentLoginReq.Parser.ParseFrom(data);
        var resp = new StudentLoginResp { Header = new Header { SeqId = req.Header?.SeqId ?? "" } };

        // ── 检查该考生是否已在其他设备登录（一个考生只能在一台设备登录）──
        string? existingSid = null;
        lock (_ticketMapLock)
        {
            _ticketSessionMap.TryGetValue(req.TicketId, out existingSid);
        }
        if (!string.IsNullOrEmpty(existingSid) && existingSid != session.SessionId)
        {
            Console.WriteLine($"[登录] 考生 {req.TicketId} 已在设备 {existingSid} 登录，设备 {session.SessionId} 拒绝");
            resp.Status = Status.AlreadyLoggedIn;
            session.Send(MsgType.StudentLoginAck, resp.ToByteArray());
            return;
        }

        Student? found = null;
        lock (_studentsLock)
        {
            found = _students.FirstOrDefault(s =>
                s.TicketId == req.TicketId && s.IdCardLast4 == req.IdCardLast4);
        }

        if (found == null)
        {
            resp.Status = Status.AuthError;
        }
        else
        {
            // ── 设备绑定验证：检查该考生是否配置了设备绑定 ──
            if (found.BindDevice != null &&
                (!string.IsNullOrEmpty(found.BindDevice.Ip) ||
                 !string.IsNullOrEmpty(found.BindDevice.Mac) ||
                 !string.IsNullOrEmpty(found.BindDevice.HostName)))
            {
                var clientDevice = req.Header?.Device;
                var bind = found.BindDevice;
                var mismatches = new List<string>();

                // 验证 IP（如果配置了绑定）
                if (!string.IsNullOrEmpty(bind.Ip) &&
                    !string.Equals(session.Ip, bind.Ip, StringComparison.OrdinalIgnoreCase))
                {
                    mismatches.Add($"IP不匹配（当前:{session.Ip}，绑定:{bind.Ip}）");
                }

                // 验证 MAC（如果配置了绑定）
                if (!string.IsNullOrEmpty(bind.Mac) &&
                    !string.Equals(session.Mac, bind.Mac, StringComparison.OrdinalIgnoreCase))
                {
                    mismatches.Add($"MAC不匹配（当前:{session.Mac}，绑定:{bind.Mac}）");
                }

                // 验证主机名（如果配置了绑定）
                if (!string.IsNullOrEmpty(bind.HostName) &&
                    !string.Equals(session.Hostname, bind.HostName, StringComparison.OrdinalIgnoreCase))
                {
                    mismatches.Add($"主机名不匹配（当前:{session.Hostname}，绑定:{bind.HostName}）");
                }

                if (mismatches.Count > 0)
                {
                    Console.WriteLine($"[登录] 考生 {req.TicketId} 设备绑定校验失败: {string.Join(", ", mismatches)}");
                    resp.Status = Status.DeviceBindMismatch;
                    resp.Student = found;
                    session.Send(MsgType.StudentLoginAck, resp.ToByteArray());
                    return;
                }
            }

            resp.Status  = Status.Success;
            resp.Student = found;
            if (_problemInfo != null) resp.Problem = _problemInfo;

            // 记录映射
            lock (_ticketMapLock)
            {
                _ticketSessionMap[found.TicketId] = session.SessionId;
            }

            // 更新会话
            session.TicketId = found.TicketId;
            session.Name     = found.Name;
            session.SeatNo   = found.SeatNo;
            session.ExamRoom = found.ExamRoomId;

            // 记录登录
            _db?.RecordLogin(found.TicketId, session.Ip);

            // 登录成功后发送壁纸设置命令
            BroadcastWallpaper(session, found);
        }

        session.Send(MsgType.StudentLoginAck, resp.ToByteArray());
        OnClientsChanged?.Invoke();
    }

    // ── 广播壁纸设置命令给指定客户端
    private void BroadcastWallpaper(ClientSession session, Student student)
    {
        var cmd = new ServerCommandMsg
        {
            Header = new Header { SeqId = Guid.NewGuid().ToString("N")[..8] },
            Type = ServerCommandMsg.Types.CmdType.PushWallpaper,
            Wallpaper = new PushWallpaperCmd
            {
                TicketId = student.TicketId,
                Name = student.Name,
                ExamRoom = student.ExamRoomId,
                SeatNo = student.SeatNo
            }
        };
        var data = cmd.ToByteArray();
        session.Send(MsgType.ServerCommand, data);
        Console.WriteLine($"[壁纸] 已发送壁纸命令给考生 {student.TicketId}（{student.Name}）");
    }

    /// <summary>
    /// 向所有在线客户端广播磁盘清理命令（删除 D:\NOIP）
    /// </summary>
    public void BroadcastCleanDisk()
    {
        foreach (var session in Sessions.Values)
        {
            SendCleanDiskToSession(session);
        }
        Console.WriteLine($"[DiskCleaner] 已向 {Sessions.Count} 台客户端发送磁盘清理命令");
    }

    /// <summary>
    /// 向指定会话发送磁盘清理命令
    /// </summary>
    public void SendCleanDiskToSession(ClientSession session)
    {
        var cmd = new ServerCommandMsg
        {
            Header = new Header { SeqId = Guid.NewGuid().ToString("N")[..8] },
            Type = ServerCommandMsg.Types.CmdType.CleanDisk,
            Clean = new CleanDiskCmd
            {
                WorkDisk = @"D:\NOIP"
            }
        };

        var data = cmd.ToByteArray();
        session.Send(MsgType.ServerCommand, data);
        Console.WriteLine($"[DiskCleaner] 已向 {session.Ip} 发送磁盘清理命令");
    }

    // ── 答题检查
    private void HandleCheckAnswer(ClientSession session, byte[] data)
    {
        // 答题检查由客户端本地完成，服务端仅做记录确认
        var req  = CheckAnswerReq.Parser.ParseFrom(data);
        var resp = new CheckAnswerResp
        {
            Header = new Header { SeqId = req.Header?.SeqId ?? "" },
            Status = Status.Success
        };
        session.Send(MsgType.CheckAnswerAck, resp.ToByteArray());
    }

    // ── 上传处理（答题文件）
    private void HandleUpload(ClientSession session, byte[] data)
    {
        var req = UploadAnswerReq.Parser.ParseFrom(data);
        var resp = new UploadAnswerResp 
        { 
            Common = new CommonResp { Status = Status.Success },
            AnswerReceived = true
        };

        // ── 防重复接收：时间到自动上传后，不再接收考生手动上传的答题文件
        if (session.AnswerSubmitted)
        {
            Console.WriteLine($"[Upload] 考生 {req.Student.TicketId} 答题文件已上传，拒绝重复提交");
            resp.Common.Status = Status.AnswerAlreadyReceived;
            resp.Common.Msg = "答题文件已在考试结束时自动提交，请勿重复上传";
            resp.AnswerReceived = false;
            session.Send(MsgType.UploadAnswerAck, resp.ToByteArray());
            return;
        }

        // ── 检查是否已上传：若存在则删除旧记录（允许重新上传）
        if (_db?.HasUploaded(req.Student.TicketId) == true)
        {
            Console.WriteLine($"[Upload] 考号 {req.Student.TicketId} 已存在上传记录，删除旧记录允许重新上传");
            _db.DeleteUpload(req.Student.TicketId);
        }

        try
        {
            var savePath = SaveAnswerFile(req);
            session.AnswerSubmitted = true;
            session.AnswerFilePath = savePath;
            resp.Common.Msg = "上传成功";
            resp.SavePath = savePath;
            resp.AnswerReceived = true;
            _db?.RecordUpload(req.Student, savePath, req.AnswerTable, isAutoSubmit: req.IsAutoSubmit);
            Console.WriteLine($"[Upload] 考生 {req.Student.TicketId} 答题文件已保存: {savePath} (自动提交={req.IsAutoSubmit})");
            OnClientsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            resp.Common.Status = Status.Failed;
            resp.Common.Msg = ex.Message;
            resp.AnswerReceived = false;
        }

        session.Send(MsgType.UploadAnswerAck, resp.ToByteArray());
    }

    // ── 电子签名单独上传处理
    private void HandleSignatureUpload(ClientSession session, byte[] data)
    {
        var req = UploadSignatureReq.Parser.ParseFrom(data);
        var resp = new UploadSignatureResp { Common = new CommonResp { Status = Status.Success } };

        // 防重复：签名只能上传一次
        if (session.SignatureUploaded)
        {
            Console.WriteLine($"[Signature] 考生 {req.TicketId} 签名已上传，拒绝重复提交");
            resp.Common.Status = Status.SignatureUploaded;
            resp.Common.Msg = "电子签名已上传，请勿重复提交";
            session.Send(MsgType.UploadSignatureAck, resp.ToByteArray());
            return;
        }

        try
        {
            var savePath = SaveSignatureFile(req);
            session.SignatureUploaded = true;
            
            // 显式设置 Status=Success（确保 proto3 序列化时包含该字段）
            resp.Common.Status = Status.Success;
            resp.Common.Msg = "签名上传成功";
            resp.SavePath = savePath;

            // 更新数据库中的签名记录
            _db?.RecordSignature(req.TicketId, savePath);
            Console.WriteLine($"[Signature] 考生 {req.TicketId} 签名已保存: {savePath}");
            OnClientsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            resp.Common.Status = Status.Failed;
            resp.Common.Msg = $"保存失败: {ex.Message}";
            Console.WriteLine($"[Signature] 考生 {req.TicketId} 签名保存异常: {ex.Message}");
        }

        // 发送前打印调试信息
        Console.WriteLine($"[Signature] 发送响应 Status={(int)resp.Common.Status} Msg={resp.Common.Msg}");
        session.Send(MsgType.UploadSignatureAck, resp.ToByteArray());
    }

    private string SaveAnswerFile(UploadAnswerReq req)
    {
        // 按准考证号分类存放：D:\Submissions\{准考证号}\{准考证号}.zip
        var ticketId = req.Student?.TicketId ?? "unknown";
        
        // 调试日志：检查文件内容
        var fileContent = req.FileContent?.ToByteArray();
        if (fileContent == null || fileContent.Length == 0)
        {
            Console.WriteLine($"[File] 考生 {ticketId} 答题包内容为空！FileContent=null={req.FileContent == null}");
            throw new Exception("答题包内容为空，请检查客户端打包是否成功");
        }
        
        Console.WriteLine($"[File] 考生 {ticketId} 答题包大小: {fileContent.Length} bytes");
        
        var dir = Path.Combine(@"D:\Submissions", ticketId);
        Directory.CreateDirectory(dir);
        var zipPath = Path.Combine(dir, $"{ticketId}.zip");
        File.WriteAllBytes(zipPath, fileContent);
        
        // 验证文件写入成功
        if (File.Exists(zipPath))
        {
            var savedSize = new FileInfo(zipPath).Length;
            Console.WriteLine($"[File] 考生 {ticketId} 答题包已保存: {zipPath} (大小: {savedSize} bytes)");
        }
        else
        {
            Console.WriteLine($"[File] 考生 {ticketId} 答题包保存失败，文件不存在!");
        }
        return zipPath;
    }

    private string SaveSignatureFile(UploadSignatureReq req)
    {
        // 签名单独存放：与答题包同目录，命名为 {准考证号}_signature.png
        var ticketId = req.TicketId;
        var dir = Path.Combine(@"D:\Submissions", ticketId);
        Directory.CreateDirectory(dir);
        var sigFileName = $"{ticketId}_signature.png";
        var sigPath = Path.Combine(dir, sigFileName);
        File.WriteAllBytes(sigPath, req.SignatureImage.ToByteArray());
        Console.WriteLine($"[Signature] 考生 {ticketId} 签名已保存: {sigPath}");
        return sigPath;
    }
}
