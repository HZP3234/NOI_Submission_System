// 客户端 TCP 连接服务（运行在后台线程）
using System.Net.Sockets;
using Google.Protobuf;
using NOI_Common.Net;
using NOI_Common.Proto;

namespace NOI_Client;

public class ClientService
{
    private TcpClient?     _tcp;
    private NetworkStream? _stream;
    private bool           _running;
    private readonly object _sendLock = new();

    // 状态
    public bool   Connected    { get; private set; }
    public string ServerIp     { get; set; } = "127.0.0.1";
    public int    ServerPort   { get; set; } = 9527;
    public string Phase        { get; private set; } = "未连接";
    public string TicketId     { get; set; } = "";
    public string Name         { get; set; } = "";
    public string SeatNo       { get; set; } = "";
    public string ExamRoom     { get; set; } = "";
    public ProblemInfo? ProblemInfo { get; private set; }

    // 答题文件提交状态追踪
    public bool AnswerSubmitted { get; private set; } = false;

    // 事件
    public event Action<string>?                       OnPhaseChanged;
    public event Action<string>?                       OnNoticeReceived;
    public event Action<StudentLoginResp>?             OnLoginResult;
    public event Action<PushProblemPackageReq>?        OnPackageReceived;
    public event Action<PushProblemInfoReq>?           OnProblemInfoReceived;
    public event Action<PushUnpackPwdReq>?             OnPwdReceived;
    public event Action<CheckAnswerResp>?              OnCheckResult;
    public event Action<UploadAnswerResp>?             OnUploadResult;
    public event Action<bool, string>?                 OnConnectionChanged;
    /// <summary>服务端心跳 ACK 中携带的剩余秒数（-1=未开始，0=结束）</summary>
    public event Action<int>?                          OnTimerSync;
    /// <summary>电子签名上传结果</summary>
    public event Action<UploadSignatureResp>?          OnSignatureUploadResult;
    /// <summary>壁纸设置命令（参数：考号、姓名、考场、座位号）</summary>
    public event Action<string, string, string, string>? OnWallpaperCommand;
    /// <summary>磁盘清理命令（参数：目标目录路径）</summary>
    public event Action<string>? OnCleanDiskCommand;

    private System.Timers.Timer _hbTimer = new(5000);

    public void Connect()
    {
        Task.Run(() =>
        {
            try
            {
                _tcp    = new TcpClient();
                _tcp.Connect(ServerIp, ServerPort);
                _stream = _tcp.GetStream();
                Connected = true;
                _running  = true;
                OnConnectionChanged?.Invoke(true, $"已连接 {ServerIp}:{ServerPort}");

                _hbTimer.Elapsed += (_, _) => SendHeartbeat();
                _hbTimer.Start();

                ReceiveLoop();
            }
            catch (Exception ex)
            {
                Connected = false;
                OnConnectionChanged?.Invoke(false, $"连接失败：{ex.Message}");
            }
        });
    }

    public void Disconnect()
    {
        _running = false;
        _hbTimer.Stop();
        try { _tcp?.Close(); } catch { }
        Connected = false;
    }

    // ── 心跳
    private void SendHeartbeat()
    {
        if (!Connected) return;
        var device = DeviceHelper.GetLocalDevice();
        var msg = new HeartbeatMsg
        {
            Ip       = device.Ip,
            Mac      = device.Mac,
            Hostname = device.HostName,
            TicketId = TicketId,
            Name     = Name,
            SeatNo   = SeatNo,
            ExamRoom = ExamRoom,
            Phase    = Phase
        };
        SendRaw(MsgType.Heartbeat, HeartbeatSerializer.Serialize(msg));
    }

    // ── 登录
    public void Login(string ticketId, string idLast4)
    {
        var req = new StudentLoginReq
        {
            Header      = DeviceHelper.MakeHeader(),
            TicketId    = ticketId,
            IdCardLast4 = idLast4
        };
        SendRaw(MsgType.StudentLogin, req.ToByteArray());
    }

    // ── 答题检查请求
    public void CheckAnswer(Student student)
    {
        var req = new CheckAnswerReq { Header = DeviceHelper.MakeHeader(), Student = student };
        SendRaw(MsgType.CheckAnswer, req.ToByteArray());
    }

    // ── 上传答题文件（手动/提前交卷时调用）
    public void UploadAnswer(Student student, AnswerInfoTable table, string zipPath)
    {
        var content = File.ReadAllBytes(zipPath);
        var req = new UploadAnswerReq
        {
            Header      = DeviceHelper.MakeHeader(),
            Student     = student,
            AnswerTable = table,
            FileContent = Google.Protobuf.ByteString.CopyFrom(content),
            FileName    = $"{student.TicketId}.zip",
            IsAutoSubmit = false  // 手动提交
        };
        Task.Run(() => SendRaw(MsgType.UploadAnswer, req.ToByteArray()));
    }

    // ── 自动上传答题文件（时间到自动提交）
    public void UploadAnswerAuto(Student student, AnswerInfoTable table, string zipPath)
    {
        if (AnswerSubmitted) return;  // 防止重复提交
        var content = File.ReadAllBytes(zipPath);
        var req = new UploadAnswerReq
        {
            Header      = DeviceHelper.MakeHeader(),
            Student     = student,
            AnswerTable = table,
            FileContent = Google.Protobuf.ByteString.CopyFrom(content),
            FileName    = $"{student.TicketId}.zip",
            IsAutoSubmit = true  // 自动提交标记
        };
        AnswerSubmitted = true;
        Task.Run(() => SendRaw(MsgType.UploadAnswer, req.ToByteArray()));
    }

    // ── 上传电子签名（签名单独上传）
    public void UploadSignature(string ticketId, byte[] signatureImage)
    {
        var req = new UploadSignatureReq
        {
            Header = DeviceHelper.MakeHeader(),
            TicketId = ticketId,
            SignatureImage = Google.Protobuf.ByteString.CopyFrom(signatureImage)
        };
        Task.Run(() => SendRaw(MsgType.UploadSignature, req.ToByteArray()));
    }

    // ── 接收循环
    private void ReceiveLoop()
    {
        try
        {
            while (_running)
            {
                var (type, payload) = TcpFrame.Receive(_stream!);
                Dispatch(type, payload);
            }
        }
        catch (Exception ex) when (_running)
        {
            Console.WriteLine($"[ReceiveLoop] {ex.Message}");
        }
        finally
        {
            Connected = false;
            _running  = false;
            _hbTimer.Stop();
            OnConnectionChanged?.Invoke(false, "连接已断开");
        }
    }

    private void Dispatch(MsgType type, byte[] payload)
    {
        switch (type)
        {
            case MsgType.HeartbeatAck:
            {
                var ack = HeartbeatSerializer.DeserializeAck(payload);
                if (ack == null) break;
                Phase = ack.Phase;
                OnPhaseChanged?.Invoke(ack.Phase);
                if (!string.IsNullOrEmpty(ack.NoticeText))
                    OnNoticeReceived?.Invoke(ack.NoticeText);
                // 同步倒计时（无论是否有效都触发，让 UI 层决策）
                OnTimerSync?.Invoke(ack.ExamRemainingSeconds);
                break;
            }
            case MsgType.StudentLoginAck:
            {
                var resp = StudentLoginResp.Parser.ParseFrom(payload);
                if (resp.Status == Status.Success)
                {
                    TicketId    = resp.Student.TicketId;
                    Name        = resp.Student.Name;
                    SeatNo      = resp.Student.SeatNo;
                    ExamRoom    = resp.Student.ExamRoomId;
                    ProblemInfo = resp.Problem;
                }
                OnLoginResult?.Invoke(resp);
                break;
            }
            case MsgType.PushPackage:
            {
                var req = PushProblemPackageReq.Parser.ParseFrom(payload);
                OnPackageReceived?.Invoke(req);
                break;
            }
            case MsgType.PushProblemInfo:
            {
                var req = PushProblemInfoReq.Parser.ParseFrom(payload);
                ProblemInfo = req.Info;
                OnProblemInfoReceived?.Invoke(req);
                break;
            }
            case MsgType.PushUnpackPwd:
            {
                var req = PushUnpackPwdReq.Parser.ParseFrom(payload);
                OnPwdReceived?.Invoke(req);
                break;
            }
            case MsgType.CheckAnswerAck:
            {
                var resp = CheckAnswerResp.Parser.ParseFrom(payload);
                OnCheckResult?.Invoke(resp);
                break;
            }
            case MsgType.UploadAnswerAck:
            {
                var resp = UploadAnswerResp.Parser.ParseFrom(payload);
                // 如果服务器返回 ANSWER_ALREADY_RECEIVED，更新本地状态
                if (resp.Common.Status == Status.AnswerAlreadyReceived)
                {
                    AnswerSubmitted = true;
                }
                OnUploadResult?.Invoke(resp);
                break;
            }
            case MsgType.UploadSignatureAck:
            {
                var resp = UploadSignatureResp.Parser.ParseFrom(payload);
                OnSignatureUploadResult?.Invoke(resp);
                break;
            }
            case MsgType.ServerCommand:
            {
                var cmd = ServerCommandMsg.Parser.ParseFrom(payload);
                if (cmd.Type == ServerCommandMsg.Types.CmdType.PushWallpaper && cmd.Wallpaper != null)
                {
                    var wp = cmd.Wallpaper;
                    OnWallpaperCommand?.Invoke(wp.TicketId, wp.Name, wp.ExamRoom, wp.SeatNo);
                }
                else if (cmd.Type == ServerCommandMsg.Types.CmdType.CleanDisk && cmd.Clean != null)
                {
                    OnCleanDiskCommand?.Invoke(cmd.Clean.WorkDisk);
                }
                break;
            }
        }
    }

    private void SendRaw(MsgType type, byte[] payload)
    {
        if (_stream == null || !Connected) return;
        lock (_sendLock)
        {
            try { TcpFrame.Send(_stream, type, payload); }
            catch { Connected = false; }
        }
    }
}
