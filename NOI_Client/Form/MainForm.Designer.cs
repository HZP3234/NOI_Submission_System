namespace NOI_Client;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;
    
    // 公共控件
    private System.Windows.Forms.TabControl tabMain;
    private System.Windows.Forms.TabPage    tabLogin;
    private System.Windows.Forms.TabPage    tabExamInfo;
    private System.Windows.Forms.TabPage    tabUpload;

    // 登录标签页
    private System.Windows.Forms.GroupBox    grpLogin;
    private System.Windows.Forms.Label       lblExamIDHint;
    private System.Windows.Forms.TextBox     txtExamID;
    private System.Windows.Forms.Label       lblIDCardHint;
    private System.Windows.Forms.TextBox     txtIDCard;
    private System.Windows.Forms.Button      btnLogin;

    // 考试信息标签页
    private System.Windows.Forms.GroupBox    grpStudentInfo;
    private System.Windows.Forms.Label       lblStudentName;
    private System.Windows.Forms.Label       lblStudentId;
    private System.Windows.Forms.Label       lblSchool;
    private System.Windows.Forms.Label       lblSeat;
    private System.Windows.Forms.GroupBox    grpExamInfo;
    private System.Windows.Forms.Label       lblExamPhase;
    private System.Windows.Forms.Label       lblProblemCount;
    private System.Windows.Forms.GroupBox    grpServerInfo;
    private System.Windows.Forms.Label       lblServerStatus;
    private System.Windows.Forms.Label       lblLastSync;

    // 上传标签页
    private System.Windows.Forms.GroupBox    grpUpload;
    private System.Windows.Forms.Button      btnUpload;
    private System.Windows.Forms.Label       lblUploadStatus;
    private System.Windows.Forms.ProgressBar pbUpload;

    // 状态栏
    private System.Windows.Forms.StatusStrip statusStrip1;
    private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabel1;
    private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabel2;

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
        Text          = "NOI 试题收发系统 - 客户端";
        Size          = new System.Drawing.Size(950, 650);
        MinimumSize   = new System.Drawing.Size(850, 550);
        StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;

        // TabControl
        tabMain = new System.Windows.Forms.TabControl
        {
            Dock     = System.Windows.Forms.DockStyle.Fill,
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        // 标签页：登录
        tabLogin = new System.Windows.Forms.TabPage("登录");
        tabMain.TabPages.Add(tabLogin);

        // 标签页：考试信息
        tabExamInfo = new System.Windows.Forms.TabPage("考试信息");
        tabMain.TabPages.Add(tabExamInfo);

        // 标签页：上传
        tabUpload = new System.Windows.Forms.TabPage("上传文件");
        tabMain.TabPages.Add(tabUpload);
        
        // "登录"标签页
        grpLogin = new System.Windows.Forms.GroupBox
        {
            Text     = "考生登录",
            Location = new System.Drawing.Point(180, 120),
            Size     = new System.Drawing.Size(600, 300),
            Font     = new System.Drawing.Font("Microsoft YaHei", 12f)
        };

        lblExamIDHint = new System.Windows.Forms.Label
        {
            Text     = "准考证号：",
            Location = new System.Drawing.Point(100, 60),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 12f)
        };

        txtExamID = new System.Windows.Forms.TextBox
        {
            Location = new System.Drawing.Point(250, 55),
            Size     = new System.Drawing.Size(300, 35),
            Font     = new System.Drawing.Font("Microsoft YaHei", 12f)
        };

        lblIDCardHint = new System.Windows.Forms.Label
        {
            Text     = "身份证号后4位：",
            Location = new System.Drawing.Point(40, 120),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 12f)
        };

        txtIDCard = new System.Windows.Forms.TextBox
        {
            Location = new System.Drawing.Point(250, 115),
            Size     = new System.Drawing.Size(300, 35),
            Font     = new System.Drawing.Font("Microsoft YaHei", 12f)
        };

        btnLogin = new System.Windows.Forms.Button
        {
            Text      = "登录",
            Location  = new System.Drawing.Point(220, 180),
            Size      = new System.Drawing.Size(160, 50),
            BackColor = System.Drawing.Color.FromArgb(34, 139, 34),
            ForeColor = System.Drawing.Color.White,
            Font      = new System.Drawing.Font("Microsoft YaHei", 13f, System.Drawing.FontStyle.Bold)
        };

        grpLogin.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            lblExamIDHint, txtExamID, lblIDCardHint, txtIDCard, btnLogin
        });

        tabLogin.Controls.Add(grpLogin);
        
        // "考试信息"标签页
        // 学生信息
        grpStudentInfo = new System.Windows.Forms.GroupBox
        {
            Text     = "学生信息",
            Location = new System.Drawing.Point(30, 30),
            Size     = new System.Drawing.Size(420, 200),
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        lblStudentName = new System.Windows.Forms.Label
        {
            Text     = "姓名：",
            Location = new System.Drawing.Point(30, 50),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        lblStudentId = new System.Windows.Forms.Label
        {
            Text     = "准考证号：",
            Location = new System.Drawing.Point(30, 80),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        lblSchool = new System.Windows.Forms.Label
        {
            Text     = "学校：",
            Location = new System.Drawing.Point(30, 110),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        lblSeat = new System.Windows.Forms.Label
        {
            Text     = "座位：",
            Location = new System.Drawing.Point(30, 140),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        grpStudentInfo.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            lblStudentName, lblStudentId, lblSchool, lblSeat
        });

        // 考试信息
        grpExamInfo = new System.Windows.Forms.GroupBox
        {
            Text     = "考试信息",
            Location = new System.Drawing.Point(470, 30),
            Size     = new System.Drawing.Size(450, 200),
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        lblExamPhase = new System.Windows.Forms.Label
        {
            Text     = "考试阶段：",
            Location = new System.Drawing.Point(30, 50),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        lblProblemCount = new System.Windows.Forms.Label
        {
            Text     = "题目数量：",
            Location = new System.Drawing.Point(30, 80),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        grpExamInfo.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            lblExamPhase, lblProblemCount
        });

        // 服务器信息
        grpServerInfo = new System.Windows.Forms.GroupBox
        {
            Text     = "服务器信息",
            Location = new System.Drawing.Point(30, 250),
            Size     = new System.Drawing.Size(890, 120),
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        lblServerStatus = new System.Windows.Forms.Label
        {
            Text     = "服务器状态：",
            Location = new System.Drawing.Point(30, 50),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        lblLastSync = new System.Windows.Forms.Label
        {
            Text     = "最后同步：",
            Location = new System.Drawing.Point(450, 50),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        grpServerInfo.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            lblServerStatus, lblLastSync
        });

        tabExamInfo.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            grpStudentInfo, grpExamInfo, grpServerInfo
        });
        
        // "上传文件"标签页
        grpUpload = new System.Windows.Forms.GroupBox
        {
            Text     = "上传文件",
            Location = new System.Drawing.Point(30, 30),
            Size     = new System.Drawing.Size(890, 480),
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        btnUpload = new System.Windows.Forms.Button
        {
            Text      = "上传文件",
            Location  = new System.Drawing.Point(350, 120),
            Size      = new System.Drawing.Size(180, 60),
            BackColor = System.Drawing.Color.FromArgb(34, 139, 34),
            ForeColor = System.Drawing.Color.White,
            Font      = new System.Drawing.Font("Microsoft YaHei", 13f, System.Drawing.FontStyle.Bold)
        };

        lblUploadStatus = new System.Windows.Forms.Label
        {
            Text     = "准备上传",
            Location = new System.Drawing.Point(320, 200),
            AutoSize = true,
            Font     = new System.Drawing.Font("Microsoft YaHei", 11f)
        };

        pbUpload = new System.Windows.Forms.ProgressBar
        {
            Location = new System.Drawing.Point(220, 240),
            Size     = new System.Drawing.Size(450, 25),
            Visible  = false
        };

        grpUpload.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            btnUpload, lblUploadStatus, pbUpload
        });

        tabUpload.Controls.Add(grpUpload);

        // 状态栏
        statusStrip1 = new System.Windows.Forms.StatusStrip
        {
            Size = new System.Drawing.Size(950, 30)
        };

        toolStripStatusLabel1 = new System.Windows.Forms.ToolStripStatusLabel
        {
            Text = "未登录",
            Font = new System.Drawing.Font("Microsoft YaHei", 10f)
        };

        toolStripStatusLabel2 = new System.Windows.Forms.ToolStripStatusLabel
        {
            Text = "服务状态：未连接",
            Font = new System.Drawing.Font("Microsoft YaHei", 10f),
            Spring = true,
            Alignment = System.Windows.Forms.ToolStripItemAlignment.Right
        };

        statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[]
        {
            toolStripStatusLabel1, toolStripStatusLabel2
        });

        // 添加到窗体
        Controls.Add(tabMain);
        Controls.Add(statusStrip1);
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    private System.Windows.Forms.Button MakePhaseButton(string text, System.Drawing.Point loc)
        => new System.Windows.Forms.Button
        {
            Text     = text,
            Location = loc,
            Size     = new System.Drawing.Size(120, 40),
            Font     = new System.Drawing.Font("Microsoft YaHei", 9f)
        };
}
