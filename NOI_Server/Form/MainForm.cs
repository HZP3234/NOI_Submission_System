// 服务端主窗体业务逻辑
using System.Net;
using System.Security.Cryptography;
using NOI_Common.Proto;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using System.Net.Sockets;

namespace NOI_Server;

public partial class MainForm : Form
{
    private readonly TcpServer _server  = new();
    private ServerDb?          _db;
    private bool               _activated;
    private System.Windows.Forms.Timer _heartbeatTimer = new() { Interval = 5000 };
    private System.Windows.Forms.Timer _examTimer      = new() { Interval = 1000 };
    private TimeSpan _elapsed = TimeSpan.Zero;
    private TimeSpan _totalDuration = TimeSpan.FromHours(4.5);
    private TimeSpan _remaining = TimeSpan.Zero;
    private bool     _timerRunning;
    /// <summary>由「设置题目名称」子窗体写入；null 表示尚未设置，广播时自动按题号命名</summary>
    private List<string>? _problemNames;

    public MainForm()
    {
        InitializeComponent();
        WireEvents();
    }

    // ════════════════════════ 初始化事件绑定 ════════════════════════
    private void WireEvents()
    {
        btnActivateExam.Click        += OnActivate;
        btnImportExcel.Click         += OnImportExcel;
        btnSelectPackage.Click       += OnSelectPackage;
        btnCalcMd5.Click             += OnCalcMd5;
        btnDistributePackage.Click   += OnDistributePackage;
        btnSetProblemNames.Click     += OnSetProblemNames;
        btnBroadcastParams.Click     += OnBroadcastParams;
        btnStartTimer.Click          += OnStartTimer;
        btnStopTimer.Click           += OnStopTimer;
        btnRefreshClients.Click      += (_, _) => RefreshClientsGrid();
        btnRefreshSubmissions.Click  += (_, _) => RefreshSubmissionsGrid();
        btnSendNotice.Click          += OnSendNotice;
        btnSendCleanDisk.Click       += OnSendCleanDisk;
        btnExportSubmissions.Click   += OnExportSubmissions;

        btnPhasePackageReady.Click   += (_, _) => SetPhase("①包就绪");
        btnPhasePasswordSent.Click   += (_, _) => SetPhase("②密码已下发");
        btnPhaseRunning.Click        += (_, _) => SetPhase("③考试中");
        btnPhaseFinished.Click       += (_, _) => SetPhase("④考试结束");
        btnPhaseCollecting.Click     += (_, _) => SetPhase("⑤收卷中");
        btnPhaseCollected.Click      += (_, _) => SetPhase("⑥全部收完");

        _heartbeatTimer.Tick += (_, _) => RefreshClientsGrid();
        _examTimer.Tick      += OnExamTick;

        _server.OnClientsChanged += () => this.Invoke(() => { RefreshClientsGrid(); RefreshSubmissionsGrid(); });

        this.FormClosing += async (_, e) =>
        {
            e.Cancel = true;
            this.Enabled = false;
            try
            {
                await _server.StopWithDiskCleanAsync();
            }
            catch { }
            _db?.Dispose();
            e.Cancel = false;
            // 注意：这里不能调用 this.Close()，否则会触发无限递归
            // 设置 e.Cancel = false 后，窗口会继续正常关闭流程
        };
    }

    /// <summary>获取本机局域网IP地址</summary>
    private static string GetLocalIP()
    {
        try
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0);
            socket.Connect("8.8.8.8", 65530);
            var endPoint = socket.LocalEndPoint as IPEndPoint;
            return endPoint?.Address.ToString() ?? "127.0.0.1";
        }
        catch
        {
            // 回退：遍历网络接口
            var host = Dns.GetHostEntry(Dns.GetHostName());
            return host.AddressList
                .FirstOrDefault(ip => ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                ?.ToString() ?? "127.0.0.1";
        }
    }

    /// <summary>生成服务端配置文件供客户端读取</summary>
    private static void GenerateServerConfig(string serverIp)
    {
        // 写入到 NOI_Common 目录下（两个项目共享）
        var commonDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "NOI_Common"));
        Directory.CreateDirectory(commonDir);
        var configPath = Path.Combine(commonDir, "server.txt");
        File.WriteAllText(configPath, serverIp);
    }

    // ════════════════════════ 激活考试 ════════════════════════
    private void OnActivate(object? sender, EventArgs e)
    {
        if (_activated)
        {
            MessageBox.Show("考试已激活，请勿重复操作。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // 生成服务端配置文件
        var localIp = GetLocalIP();
        GenerateServerConfig(localIp);
        lblActivateStatus.Text = $"✔ 已激活（监听 TCP:{TcpServer.Port}，IP:{localIp}）";
        lblActivateStatus.ForeColor = System.Drawing.Color.Green;

        var dbPath = Path.Combine(AppContext.BaseDirectory, "Database", "exam.db");
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        _db = new ServerDb(dbPath);
        _server.Start(_db);

        _activated = true;
        lblGrpcStatus.Text          = $"TCP 服务状态：正在运行（端口 {TcpServer.Port}）";
        lblGrpcStatus.ForeColor     = System.Drawing.Color.Green;

        // 启用后续控件
        grpPackage.Enabled     = true;
        grpPassword.Enabled    = true;
        grpTimer.Enabled       = true;
        grpPhaseControl.Enabled= true;
        grpNotice.Enabled      = true;
        grpDiskClean.Enabled   = true;

        _heartbeatTimer.Start();
        SetPhase("①包就绪");
    }

    // ════════════════════════ 导入 Excel ════════════════════════
    private void OnImportExcel(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Filter = "Excel 文件|*.xlsx;*.xls",
            Title  = "选择考场安排 Excel"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var (students, msg) = ExcelImporter.Import(dlg.FileName);
        if (students.Count == 0)
        {
            lblImportStatus.Text      = $"⚠ {msg}";
            lblImportStatus.ForeColor = System.Drawing.Color.OrangeRed;
            return;
        }

        _db?.SaveStudents(students);
        _server.LoadStudents(students);

        lblImportStatus.Text      = $"✔ {msg}";
        lblImportStatus.ForeColor = System.Drawing.Color.Green;

        // 若尚未激活，提示先激活
        if (!_activated)
            lblActivateStatus.Text = "⚠ 请先激活考试再导入";
    }

    // ════════════════════════ 试题包管理 ════════════════════════
    private void OnSelectPackage(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Filter = "ZIP 压缩包|*.zip",
            Title  = "选择试题压缩包"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        txtPackagePath.Text   = dlg.FileName;
        lblPackageMd5.Text    = "MD5：未计算";
        lblPackageMd5.ForeColor = System.Drawing.Color.Gray;
        btnCalcMd5.Enabled    = true;
        btnDistributePackage.Enabled = false;
    }

    private void OnCalcMd5(object? sender, EventArgs e)
    {
        var path = txtPackagePath.Text;
        if (!File.Exists(path)) return;

        btnCalcMd5.Enabled = false;
        lblPackageMd5.Text = "计算中…";

        Task.Run(() =>
        {
            using var fs = File.OpenRead(path);
            var md5 = Convert.ToHexString(MD5.Create().ComputeHash(fs)).ToLower();
            this.Invoke(() =>
            {
                lblPackageMd5.Text      = $"MD5：{md5}";
                lblPackageMd5.ForeColor = System.Drawing.Color.DarkBlue;
                btnDistributePackage.Enabled = true;
                btnCalcMd5.Enabled    = false;
            });
        });
    }

    private void OnDistributePackage(object? sender, EventArgs e)
    {
        if (!_activated) { MessageBox.Show(this, "请先激活考试", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        var path = txtPackagePath.Text;
        if (!File.Exists(path)) return;

        var md5Text = lblPackageMd5.Text.Replace("MD5：", "").Trim();
        if (md5Text == "未计算" || md5Text == "计算中…")
        {
            MessageBox.Show("请先计算 MD5"); return;
        }

        btnDistributePackage.Enabled = false;
        lblDistributeStatus.Text     = "下发中…";

        Task.Run(async () =>
        {
            var fileBytes = File.ReadAllBytes(path);
            var meta = new ProblemPackage
            {
                FileName = Path.GetFileName(path),
                FileSize = fileBytes.Length,
                FileMd5  = md5Text,
                SavePath = @"D:\NOIP"
            };
            await _server.BroadcastPackageAsync(fileBytes, meta);

            this.Invoke(() =>
            {
                lblDistributeStatus.Text      = $"✔ 已下发至 {_server.Sessions.Count} 台机器";
                lblDistributeStatus.ForeColor = System.Drawing.Color.Green;
                SetPhase("①包就绪");
            });
        });
    }

    // ════════════════════════ 设置题目名称（子窗体）════════════════════════
    private void OnSetProblemNames(object? sender, EventArgs e)
    {
        // 先读题目个数，确保子窗体能生成正确行数
        if (!int.TryParse(txtProblemsNumber.Text.Trim(), out int count) || count <= 0)
        {
            MessageBox.Show("请先填写正确的试题个数，再设置题目名称。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new ProblemNamesForm(count, _problemNames);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            _problemNames = f.ProblemNames;
        }
    }

    // ════════════════════════ 密码广播 ════════════════════════
    private void OnBroadcastParams(object? sender, EventArgs e)
    {
        var pwd  = txtPackagePassword.Text.Trim();
        var number = txtProblemsNumber.Text.Trim();
        var root = txtWorkRoot.Text.Trim();
        var durationText = txtExamDuration.Text.Trim();
        
        if (string.IsNullOrEmpty(pwd))
        {
            MessageBox.Show("请输入解压密码"); return;
        }

        if (string.IsNullOrEmpty(number))
        {
            MessageBox.Show("请输入试题个数"); return;
        }

        if (!int.TryParse(number, out int problemCount) || problemCount <= 0)
        {
            MessageBox.Show("试题个数必须为正整数"); return;
        }

        // 解析考试时长
        if (!double.TryParse(durationText, out double hours) || hours <= 0 || hours > 24)
        {
            MessageBox.Show("考试时长必须是 0.1~24 小时之间的正数"); return;
        }
        _totalDuration = TimeSpan.FromHours(hours);

        // 使用子窗体设置的题目名称；未设置则自动生成 problem1..N
        List<string> problemNames = (_problemNames != null && _problemNames.Count > 0)
            ? _problemNames
            : Enumerable.Range(1, problemCount).Select(i => $"problem{i}").ToList();

        _server.BroadcastPwd(pwd, root, problemCount, problemNames);
        lblBroadcastStatus.Text      = $"✔ 广播完成）";
        lblBroadcastStatus.ForeColor = System.Drawing.Color.Green;
        SetPhase("②密码已下发");

        // 下发密码后自动开始考试计时
        StartExamTimer();
    }

    // ════════════════════════ 自动开始考试计时 ════════════════════════
    private void StartExamTimer()
    {
        if (_timerRunning) return;
        _timerRunning       = true;
        _elapsed            = TimeSpan.Zero;
        _remaining          = _totalDuration;
        _server.ExamRemainingSeconds = (int)_remaining.TotalSeconds;
        btnStartTimer.Enabled = false;
        btnStopTimer.Enabled  = true;
        lblTimerDisplay.ForeColor = System.Drawing.Color.DarkGreen;
        lblTimerDisplay.Text      = _remaining.ToString(@"hh\:mm\:ss");
        _examTimer.Start();
        SetPhase("③考试中");
    }

    // ════════════════════════ 考试计时器 ════════════════════════
    private void OnStartTimer(object? sender, EventArgs e)
    {
        // 手动开始计时（可配置时长，默认4.5小时）
        if (_timerRunning) return;
        _timerRunning       = true;
        _elapsed            = TimeSpan.Zero;
        _remaining          = _totalDuration;
        _server.ExamRemainingSeconds = (int)_remaining.TotalSeconds;
        btnStartTimer.Enabled = false;
        btnStopTimer.Enabled  = true;
        lblTimerDisplay.ForeColor = System.Drawing.Color.DarkGreen;
        lblTimerDisplay.Text      = _remaining.ToString(@"hh\:mm\:ss");
        _examTimer.Start();
        SetPhase("③考试中");
    }

    private void OnStopTimer(object? sender, EventArgs e)
    {
        _examTimer.Stop();
        _timerRunning         = false;
        _server.ExamRemainingSeconds = -1;
        btnStartTimer.Enabled = true;
        btnStopTimer.Enabled  = false;
        lblTimerDisplay.ForeColor = System.Drawing.Color.Gray;
        SetPhase("④考试结束");
    }

    private void OnExamTick(object? sender, EventArgs e)
    {
        _elapsed = _elapsed.Add(TimeSpan.FromSeconds(1));
        _remaining = _remaining.Subtract(TimeSpan.FromSeconds(1));

        // 同步剩余秒数到 TcpServer，客户端心跳 ACK 将携带此值
        _server.ExamRemainingSeconds = (int)_remaining.TotalSeconds;

        if (_remaining <= TimeSpan.Zero)
        {
            // 考试时间到，停止计时并广播结束通知
            _remaining = TimeSpan.Zero;
            _server.ExamRemainingSeconds = 0;
            _examTimer.Stop();
            _timerRunning = false;
            lblTimerDisplay.Text = "00:00:00";
            lblTimerDisplay.ForeColor = System.Drawing.Color.Red;
            btnStartTimer.Enabled = true;
            btnStopTimer.Enabled  = false;

            // 广播考试结束通知
            _server.SetNotice("【考试结束】考试时间已到，请立即停止作答并上传答题文件！");
            SetPhase("④考试结束");
            return;
        }

        lblTimerDisplay.Text = _remaining.ToString(@"hh\:mm\:ss");

        // 剩余时间少于10分钟时变红色警示
        if (_remaining <= TimeSpan.FromMinutes(10))
        {
            lblTimerDisplay.ForeColor = System.Drawing.Color.OrangeRed;
        }
    }

    // ════════════════════════ 阶段控制 ════════════════════════
    private void SetPhase(string phase)
    {
        lblCurrentPhase.Text = $"当前阶段：{phase}";
        _server.SetPhase(phase);
    }

    // ════════════════════════ 广播通知 ════════════════════════
    private void OnSendNotice(object? sender, EventArgs e)
    {
        var text = txtNoticeInput.Text.Trim();
        if (string.IsNullOrEmpty(text)) return;
        _server.SetNotice(text);
        txtNoticeInput.Clear();
    }

    // ════════════════════════ 在线机器刷新 ════════════════════════
    private void RefreshClientsGrid()
    {
        var sessions = _server.Sessions.Values.ToList();
        lblOnlineCount.Text = $"在线客户端：{sessions.Count}";
        dgvClients.Rows.Clear();
        foreach (var s in sessions)
        {
            dgvClients.Rows.Add(
                s.Ip, s.Hostname, s.TicketId, s.Name,
                $"{s.ExamRoom}-{s.SeatNo}", s.Phase,
                s.Phase, s.LastHb.ToString("HH:mm:ss")
            );
        }
    }

    // ════════════════════════ 收卷统计 ════════════════════════
    private void RefreshSubmissionsGrid()
    {
        if (_db == null) return;

        var records      = _db.LoadUploads();
        var allStudents = _db.LoadAllStudents();
        var uploaded    = records.Select(r => r.TicketId).ToHashSet();
        var absent      = allStudents.Where(s => !uploaded.Contains(s.TicketId)).ToList();

        // 更新统计汇总
        var total     = allStudents.Count;
        var submitted = records.Count;
        var absentCnt = absent.Count;
        var rate      = total > 0 ? (submitted * 100.0 / total) : 0;

        lblTotalStudents.Text   = $"应提交人数：{total}";
        lblSubmittedStudents.Text = $"已交卷人数：{submitted}";
        lblAbsentStudents.Text  = $"未交卷人数：{absentCnt}";
        lblSubmitRate.Text      = $"提交率：{rate:F1}%";

        // 未提交统计
        lblAbsentCount.Text = $"{absentCnt} 人未提交";

        // 填充已提交表格
        lblSubmissionStats.Text = $"已提交考生列表（{submitted} 人）";
        dgvSubmissions.Rows.Clear();
        foreach (var r in records)
        {
            dgvSubmissions.Rows.Add(
                r.TicketId, r.Name, r.ExamRoom, r.Seat,
                r.IsAutoSubmit ? "自动提交" : "手动提交",
                r.UploadTime, r.FileCount, r.Ip
            );
        }

        // 填充未提交名单表格
        dgvAbsentList.Rows.Clear();
        foreach (var s in absent)
        {
            dgvAbsentList.Rows.Add(
                s.TicketId, s.Name, s.School,
                s.ExamRoomId, s.SeatNo, "未提交答题文件"
            );
        }
    }

    private void OnExportSubmissions(object? sender, EventArgs e)
    {
        if (_db == null) return;
        var exportDir = "D:/Submission";
        Directory.CreateDirectory(exportDir);
        using var dlg = new SaveFileDialog
        {
            InitialDirectory = exportDir,
            Filter           = "Excel|*.xlsx",
            FileName         = $"收卷统计_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var records     = _db.LoadUploads();
        var allStudents = _db.LoadAllStudents();
        var uploaded    = records.Select(r => r.TicketId).ToHashSet();
        var absent      = allStudents.Where(s => !uploaded.Contains(s.TicketId)).ToList();

        var wb = new XSSFWorkbook();

        // ================================================================
        // Sheet1: 收题记录（完整列表）
        // ================================================================
        var sh1 = wb.CreateSheet("收题记录");
        var hdr1 = sh1.CreateRow(0);
        string[] cols1 = {"准考证号","姓名","考场","机位号","完成题目数","提交方式","IP","上传时间","文件数","电子签名","监考签名","收题状态"};
        for (int i = 0; i < cols1.Length; i++) hdr1.CreateCell(i).SetCellValue(cols1[i]);
        for (int i = 0; i < records.Count; i++)
        {
            var r = records[i];
            var row = sh1.CreateRow(i + 1);
            row.CreateCell(0).SetCellValue(r.TicketId);
            row.CreateCell(1).SetCellValue(r.Name);
            row.CreateCell(2).SetCellValue(r.ExamRoom);
            row.CreateCell(3).SetCellValue(r.Seat);
            row.CreateCell(4).SetCellValue(r.CompletedProblems);
            row.CreateCell(5).SetCellValue(r.IsAutoSubmit ? "自动提交" : "手动提交");
            row.CreateCell(6).SetCellValue(r.Ip);
            row.CreateCell(7).SetCellValue(r.UploadTime);
            row.CreateCell(8).SetCellValue(r.FileCount);
            row.CreateCell(9).SetCellValue(!string.IsNullOrEmpty(r.SignaturePath) ? "已上传" : "未上传");
            row.CreateCell(10).SetCellValue(r.TeacherSign);
            row.CreateCell(11).SetCellValue("已收题");
        }

        // 自动调整列宽
        for (int i = 0; i < cols1.Length; i++) sh1.AutoSizeColumn(i);


        // ================================================================
        // Sheet2: 未提交考生清单（按文档标准格式）
        // ================================================================
        var sh2 = wb.CreateSheet("未提交考生清单");
        var hdr2 = sh2.CreateRow(0);
        string[] cols2 = {"序号","准考证号","姓名","考场号","机位号"};
        for (int i = 0; i < cols2.Length; i++) hdr2.CreateCell(i).SetCellValue(cols2[i]);
        for (int i = 0; i < absent.Count; i++)
        {
            var s = absent[i];
            var row = sh2.CreateRow(i + 1);
            row.CreateCell(0).SetCellValue(i + 1);
            row.CreateCell(1).SetCellValue(s.TicketId);
            row.CreateCell(2).SetCellValue(s.Name);
            row.CreateCell(3).SetCellValue(s.ExamRoomId);
            row.CreateCell(4).SetCellValue(s.SeatNo);
        }
        for (int i = 0; i < cols2.Length; i++) sh2.AutoSizeColumn(i);

        // ================================================================
        // Sheet3: 收题统计汇总（按考场分组）
        // ================================================================
        var sh3 = wb.CreateSheet("收题统计汇总");
        var hdr3 = sh3.CreateRow(0);
        string[] cols3 = {"考场编号","应提交人数","已提交人数","未提交人数","提交率"};
        for (int i = 0; i < cols3.Length; i++) hdr3.CreateCell(i).SetCellValue(cols3[i]);

        // 按考场分组统计
        var roomStats = allStudents
            .GroupBy(s => s.ExamRoomId)
            .Select(g =>
            {
                var roomTotal     = g.Count();
                var roomSubmitted = records.Count(r => g.Any(s => s.TicketId == r.TicketId));
                var roomAbsent    = roomTotal - roomSubmitted;
                var roomRate      = roomTotal > 0 ? (roomSubmitted * 100.0 / roomTotal) : 0;
                return new
                {
                    RoomId   = g.Key,
                    Total    = roomTotal,
                    Submitted = roomSubmitted,
                    Absent   = roomAbsent,
                    Rate     = roomRate
                };
            })
            .OrderBy(x => x.RoomId)
            .ToList();

        for (int i = 0; i < roomStats.Count; i++)
        {
            var s = roomStats[i];
            var row = sh3.CreateRow(i + 1);
            row.CreateCell(0).SetCellValue(s.RoomId);
            row.CreateCell(1).SetCellValue(s.Total);
            row.CreateCell(2).SetCellValue(s.Submitted);
            row.CreateCell(3).SetCellValue(s.Absent);
            row.CreateCell(4).SetCellValue($"{s.Rate:F1}%");
        }

        // 汇总行
        var sumRow = sh3.CreateRow(roomStats.Count + 1);
        sumRow.CreateCell(0).SetCellValue("总计");
        sumRow.CreateCell(1).SetCellValue(allStudents.Count);
        sumRow.CreateCell(2).SetCellValue(records.Count);
        sumRow.CreateCell(3).SetCellValue(absent.Count);
        sumRow.CreateCell(4).SetCellValue(allStudents.Count > 0
            ? $"{records.Count * 100.0 / allStudents.Count:F1}%"
            : "0%");
        for (int i = 0; i < cols3.Length; i++) sh3.AutoSizeColumn(i);

        // ================================================================
        // Sheet4: 未提交考生清单（按考场分组）
        // ================================================================
        var sh4 = wb.CreateSheet("未提交考生清单(按考场)");
        var hdr4 = sh4.CreateRow(0);
        string[] cols4 = {"考场编号","序号","准考证号","姓名","机位号"};
        for (int i = 0; i < cols4.Length; i++) hdr4.CreateCell(i).SetCellValue(cols4[i]);

        var absentByRoom = absent
            .OrderBy(s => s.ExamRoomId)
            .ThenBy(s => s.SeatNo)
            .ToList();

        // 为每个考场的考生编号
        string prevRoomId = "";
        int seq = 0;
        for (int i = 0; i < absentByRoom.Count; i++)
        {
            var s = absentByRoom[i];
            var row = sh4.CreateRow(i + 1);
            // 考场编号只在每行重复显示，便于筛选
            row.CreateCell(0).SetCellValue(s.ExamRoomId);
            // 序号按考场独立编号
            if (s.ExamRoomId != prevRoomId) { seq = 1; prevRoomId = s.ExamRoomId; }
            row.CreateCell(1).SetCellValue(seq++);
            row.CreateCell(2).SetCellValue(s.TicketId);
            row.CreateCell(3).SetCellValue(s.Name);
            row.CreateCell(4).SetCellValue(s.SeatNo);
        }
        for (int i = 0; i < cols4.Length; i++) sh4.AutoSizeColumn(i);

        using var fs = new FileStream(dlg.FileName, FileMode.Create);
        wb.Write(fs);
        MessageBox.Show(this, $"导出成功！\n\n统计内容：\n" +
                       $"• 收题记录（{records.Count}人）\n" +
                       $"• 未提交名单（{absent.Count}人）\n" +
                       $"• 收题统计汇总（{roomStats.Count}个考场）\n" +
                       $"• 未提交名单(按考场)\n\n" +
                       $"文件路径：{dlg.FileName}",
            "导出成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // 磁盘清理：只清理考试临时文件，保留考生答案目录
    private void OnSendCleanDisk(object? sender, EventArgs e)
    {
        if (!_activated)
        {
            MessageBox.Show("请先激活考试", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirmMsg = "确定要清理客户端工作盘 D:\\NOIP 吗？\n\n" +
                        "清理范围：\n" +
                        "  ✓ 试题包（.zip/.rar 等）\n" +
                        "  ✓ 密码文件（password.txt）\n" +
                        "  ✓ 非考生目录\n\n" +
                        "保留内容：\n" +
                        "  ✗ 考生答案目录（考号目录）不会删除\n" +
                        "  ✗ 系统目录不会删除";

        var result = MessageBox.Show(confirmMsg, "确认清理", 
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        
        if (result != DialogResult.Yes)
            return;

        btnSendCleanDisk.Enabled = false;
        lblCleanStatus.Text = "正在下发命令...";
        lblCleanStatus.ForeColor = System.Drawing.Color.Orange;

        try
        {
            _server.BroadcastCleanDisk();
            
            lblCleanStatus.Text = $"已向 {_server.Sessions.Count} 台客户端下发清理命令";
            lblCleanStatus.ForeColor = System.Drawing.Color.Green;
        }
        catch (Exception ex)
        {
            lblCleanStatus.Text = $"发送失败：{ex.Message}";
            lblCleanStatus.ForeColor = System.Drawing.Color.Red;
            MessageBox.Show($"发送清理命令失败：{ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnSendCleanDisk.Enabled = true;
        }
    }
}
