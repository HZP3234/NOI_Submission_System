// 客户端主窗体业务逻辑
using System.Net;
using NOI_Common.Proto;

namespace NOI_Client;

public partial class MainForm : Form
{
    private readonly ClientService  _svc       = new();
    private readonly ExamTimerForm  _timerForm = new();   // 考试倒计时悬浮窗
    private Student?      _student;
    private ProblemInfo?  _problemInfo;
    private string        _workRoot = @"D:\noip";
    private List<AnswerItem> _lastAnswers = new();

    // 答题信息（用于时间到自动交卷时复用）
    private List<DirectoryCheckResult>? _pendingCheckResults;
    private DateTime _pendingCheckTime;
    private List<string>? _pendingProblems;

    // 签名单独上传相关
    private byte[]? _pendingSignatureImage;
    private bool _signatureUploadPending;

    public MainForm()
    {
        InitializeComponent();
        WireEvents();
        // 启动时自动连接本机服务（可从配置读取 IP）
        _svc.ServerIp = LoadServerIp();
        _svc.Connect();
    }

    private string LoadServerIp()
    {
        // 优先读取运行目录（便于联调时直接改 bin 下配置），再尝试项目内共享位置
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "server.txt"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "NOI_Server", "NOI_Common", "server.txt")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "NOI_Common", "server.txt"))
        };

        foreach (var cfg in candidates)
        {
            if (!File.Exists(cfg)) continue;

            var ip = File.ReadAllText(cfg).Trim();
            if (IPAddress.TryParse(ip, out _))
                return ip;
        }

        return "127.0.0.1";
    }

    // ════════════════════════ 事件绑定 ════════════════════════
    private void WireEvents()
    {
        btnLogin.Click  += OnLogin;
        btnUpload.Click += OnUpload;

        _svc.OnConnectionChanged  += (ok, msg) => this.Invoke(() => OnConnectionChanged(ok, msg));
        _svc.OnPhaseChanged       += phase      => this.Invoke(() => OnPhaseChanged(phase));
        _svc.OnNoticeReceived     += notice     => this.Invoke(() => ShowNotice(notice));
        _svc.OnLoginResult        += resp       => this.Invoke(() => OnLoginResult(resp));
        _svc.OnPackageReceived    += req        => this.Invoke(() => OnPackageReceived(req));
        _svc.OnProblemInfoReceived+= req        => this.Invoke(() => OnProblemInfoReceived(req));
        _svc.OnPwdReceived        += req        => this.Invoke(() => OnPwdReceived(req));
        _svc.OnUploadResult       += resp       => this.Invoke(() => OnUploadResult(resp));
        _svc.OnTimerSync          += secs       => this.Invoke(() => OnTimerSync(secs));
        _svc.OnSignatureUploadResult += resp    => this.Invoke(() => OnSignatureUploadResult(resp));
        _svc.OnWallpaperCommand    += OnWallpaperCommand;
        _svc.OnCleanDiskCommand    += OnCleanDiskCommand;

        // 考试结束自动交卷事件
        _timerForm.OnExamEnded += OnExamEnded;

        this.FormClosing += (_, _) => _svc.Disconnect();
    }

    // ════════════════════════ 倒计时同步 ════════════════════════
    private void OnTimerSync(int remainingSeconds)
    {
        if (remainingSeconds > 0)
        {
            // 第一次弹出（或重新显示）
            if (!_timerForm.Visible)
            {
                _timerForm.Show();               // 无 owner，避免 owner 未完成加载时报错
                _timerForm.TopMost = true;       // 强制置顶
                _timerForm.PositionToTopRight();
            }
        }
        _timerForm.SyncRemaining(remainingSeconds);
    }

    // ════════════════════════ 连接状态 ════════════════════════
    private void OnConnectionChanged(bool connected, string msg)
    {
        toolStripStatusLabel2.Text = $"服务状态：{(connected ? "已连接" : "未连接")} | {msg}";
        toolStripStatusLabel2.ForeColor = connected
            ? System.Drawing.Color.Green : System.Drawing.Color.OrangeRed;
    }

    private void OnPhaseChanged(string phase)
    {
        lblExamPhase.Text = $"考试阶段：{phase}";
    }

    private void ShowNotice(string text)
    {
        MessageBox.Show(text, "考场通知", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ════════════════════════ 登录 ════════════════════════
    private void OnLogin(object? sender, EventArgs e)
    {
        var ticketId = txtExamID.Text.Trim();
        var idLast4  = txtIDCard.Text.Trim();

        if (string.IsNullOrEmpty(ticketId) || string.IsNullOrEmpty(idLast4))
        {
            MessageBox.Show("请输入准考证号和身份证后四位", "提示");
            return;
        }

        if (!_svc.Connected)
        {
            MessageBox.Show("未连接服务器，请等待连接后再登录", "提示");
            return;
        }

        btnLogin.Enabled = false;
        toolStripStatusLabel1.Text = "正在验证…";
        _svc.Login(ticketId, idLast4);
    }

    private void OnLoginResult(StudentLoginResp resp)
    {
        btnLogin.Enabled = true;

        if (resp.Status == Status.AlreadyLoggedIn)
        {
            // ── 该考生信息已被其他设备登录 ──
            toolStripStatusLabel1.Text = "该考生信息已被他人登录";
            MessageBox.Show(
                "该准考证号已在其他设备登录。\n如有疑问请向监考老师求助。",
                "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (resp.Status != Status.Success)
        {
            toolStripStatusLabel1.Text = "登录失败 — 准考证号或身份证号错误";
            MessageBox.Show("登录失败，请检查准考证号和身份证后四位", "认证失败",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _student     = resp.Student;
        _problemInfo = resp.Problem;

        // 更新 UI
        lblStudentName.Text    = $"姓名：{_student.Name}";
        lblStudentId.Text      = $"准考证号：{_student.TicketId}";
        lblSchool.Text         = $"学校：{_student.School}";
        lblSeat.Text           = $"座位：{_student.ExamRoomId}考场 - {_student.SeatNo}号";
        toolStripStatusLabel1.Text = $"已登录：{_student.Name}（{_student.TicketId}）";

        if (_problemInfo != null)
        {
            lblProblemCount.Text = $"题目数量：{_problemInfo.ProblemCount}";
        }

        lblLastSync.Text = $"最后同步：{DateTime.Now:HH:mm:ss}";

        // 切换到考试信息标签页
        tabMain.SelectedTab = tabExamInfo;
    }

    // ════════════════════════ 收到试题包 ════════════════════════
    private void OnPackageReceived(PushProblemPackageReq req)
    {
        var saveDir  = req.Pkg.SavePath;
        Directory.CreateDirectory(saveDir);
        var savePath = Path.Combine(saveDir, req.Pkg.FileName);
        try
        {
            File.WriteAllBytes(savePath, req.FileContent.ToByteArray());
            lblServerStatus.Text = $"试题包已接收并保存至 {savePath}";
        }
        catch (Exception ex)
        {
            lblServerStatus.Text = $"保存试题包失败：{ex.Message}";
        }
    }

    // ════════════════════════ 收到题目信息 ════════════════════════
    private void OnProblemInfoReceived(PushProblemInfoReq req)
    {
        _problemInfo = req.Info;
        lblProblemCount.Text = $"题目数量：{req.Info.ProblemCount}";
    }

    // ════════════════════════ 收到解压密码 ════════════════════════
    private void OnPwdReceived(PushUnpackPwdReq req)
    {
        // 将密码写入工作盘根目录
        try
        {
            _workRoot = req.Pwd.PwdSavePath;
            var pwdFile = Path.Combine(req.Pwd.PwdSavePath, "password.txt");
            Directory.CreateDirectory(req.Pwd.PwdSavePath);
            File.WriteAllText(pwdFile, req.Pwd.UnpackPwd);
            lblServerStatus.Text = $"解压密码已保存至 {pwdFile}";

            // 通知考生
            ShowNotice($"解压密码已发送！\n\n密码：{req.Pwd.UnpackPwd}\n\n请解压试题包并开始作答");
        }
        catch (Exception ex)
        {
            lblServerStatus.Text = $"保存密码失败：{ex.Message}";
        }
    }

    // ════════════════════════ 上传（手动提前交卷）════════════════════════
    private void OnUpload(object? sender, EventArgs e)
    {
        if (_student == null)
        {
            MessageBox.Show("请先登录", "提示"); return;
        }
        if (!_svc.Connected)
        {
            MessageBox.Show("未连接服务器", "提示"); return;
        }
        if (_svc.AnswerSubmitted)
        {
            MessageBox.Show("答题文件已提交，请完成签名上传", "提示"); return;
        }

        // 执行打包上传流程（不包含签名，签名单独处理）
        ExecuteUploadFlow(isAutoSubmit: false);
    }

    /// <summary>
    /// 考试时间到自动触发交卷
    /// </summary>
    private void OnExamEnded()
    {
        if (_student == null || _svc.AnswerSubmitted) return;

        this.Invoke(() =>
        {
            lblUploadStatus.Text = "考试时间已到，正在自动打包上传答题文件…";
            lblUploadStatus.ForeColor = System.Drawing.Color.OrangeRed;

            // 自动执行打包上传（不弹出确认窗口，因为考试已结束）
            ExecuteUploadFlow(isAutoSubmit: true);
        });
    }

    /// <summary>
    /// 执行打包上传流程（答题文件单独打包上传，签名单独处理）
    /// </summary>
    /// <param name="isAutoSubmit">是否为自动提交</param>
    private void ExecuteUploadFlow(bool isAutoSubmit)
    {
        if (_student == null) return;

        // ── Step 1：构建题目列表
        List<string> problems;
        if (_problemInfo?.ProblemNames != null && _problemInfo.ProblemNames.Count > 0)
        {
            problems = _problemInfo.ProblemNames.ToList();
        }
        else if (_problemInfo?.ProblemCount > 0)
        {
            problems = Enumerable.Range(1, _problemInfo.ProblemCount)
                .Select(i => $"problem{i}")
                .ToList();
        }
        else
        {
            this.Invoke(() =>
            {
                lblUploadStatus.Text = "尚未收到题目信息";
                MessageBox.Show("尚未收到题目信息，请等待服务端下发", "提示");
            });
            return;
        }

        // ── Step 2：目录结构检测（实时计算文件名、大小、MD5）
        this.Invoke(() => lblUploadStatus.Text = "正在检测目录结构…");
        var checkTime = DateTime.Now;
        var checkResults = AnswerChecker.CheckDirectoryStructure(_student.TicketId, problems, _workRoot);
        _pendingCheckResults = checkResults;
        _pendingCheckTime = checkTime;
        _pendingProblems = problems;

        // ── Step 3（仅手动提交）：显示答题信息确认表
        if (!isAutoSubmit)
        {
            using (var infoForm = new AnswerInfoForm(_student, checkResults, checkTime))
            {
                lblUploadStatus.Text = "等待确认…";
                if (infoForm.ShowDialog() != DialogResult.OK)
                {
                    lblUploadStatus.Text = "已取消上传";
                    return;
                }
            }
        }

        // ── Step 4：自动/手动打包并上传答题文件（不含签名）
        btnUpload.Enabled = false;
        this.Invoke(() =>
        {
            lblUploadStatus.Text = "正在打包答题文件…";
            pbUpload.Visible = true;
            pbUpload.Style = ProgressBarStyle.Marquee;
        });

        // 构建 AnswerItem 列表
        var answerItems = checkResults.Select(r => new AnswerItem
        {
            ProblemName = r.ProblemName,
            FilePath    = r.FilePath ?? "",
            FileSize    = r.FileSize,
            FileMd5     = r.FileMd5,
            IsFinished  = r.Passed
        }).ToList();
        _lastAnswers = answerItems;

        // 构建 AnswerInfoTable（签名置空，后续单独上传）
        var table = new AnswerInfoTable
        {
            Student   = _student,
            CheckTime = new DateTimeOffset(checkTime).ToUnixTimeSeconds()
        };
        table.Answers.AddRange(answerItems);

        // 保存答题信息用于后续显示（自动提交模式下答题文件上传成功后显示）
        var savedStudent = _student;
        var savedResults = checkResults;
        var savedTime = checkTime;
        var savedAutoSubmit = isAutoSubmit;

        Task.Run(() =>
        {
            try
            {
                // 打包时不包含签名图片（签名单独上传）
                var zipPath = AnswerChecker.PackAnswerZip(_student.TicketId, problems, _workRoot, signatureImage: null);

                this.Invoke(() => lblUploadStatus.Text = isAutoSubmit
                    ? "正在上传答题文件（考试时间已到，请稍后完成签名）…"
                    : "正在上传答题文件…");

                // 确保文件读取完成后再删除临时文件
                var fileInfo = new FileInfo(zipPath);
                System.Diagnostics.Debug.WriteLine($"[Upload] ZIP文件大小: {fileInfo.Length} bytes");

                if (isAutoSubmit)
                {
                    _svc.UploadAnswerAuto(_student, table, zipPath);
                }
                else
                {
                    _svc.UploadAnswer(_student, table, zipPath);
                }

                // 延迟删除，等发送完成（实际上读取已经完成，这里只是安全措施）
                System.Threading.Thread.Sleep(500);
                if (File.Exists(zipPath))
                {
                    try { File.Delete(zipPath); }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[Upload] 删除临时文件失败: {ex.Message}"); }
                }

                // ── 答题文件上传成功后，显示答题信息单（自动提交模式下也显示）
                this.Invoke(() =>
                {
                    pbUpload.Visible = false;
                    pbUpload.Style = ProgressBarStyle.Blocks;

                    // 显示答题信息单（使用保存的变量）
                    var infoTitle = isAutoSubmit ? "答题信息单（考试已结束）" : "答题信息确认单";
                    using (var infoForm = new AnswerInfoForm(savedStudent, savedResults, savedTime, forceConfirm: isAutoSubmit))
                    {
                        infoForm.Text = infoTitle;
                        if (infoForm.ShowDialog() != DialogResult.OK)
                        {
                            // 自动提交模式下理论上不会走到这里（已隐藏取消按钮）
                            lblUploadStatus.Text = "已取消上传";
                            btnUpload.Enabled = true;
                            return;
                        }
                    }

                    // 答题信息单确认后，弹出签名窗口
                    PromptSignatureUpload(isAutoSubmit);
                });
            }
            catch (Exception ex)
            {
                this.Invoke(() =>
                {
                    lblUploadStatus.Text = $"打包失败：{ex.Message}";
                    lblUploadStatus.ForeColor = System.Drawing.Color.Red;
                    btnUpload.Enabled = true;
                    pbUpload.Visible = false;
                });
            }
        });
    }

    /// <summary>
    /// 弹出签名窗口并单独上传签名
    /// </summary>
    private void PromptSignatureUpload(bool isAutoSubmit)
    {
        var title = isAutoSubmit ? "考试时间已到 - 请完成电子签名" : "请完成电子签名";
        var hint = isAutoSubmit
            ? "答题文件已自动上传，请在下方完成电子签名（考试结束后的签名不受时间限制）"
            : "请用鼠标在下方区域完成电子签名";

        using (var sigForm = new SignatureForm(title, hint))
        {
            // 自动提交模式下禁用取消按钮，强制签名
            if (isAutoSubmit)
            {
                sigForm.ShowDialog();
            }
            else
            {
                if (sigForm.ShowDialog() != DialogResult.OK || sigForm.SignatureImage == null)
                {
                    lblUploadStatus.Text = "签名未完成，请在方便时完成签名上传";
                    lblUploadStatus.ForeColor = System.Drawing.Color.OrangeRed;
                    btnUpload.Enabled = true;
                    pbUpload.Visible = false;
                    return;
                }
            }

            if (sigForm.SignatureImage == null)
            {
                lblUploadStatus.Text = "签名未完成，请在方便时完成签名上传";
                btnUpload.Enabled = true;
                pbUpload.Visible = false;
                return;
            }

            // 保存签名用于上传
            _pendingSignatureImage = sigForm.SignatureImage;
            _signatureUploadPending = true;

            // 单独上传签名
            lblUploadStatus.Text = "正在上传电子签名…";
            _svc.UploadSignature(_student!.TicketId, sigForm.SignatureImage);
        }
    }

    /// <summary>
    /// 处理答题文件上传结果
    /// </summary>
    private void OnUploadResult(UploadAnswerResp resp)
    {
        if (!_signatureUploadPending)
        {
            // 非签名上传流程的结果（不应该出现）
            btnUpload.Enabled = true;
            pbUpload.Visible = false;
        }

        if (resp.Common.Status == Status.Success)
        {
            lblUploadStatus.Text = $"答题文件已上传，请完成电子签名";
            lblUploadStatus.ForeColor = System.Drawing.Color.OrangeRed;
        }
        else if (resp.Common.Status == Status.AnswerAlreadyReceived)
        {
            // 服务器已拒绝重复提交（时间到自动上传后考生又手动点击）
            lblUploadStatus.Text = "答题文件已在考试结束时自动提交，请完成电子签名";
            lblUploadStatus.ForeColor = System.Drawing.Color.OrangeRed;
        }
        else
        {
            lblUploadStatus.Text = $"答题文件上传失败：{resp.Common.Msg}";
            lblUploadStatus.ForeColor = System.Drawing.Color.Red;
            btnUpload.Enabled = true;
            pbUpload.Visible = false;
        }
    }

    /// <summary>
    /// 处理电子签名上传结果
    /// </summary>
    private void OnSignatureUploadResult(UploadSignatureResp resp)
    {
        _signatureUploadPending = false;
        btnUpload.Enabled = true;
        pbUpload.Visible = false;

        if (resp.Common.Status == Status.Success)
        {
            lblUploadStatus.Text = $"✔ 全部上传完成（答题文件+电子签名）({DateTime.Now:HH:mm:ss})";
            lblUploadStatus.ForeColor = System.Drawing.Color.Green;
            MessageBox.Show(
                "答题文件和电子签名上传成功！\n\n考试结束，感谢您的参与。",
                "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else if (resp.Common.Status == Status.SignatureUploaded)
        {
            // 签名已上传（重复上传）
            lblUploadStatus.Text = "电子签名已上传成功";
            lblUploadStatus.ForeColor = System.Drawing.Color.Green;
        }
        else
        {
            lblUploadStatus.Text = $"电子签名上传失败：{resp.Common.Msg}";
            lblUploadStatus.ForeColor = System.Drawing.Color.Red;
            MessageBox.Show(
                $"签名上传失败：{resp.Common.Msg}\n\n请重新签名或联系监考老师。",
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ── 简单输入对话框
    private static string Prompt(string message, string title)
    {
        using var form  = new Form { Width = 400, Height = 160, Text = title, StartPosition = FormStartPosition.CenterParent };
        var       lbl   = new Label  { Left = 20,  Top = 20,  Width = 350, Text = message };
        var       txt   = new TextBox{ Left = 20,  Top = 45,  Width = 350 };
        var       btnOk = new Button { Left = 140, Top = 80,  Width = 100, Text = "确认", DialogResult = DialogResult.OK };
        form.Controls.AddRange(new Control[] { lbl, txt, btnOk });
        form.AcceptButton = btnOk;
        return form.ShowDialog() == DialogResult.OK ? txt.Text.Trim() : "";
    }

    // 壁纸命令处理
    private void OnWallpaperCommand(string ticketId, string name, string examRoom, string seatNo)
    {
        this.Invoke(() =>
        {
            try
            {
                var wallpaperPath = WallpaperHelper.SetStudentWallpaper(ticketId, name, examRoom, seatNo);
                Console.WriteLine($"[壁纸] 壁纸已设置: {wallpaperPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[壁纸] 设置壁纸失败: {ex.Message}");
            }
        });
    }

    // 磁盘清理命令处理
    private void OnCleanDiskCommand(string targetPath)
    {
        this.Invoke(() =>
        {
            toolStripStatusLabel2.Text = $"正在清理 {targetPath} ...";
            Console.WriteLine($"[DiskCleaner] 收到清理命令，目标：{targetPath}");

            try
            {
                var result = DiskCleaner.Clean(targetPath);

                if (result.Success)
                {
                    toolStripStatusLabel2.Text = $"磁盘清理完成：删除 {result.FilesDeleted} 文件，{result.DirsDeleted} 目录，释放 {DiskCleaner.FormatSize(result.BytesFreed)}";
                    Console.WriteLine($"[DiskCleaner] 清理完成: {result.FilesDeleted}文件, {result.DirsDeleted}目录, 释放{DiskCleaner.FormatSize(result.BytesFreed)}");
                }
                else
                {
                    Console.WriteLine($"[DiskCleaner] 清理未执行: {result.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DiskCleaner] 清理异常: {ex.Message}");
            }
        });
    }
}
