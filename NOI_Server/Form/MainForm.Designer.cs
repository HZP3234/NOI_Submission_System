namespace NOI_Server;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;
    
    // 公共控件
    private System.Windows.Forms.TabControl tabMain;
    private System.Windows.Forms.TabPage    tabClients;
    private System.Windows.Forms.TabPage    tabExam;
    private System.Windows.Forms.TabPage    tabStats;

    // 在线机器标签页
    private System.Windows.Forms.DataGridView dgvClients;
    private System.Windows.Forms.Button       btnRefreshClients;
    private System.Windows.Forms.Label        lblOnlineCount;

    // 考试管理标签页 ── 激活区
    private System.Windows.Forms.Button  btnActivateExam;
    private System.Windows.Forms.Label   lblActivateStatus;

    // 考试管理标签页 ── 导入区
    private System.Windows.Forms.Label   lblGrpcStatus;
    private System.Windows.Forms.Button  btnImportExcel;
    private System.Windows.Forms.Label   lblImportStatus;

    // 考试管理标签页 ── 试题包管理区
    private System.Windows.Forms.GroupBox    grpPackage;
    private System.Windows.Forms.Button      btnSelectPackage;
    private System.Windows.Forms.TextBox     txtPackagePath;
    private System.Windows.Forms.Label       lblPackageMd5;
    private System.Windows.Forms.Button      btnCalcMd5;
    private System.Windows.Forms.Button      btnDistributePackage;
    private System.Windows.Forms.Label       lblDistributeStatus;

    // 考试管理标签页 ── 密码与参数区
    private System.Windows.Forms.GroupBox    grpPassword;
    private System.Windows.Forms.Label       lblPasswordHint;
    private System.Windows.Forms.TextBox     txtPackagePassword;
    private System.Windows.Forms.Label       lblWorkRootHint;
    private System.Windows.Forms.TextBox     txtWorkRoot;
    private System.Windows.Forms.Button      btnBroadcastParams;
    private System.Windows.Forms.Label       lblBroadcastStatus;
    private System.Windows.Forms.Label       lblProblemsCount;
    private System.Windows.Forms.TextBox     txtProblemsNumber;
    private System.Windows.Forms.Button      btnSetProblemNames;
    private System.Windows.Forms.Label       lblProblemNamesList;

    // 考试计时器区域
    private System.Windows.Forms.GroupBox    grpTimer;
    private System.Windows.Forms.Label       lblTimerDisplay;
    private System.Windows.Forms.Label       lblExamDuration;
    private System.Windows.Forms.TextBox     txtExamDuration;
    private System.Windows.Forms.Label       lblExamDurationUnit;
    private System.Windows.Forms.Button      btnStartTimer;
    private System.Windows.Forms.Button      btnStopTimer;

    // 考试管理标签页 ── 阶段控制区
    private System.Windows.Forms.GroupBox    grpPhaseControl;
    private System.Windows.Forms.Label       lblCurrentPhase;
    private System.Windows.Forms.Button      btnPhasePackageReady;
    private System.Windows.Forms.Button      btnPhasePasswordSent;
    private System.Windows.Forms.Button      btnPhaseRunning;
    private System.Windows.Forms.Button      btnPhaseFinished;
    private System.Windows.Forms.Button      btnPhaseCollecting;
    private System.Windows.Forms.Button      btnPhaseCollected;

    // 考试管理标签页 ── 通知区
    private System.Windows.Forms.GroupBox    grpNotice;
    private System.Windows.Forms.TextBox     txtNoticeInput;
    private System.Windows.Forms.Button      btnSendNotice;

    // 考试管理标签页 ── 磁盘清理区
    private System.Windows.Forms.GroupBox    grpDiskClean;
    private System.Windows.Forms.Button      btnSendCleanDisk;
    private System.Windows.Forms.Label       lblCleanStatus;

    // 收卷统计标签页 ── 提交记录表格
    private System.Windows.Forms.DataGridView dgvSubmissions;
    private System.Windows.Forms.Label        lblSubmissionStats;
    private System.Windows.Forms.Button       btnRefreshSubmissions;

    // 收卷统计标签页 ── 未提交名单区域
    private System.Windows.Forms.GroupBox     grpAbsentList;
    private System.Windows.Forms.DataGridView dgvAbsentList;
    private System.Windows.Forms.Label        lblAbsentStats;
    private System.Windows.Forms.Label        lblAbsentCount;

    // 收卷统计标签页 ── 统计汇总区域
    private System.Windows.Forms.GroupBox     grpStatsSummary;
    private System.Windows.Forms.Label        lblTotalStudents;
    private System.Windows.Forms.Label        lblSubmittedStudents;
    private System.Windows.Forms.Label        lblAbsentStudents;
    private System.Windows.Forms.Label        lblSubmitRate;
    private System.Windows.Forms.Button       btnExportSubmissions;
    
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }
    
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        this.SuspendLayout();

        // 窗体属性 
        Text          = "NOI 试题收发系统 - 服务端管理";
        Size          = new System.Drawing.Size(1300, 900);
        MinimumSize   = new System.Drawing.Size(650, 450);
        StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;

        // TabControl
        tabMain = new System.Windows.Forms.TabControl
        {
            Dock     = System.Windows.Forms.DockStyle.Fill,
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f)
        };

        // 标签页：在线机器
        tabClients = new System.Windows.Forms.TabPage("在线机器");
        tabMain.TabPages.Add(tabClients);

        // 标签页：考试管理
        tabExam = new System.Windows.Forms.TabPage("考试管理");
        tabMain.TabPages.Add(tabExam);

        // 标签页：收卷统计
        tabStats = new System.Windows.Forms.TabPage("收卷统计");
        tabMain.TabPages.Add(tabStats);
        
        // "在线机器"标签页
        lblOnlineCount = new System.Windows.Forms.Label
        {
            Text      = "在线客户端：0",
            Location  = new System.Drawing.Point(8, 10),
            AutoSize  = true,
            Font      = new System.Drawing.Font("Microsoft YaHei", 10f)
        };

        btnRefreshClients = new System.Windows.Forms.Button
        {
            Text     = "立即刷新",
            Size     = new System.Drawing.Size(100, 35),
            Anchor   = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right,
            Location = new System.Drawing.Point(tabClients.ClientSize.Width - 110, 5)
        };

        dgvClients = new System.Windows.Forms.DataGridView
        {
            Location              = new System.Drawing.Point(8, 44),
            Anchor                = System.Windows.Forms.AnchorStyles.Top
                                  | System.Windows.Forms.AnchorStyles.Left
                                  | System.Windows.Forms.AnchorStyles.Right
                                  | System.Windows.Forms.AnchorStyles.Bottom,
            AutoSizeColumnsMode   = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill,
            ReadOnly              = true,
            AllowUserToAddRows    = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible     = false,
            SelectionMode         = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect,
            Font                  = new System.Drawing.Font("Microsoft YaHei", 9f)
        };
        // 列定义
        dgvClients.Columns.AddRange(
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "IP",        HeaderText = "IP 地址",    FillWeight = 15 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "Hostname",  HeaderText = "主机名",     FillWeight = 15 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "StudentId", HeaderText = "准考证号",   FillWeight = 12 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "Name",      HeaderText = "姓名",       FillWeight = 10 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "Seat",      HeaderText = "座位",       FillWeight = 7  },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "Status",    HeaderText = "客户端状态", FillWeight = 15 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "Phase",     HeaderText = "考试阶段",   FillWeight = 13 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "LastHB",    HeaderText = "最后心跳",   FillWeight = 13 }
        );

        tabClients.Controls.AddRange(new System.Windows.Forms.Control[]
            { lblOnlineCount, btnRefreshClients, dgvClients });
        
        // "考试管理"标签页
        // ── 激活区（最顶部，始终可用）
        btnActivateExam = new System.Windows.Forms.Button
        {
            Text      = "激活考试",
            Location  = new System.Drawing.Point(20, 8),
            Size      = new System.Drawing.Size(220, 45),
            BackColor = System.Drawing.Color.FromArgb(34, 139, 34),
            ForeColor = System.Drawing.Color.White,
            Font      = new System.Drawing.Font("Microsoft YaHei", 11f, System.Drawing.FontStyle.Bold)
        };

        lblActivateStatus = new System.Windows.Forms.Label
        {
            Text      = "⚠ 请先导入考场安排",
            Location  = new System.Drawing.Point(260, 18),
            AutoSize  = true,
            ForeColor = System.Drawing.Color.OrangeRed,
            Font      = new System.Drawing.Font("Microsoft YaHei", 10f)
        };

        // 状态+导入区
        lblGrpcStatus = new System.Windows.Forms.Label
        {
            Text     = "服务器状态：未激活",
            Location = new System.Drawing.Point(8, 62),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.Gray
        };

        btnImportExcel = new System.Windows.Forms.Button
        {
            Text     = "导入考场安排",
            Location = new System.Drawing.Point(25, 90),
            Size     = new System.Drawing.Size(220, 40)
        };

        lblImportStatus = new System.Windows.Forms.Label
        {
            Text     = "（未导入）",
            Location = new System.Drawing.Point(265, 100),
            AutoSize = true
        };

        // 试题包管理
        grpPackage = new System.Windows.Forms.GroupBox
        {
            Text     = "试题包管理",
            Location = new System.Drawing.Point(8, 145),
            Size     = new System.Drawing.Size(750, 160),
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f),
            Enabled  = false
        };

        btnSelectPackage = new System.Windows.Forms.Button
        {
            Text     = "选择试题包",
            Location = new System.Drawing.Point(15, 30),
            Size     = new System.Drawing.Size(150, 40)
        };

        txtPackagePath = new System.Windows.Forms.TextBox
        {
            Location = new System.Drawing.Point(170, 30),
            Size     = new System.Drawing.Size(550, 40),
            ReadOnly = true,
            PlaceholderText = "请选择 ZIP 格式的试题压缩包"
        };

        lblPackageMd5 = new System.Windows.Forms.Label
        {
            Text     = "MD5：未计算",
            Location = new System.Drawing.Point(12, 80),
            AutoSize = true,
            Font     = new System.Drawing.Font("Consolas", 10f),
            ForeColor = System.Drawing.Color.Gray
        };

        btnCalcMd5 = new System.Windows.Forms.Button
        {
            Text     = "计算 MD5",
            Location = new System.Drawing.Point(160, 120),
            Size     = new System.Drawing.Size(130, 35),
            Enabled  = false
        };

        btnDistributePackage = new System.Windows.Forms.Button
        {
            Text     = "下发试题包",
            Location = new System.Drawing.Point(12, 120),
            Size     = new System.Drawing.Size(150, 35),
            Enabled  = false
        };

        lblDistributeStatus = new System.Windows.Forms.Label
        {
            Text     = "等待选择文件",
            Location = new System.Drawing.Point(300, 120),
            AutoSize = true,
            ForeColor = System.Drawing.Color.Gray
        };

        grpPackage.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            btnSelectPackage, txtPackagePath, lblPackageMd5, btnCalcMd5,
            btnDistributePackage, lblDistributeStatus
        });

        // 密码与参数
        grpPassword = new System.Windows.Forms.GroupBox
        {
            Text     = "解压密码与考试参数",
            Location = new System.Drawing.Point(8, 320),
            Size     = new System.Drawing.Size(740, 210),
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f),
            Enabled  = false
        };

        lblPasswordHint = new System.Windows.Forms.Label
        {
            Text     = "解压密码：",
            Location = new System.Drawing.Point(12, 40),
            AutoSize = true
        };

        txtPackagePassword = new System.Windows.Forms.TextBox
        {
            Location = new System.Drawing.Point(130, 40),
            Size     = new System.Drawing.Size(200, 25),
            PasswordChar = '*'
        };

        lblProblemsCount = new System.Windows.Forms.Label
        {
            Text = "试题个数：",
            Location = new System.Drawing.Point(390,40),
            AutoSize = true
        };

        txtProblemsNumber = new System.Windows.Forms.TextBox
        {
            Location = new System.Drawing.Point(500,40),
            Size = new System.Drawing.Size(200, 25),
            Text = ""
        };

        lblWorkRootHint = new System.Windows.Forms.Label
        {
            Text     = "工作目录：",
            Location = new System.Drawing.Point(12, 100),
            AutoSize = true,
        };

        txtWorkRoot = new System.Windows.Forms.TextBox
        {
            Location = new System.Drawing.Point(130, 100),
            Size     = new System.Drawing.Size(200, 25),
            Text = "D:\\NOIP"
        };
        
        lblExamDuration = new System.Windows.Forms.Label
        {
            Text     = "考试时长：",
            Location = new System.Drawing.Point(390, 100),
            AutoSize = true
        };

        txtExamDuration = new System.Windows.Forms.TextBox
        {
            Location = new System.Drawing.Point(500, 100),
            Size     = new System.Drawing.Size(150, 25),
            Text     = ""
        };

        lblExamDurationUnit = new System.Windows.Forms.Label
        {
            Text     = "小时",
            Location = new System.Drawing.Point(650, 100),
            AutoSize = true
        };
        
        lblProblemNamesList = new System.Windows.Forms.Label
        {
            Text = "题目列表",
            Location = new System.Drawing.Point(12,160),
            AutoSize = true
        };
        
        btnSetProblemNames = new System.Windows.Forms.Button
        {
            Text     = "设置题目名称",
            Location = new System.Drawing.Point(130, 160),
            Size     = new System.Drawing.Size(200, 35)
        };

        btnBroadcastParams = new System.Windows.Forms.Button
        {
            Text     = "广播密码与参数",
            Location = new System.Drawing.Point(400, 160),
            Size     = new System.Drawing.Size(160, 40)
        };

        lblBroadcastStatus = new System.Windows.Forms.Label
        {
            Text     = "（下发后开始计时）",
            Location = new System.Drawing.Point(550, 165),
            AutoSize = true,
            ForeColor = System.Drawing.Color.Gray
        };

        grpPassword.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            lblPasswordHint, txtPackagePassword, lblWorkRootHint, txtWorkRoot,
            btnSetProblemNames, lblProblemNamesList,
            btnBroadcastParams, lblBroadcastStatus, lblProblemsCount, txtProblemsNumber,
            lblExamDuration, txtExamDuration, lblExamDurationUnit
        });

        // 考试计时器
        grpTimer = new System.Windows.Forms.GroupBox
        {
            Text     = "考试计时器",
            Location = new System.Drawing.Point(800, 130),
            Size     = new System.Drawing.Size(450, 175),
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f),
            Enabled  = false
        };

        lblTimerDisplay = new System.Windows.Forms.Label
        {
            Text     = "00:00:00",
            Location = new System.Drawing.Point(10, 35),
            Size     = new System.Drawing.Size(400, 50),
            Font     = new System.Drawing.Font("Consolas", 20f, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.Gray
        };

        btnStartTimer = new System.Windows.Forms.Button
        {
            Text     = "开始计时",
            Location = new System.Drawing.Point(40, 120),
            Size     = new System.Drawing.Size(120, 50),
            BackColor = System.Drawing.Color.FromArgb(34, 139, 34),
            ForeColor = System.Drawing.Color.White
        };

        btnStopTimer = new System.Windows.Forms.Button
        {
            Text     = "停止计时",
            Location = new System.Drawing.Point(250, 120),
            Size     = new System.Drawing.Size(120, 50),
            Enabled  = false,
            BackColor = System.Drawing.Color.FromArgb(205, 92, 92),
            ForeColor = System.Drawing.Color.White
        };

        grpTimer.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            lblTimerDisplay, btnStartTimer, btnStopTimer
        });

        // 阶段控制
        grpPhaseControl = new System.Windows.Forms.GroupBox
        {
            Text     = "考试阶段控制",
            Location = new System.Drawing.Point(800, 325),
            Size     = new System.Drawing.Size(450, 200),
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f),
            Enabled  = false
        };

        lblCurrentPhase = new System.Windows.Forms.Label
        {
            Text      = "当前阶段：—",
            Location  = new System.Drawing.Point(12, 30),
            AutoSize  = true,
            Font      = new System.Drawing.Font("Microsoft YaHei", 10f, System.Drawing.FontStyle.Bold)
        };

        btnPhasePackageReady = MakePhaseButton("① 包就绪",    new System.Drawing.Point(15,  70));
        btnPhasePasswordSent = MakePhaseButton("② 密码下发",  new System.Drawing.Point(155, 70));
        btnPhaseRunning      = MakePhaseButton("③ 开始考试",  new System.Drawing.Point(295, 70));
        btnPhaseFinished     = MakePhaseButton("④ 考试结束",  new System.Drawing.Point(15, 130));
        btnPhaseCollecting   = MakePhaseButton("⑤ 收卷中",    new System.Drawing.Point(155, 130));
        btnPhaseCollected    = MakePhaseButton("⑥ 全部收完",  new System.Drawing.Point(295, 130));

        grpPhaseControl.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            lblCurrentPhase,
            btnPhasePackageReady, btnPhasePasswordSent, btnPhaseRunning,
            btnPhaseFinished, btnPhaseCollecting, btnPhaseCollected
        });

        // 广播通知
        grpNotice = new System.Windows.Forms.GroupBox
        {
            Text     = "广播通知",
            Location = new System.Drawing.Point(8, 650),
            Size     = new System.Drawing.Size(1240, 100),
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f),
            Enabled  = false
        };

        txtNoticeInput = new System.Windows.Forms.TextBox
        {
            Location    = new System.Drawing.Point(12, 35),
            Size        = new System.Drawing.Size(1000, 50),
            PlaceholderText = "输入通知内容后点击发送（将在下一次心跳回包中推送给所有客户端）"
        };

        btnSendNotice = new System.Windows.Forms.Button
        {
            Text     = "发送",
            Location = new System.Drawing.Point(1100, 30),
            Size     = new System.Drawing.Size(90, 40)
        };

        grpNotice.Controls.AddRange(new System.Windows.Forms.Control[] 
            { txtNoticeInput, btnSendNotice });

        // 磁盘清理
        grpDiskClean = new System.Windows.Forms.GroupBox
        {
            Text     = "磁盘清理（仅清理临时文件，保留考生答案）",
            Location = new System.Drawing.Point(8, 540),
            Size     = new System.Drawing.Size(1240, 80),
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f),
            Enabled  = false
        };

        btnSendCleanDisk = new System.Windows.Forms.Button
        {
            Text     = "清理考试临时文件",
            Location = new System.Drawing.Point(12, 30),
            Size     = new System.Drawing.Size(230, 40),
            BackColor = System.Drawing.Color.FromArgb(205, 92, 92),
            ForeColor = System.Drawing.Color.White,
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f, System.Drawing.FontStyle.Bold)
        };

        lblCleanStatus = new System.Windows.Forms.Label
        {
            Text      = "等待操作",
            Location  = new System.Drawing.Point(260, 35),
            AutoSize  = true,
            ForeColor = System.Drawing.Color.Gray,
            Font      = new System.Drawing.Font("Microsoft YaHei", 10f)
        };

        grpDiskClean.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            btnSendCleanDisk, lblCleanStatus
        });

        tabExam.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            btnActivateExam, lblActivateStatus,
            lblGrpcStatus, btnImportExcel, lblImportStatus,
            grpPackage, grpPassword, grpTimer, grpPhaseControl, grpNotice,
            grpDiskClean
        });
        
        // ============================================================
        // 收卷统计标签页 - 统计汇总区域
        // ============================================================
        grpStatsSummary = new System.Windows.Forms.GroupBox
        {
            Text     = "收题统计汇总",
            Location = new System.Drawing.Point(8, 5),
            Size     = new System.Drawing.Size(400, 100),
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f)
        };

        lblTotalStudents = new System.Windows.Forms.Label
        {
            Text     = "应提交人数：0",
            Location = new System.Drawing.Point(15, 25),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 9f)
        };

        lblSubmittedStudents = new System.Windows.Forms.Label
        {
            Text     = "已交卷人数：0",
            Location = new System.Drawing.Point(200, 25),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 9f, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.Green
        };

        lblAbsentStudents = new System.Windows.Forms.Label
        {
            Text     = "未交卷人数：0",
            Location = new System.Drawing.Point(420, 25),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 9f, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.Red
        };

        lblSubmitRate = new System.Windows.Forms.Label
        {
            Text     = "提交率：0%",
            Location = new System.Drawing.Point(200, 55),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 9f, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.DarkBlue
        };

        grpStatsSummary.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            lblTotalStudents, lblSubmittedStudents, lblAbsentStudents, lblSubmitRate
        });

        // ============================================================
        // 收卷统计标签页 - 操作按钮区域
        // ============================================================
        btnRefreshSubmissions = new System.Windows.Forms.Button
        {
            Text     = "刷新统计",
            Location = new System.Drawing.Point(tabStats.ClientSize.Width - 210, 5),
            Size     = new System.Drawing.Size(100, 35),
            Anchor   = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right
        };

        btnExportSubmissions = new System.Windows.Forms.Button
        {
            Text     = "导出统计表",
            Location = new System.Drawing.Point(tabStats.ClientSize.Width - 105, 5),
            Size     = new System.Drawing.Size(100, 35),
            Anchor   = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right,
            BackColor = System.Drawing.Color.FromArgb(34, 139, 34),
            ForeColor = System.Drawing.Color.White
        };

        // ============================================================
        // 收卷统计标签页 - 已提交记录表格
        // ============================================================
        lblSubmissionStats = new System.Windows.Forms.Label
        {
            Text      = "已提交考生列表",
            Location  = new System.Drawing.Point(8, 115),
            AutoSize  = true,
            Font      = new System.Drawing.Font("Microsoft YaHei", 9f, System.Drawing.FontStyle.Bold)
        };

        dgvSubmissions = new System.Windows.Forms.DataGridView
        {
            Location              = new System.Drawing.Point(8, 140),
            Size                 = new System.Drawing.Size(tabStats.ClientSize.Width - 16, 200),
            Anchor               = System.Windows.Forms.AnchorStyles.Top
                                 | System.Windows.Forms.AnchorStyles.Left
                                 | System.Windows.Forms.AnchorStyles.Right,
            AutoSizeColumnsMode  = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill,
            ReadOnly             = true,
            AllowUserToAddRows   = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible    = false,
            SelectionMode        = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect,
            Font                 = new System.Drawing.Font("Microsoft YaHei", 9f)
        };
        // 列定义
        dgvSubmissions.Columns.AddRange(
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "SubStudentId", HeaderText = "准考证号", FillWeight = 12 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "SubName",      HeaderText = "姓名",     FillWeight = 10 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "SubRoom",      HeaderText = "考场",     FillWeight = 10 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "SubSeat",      HeaderText = "座位",     FillWeight = 8  },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "SubStatus",    HeaderText = "提交状态", FillWeight = 10 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "SubTime",      HeaderText = "提交时间", FillWeight = 15 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "SubFiles",     HeaderText = "文件数",   FillWeight = 8  }
        );

        // ============================================================
        // 收卷统计标签页 - 未提交名单区域
        // ============================================================
        grpAbsentList = new System.Windows.Forms.GroupBox
        {
            Text     = "未提交考生列表",
            Location = new System.Drawing.Point(8, 350),
            Size     = new System.Drawing.Size(tabStats.ClientSize.Width - 16, 280),
            Anchor   = System.Windows.Forms.AnchorStyles.Top
                     | System.Windows.Forms.AnchorStyles.Left
                     | System.Windows.Forms.AnchorStyles.Right
                     | System.Windows.Forms.AnchorStyles.Bottom,
            Font     = new System.Drawing.Font("Microsoft YaHei", 10f)
        };

        lblAbsentStats = new System.Windows.Forms.Label
        {
            Text     = "未提交统计：",
            Location = new System.Drawing.Point(15, 25),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 9f)
        };

        lblAbsentCount = new System.Windows.Forms.Label
        {
            Text     = "0 人未提交",
            Location = new System.Drawing.Point(95, 25),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 9f, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.Red
        };

        dgvAbsentList = new System.Windows.Forms.DataGridView
        {
            Location              = new System.Drawing.Point(15, 55),
            Size                 = new System.Drawing.Size(grpAbsentList.Width - 30, grpAbsentList.Height - 70),
            Anchor               = System.Windows.Forms.AnchorStyles.Top
                                 | System.Windows.Forms.AnchorStyles.Left
                                 | System.Windows.Forms.AnchorStyles.Right
                                 | System.Windows.Forms.AnchorStyles.Bottom,
            AutoSizeColumnsMode  = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill,
            ReadOnly             = true,
            AllowUserToAddRows   = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible    = false,
            SelectionMode        = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect,
            Font                 = new System.Drawing.Font("Microsoft YaHei", 9f)
        };
        // 未提交名单列定义
        dgvAbsentList.Columns.AddRange(
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "AbsStudentId", HeaderText = "准考证号", FillWeight = 12 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "AbsName",      HeaderText = "姓名",     FillWeight = 10 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "AbsSchool",    HeaderText = "学校",     FillWeight = 15 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "AbsRoom",      HeaderText = "考场",     FillWeight = 10 },
            new System.Windows.Forms.DataGridViewTextBoxColumn { Name = "AbsSeat",      HeaderText = "座位号",   FillWeight = 8  }
        );

        grpAbsentList.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            lblAbsentStats, lblAbsentCount, dgvAbsentList
        });

        tabStats.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            grpStatsSummary, lblSubmissionStats, dgvSubmissions,
            grpAbsentList, btnRefreshSubmissions, btnExportSubmissions
        });

        // 添加到窗体
        Controls.Add(tabMain);
        this.ResumeLayout(false);
    }

    /// <summary>创建阶段按钮的辅助方法</summary>
    private static System.Windows.Forms.Button MakePhaseButton(string text, System.Drawing.Point loc)
        => new System.Windows.Forms.Button
        {
            Text     = text,
            Location = loc,
            Size     = new System.Drawing.Size(120, 40),
            Font     = new System.Drawing.Font("Microsoft YaHei", 9f)
        };

}