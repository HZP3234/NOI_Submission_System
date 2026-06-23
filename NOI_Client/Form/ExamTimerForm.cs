// 考试倒计时悬浮窗
namespace NOI_Client;

public sealed class ExamTimerForm : Form
{
    // ── 控件
    private readonly Label _lblTitle  = new();
    private readonly Label _lblTime   = new();
    private readonly Label _lblStatus = new();
    private readonly Panel _panel     = new();

    // ── 本地 1 秒计时（保证两次心跳之间画面平滑倒数）
    private readonly System.Windows.Forms.Timer _tick = new() { Interval = 1000 };

    // ── 状态
    private int  _remaining  = -1;   // 服务端同步的剩余秒数；-1 = 未开始
    private bool _examEnded;
    private bool _allowClose;        // 仅考试结束后由代码设置为 true
    private bool _autoSubmitTriggered; // 防止重复触发自动交卷

    /// <summary>考试时间结束事件（触发自动交卷）</summary>
    public event Action? OnExamEnded;

    public ExamTimerForm()
    {
        BuildUI();
        _tick.Tick += OnTick;
    }

    // ══════════════════════════════════════════════════════
    // 公共 API — 由 MainForm 在 UI 线程调用
    // ══════════════════════════════════════════════════════

    /// <summary>
    /// 心跳 ACK 每 5 秒调用一次，校准剩余秒数。
    /// remaining &lt; 0 → 计时未开始；= 0 → 考试结束；&gt; 0 → 正常倒计时。
    /// </summary>
    public void SyncRemaining(int remaining)
    {
        if (_examEnded) return;

        _remaining = remaining;

        if (remaining < 0)
        {
            // 考试尚未开始
            _tick.Stop();
            SetTimeText("--:--:--");
            SetStatus("等待考试开始", Color.Gray);
            return;
        }

        if (remaining == 0)
        {
            HandleExamEnd();
            return;
        }

        // 正常倒计时：更新显示 + 确保本地 tick 在跑
        RefreshDisplay(remaining);
        if (!_tick.Enabled)
            _tick.Start();
    }

    /// <summary>定位到屏幕工作区右上角，外部可再次调用以重置位置。</summary>
    public void PositionToTopRight()
    {
        var area  = Screen.FromControl(this).WorkingArea;
        this.Left = area.Right - this.Width  - 10;
        this.Top  = area.Top   + 10;
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_remaining <= 0) return;

        _remaining--;

        if (_remaining <= 0)
        {
            HandleExamEnd();
            return;
        }

        RefreshDisplay(_remaining);
    }

    private void RefreshDisplay(int secs)
    {
        var ts = TimeSpan.FromSeconds(secs);
        // 始终显示 时:分:秒（超过 24h 也正确）
        string text = secs >= 3600
            ? $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"00:{ts.Minutes:D2}:{ts.Seconds:D2}";
        SetTimeText(text);

        if (secs <= 600)               // ≤ 10 分钟：红色警告
        {
            _lblTime.ForeColor = Color.OrangeRed;
            SetStatus("⚠ 即将结束！", Color.OrangeRed);
        }
        else if (secs <= 1800)         // ≤ 30 分钟：橙色提示
        {
            _lblTime.ForeColor = Color.DarkOrange;
            SetStatus("考试进行中", Color.DarkOrange);
        }
        else
        {
            _lblTime.ForeColor = Color.FromArgb(0, 200, 80);
            SetStatus("考试进行中", Color.FromArgb(0, 160, 60));
        }
    }

    private void HandleExamEnd()
    {
        _examEnded = true;
        _tick.Stop();
        SetTimeText("00:00:00");
        _lblTime.ForeColor = Color.Red;
        SetStatus("考试已结束", Color.Red);

        // 触发自动交卷事件（仅触发一次）
        if (!_autoSubmitTriggered)
        {
            _autoSubmitTriggered = true;
            OnExamEnded?.Invoke();
        }

        // 5 秒后自动隐藏
        var t = new System.Windows.Forms.Timer { Interval = 5000 };
        t.Tick += (_, _) =>
        {
            t.Stop();
            t.Dispose();
            _allowClose = true;
            this.Hide();
        };
        t.Start();
    }

    // ── 线程安全的文本设置（以防误从非 UI 线程调用）
    private void SetTimeText(string text)
    {
        if (_lblTime.InvokeRequired) _lblTime.Invoke(() => _lblTime.Text = text);
        else _lblTime.Text = text;
    }

    private void SetStatus(string text, Color color)
    {
        if (_lblStatus.InvokeRequired)
        {
            _lblStatus.Invoke(() => { _lblStatus.Text = text; _lblStatus.ForeColor = color; });
        }
        else
        {
            _lblStatus.Text      = text;
            _lblStatus.ForeColor = color;
        }
    }

    // ══════════════════════════════════════════════════════
    // 窗体行为
    // ══════════════════════════════════════════════════════

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            return;
        }
        base.OnFormClosing(e);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        ApplyRoundedRegion();
        PositionToTopRight();
    }

    private void BuildUI()
    {
        this.FormBorderStyle = FormBorderStyle.None;
        this.TopMost         = true;
        this.ShowInTaskbar   = false;
        this.StartPosition   = FormStartPosition.Manual;
        this.BackColor       = Color.FromArgb(28, 28, 38);
        this.Size            = new Size(300, 120);
        this.Opacity         = 0.93;

        // ── 面板（整体内边距）
        _panel.Dock      = DockStyle.Fill;
        _panel.BackColor = Color.Transparent;
        _panel.Padding   = new Padding(10, 8, 10, 8);

        // ── 标题行
        _lblTitle.Text      = "NOI 剩余时间";
        _lblTitle.Font      = new Font("微软雅黑", 9f, FontStyle.Regular);
        _lblTitle.ForeColor = Color.FromArgb(170, 170, 195);
        _lblTitle.AutoSize  = false;
        _lblTitle.Dock      = DockStyle.Top;
        _lblTitle.Height    = 22;
        _lblTitle.TextAlign = ContentAlignment.MiddleCenter;

        // ── 大数字时间（Consolas 等宽，保证数字不抖动）
        _lblTime.Text      = "--:--:--";
        _lblTime.Font      = new Font("Consolas", 26f, FontStyle.Bold);
        _lblTime.ForeColor = Color.FromArgb(0, 200, 80);
        _lblTime.AutoSize  = false;
        _lblTime.Dock      = DockStyle.Fill;
        _lblTime.TextAlign = ContentAlignment.MiddleCenter;

        // ── 状态行
        _lblStatus.Text      = "等待考试开始";
        _lblStatus.Font      = new Font("微软雅黑", 8f, FontStyle.Regular);
        _lblStatus.ForeColor = Color.Gray;
        _lblStatus.AutoSize  = false;
        _lblStatus.Dock      = DockStyle.Bottom;
        _lblStatus.Height    = 20;
        _lblStatus.TextAlign = ContentAlignment.MiddleCenter;

        _panel.Controls.Add(_lblTime);
        _panel.Controls.Add(_lblTitle);
        _panel.Controls.Add(_lblStatus);
        this.Controls.Add(_panel);

        // ── 拖拽支持（监考老师可拖动窗口到合适位置）
        bool   dragging  = false;
        Point  dragOrig  = Point.Empty;

        MouseEventHandler mouseDown = (_, ev) =>
        {
            if (ev.Button == MouseButtons.Left) { dragging = true; dragOrig = ev.Location; }
        };
        MouseEventHandler mouseMove = (_, ev) =>
        {
            if (!dragging) return;
            var screen = PointToScreen(ev.Location);
            this.Location = new Point(screen.X - dragOrig.X, screen.Y - dragOrig.Y);
        };
        MouseEventHandler mouseUp = (_, _) => dragging = false;

        foreach (Control c in new Control[] { this, _panel, _lblTitle, _lblTime, _lblStatus })
        {
            c.MouseDown += mouseDown;
            c.MouseMove += mouseMove;
            c.MouseUp   += mouseUp;
        }
    }

    private void ApplyRoundedRegion()
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        const int r = 12;
        int w = this.Width, h = this.Height;
        path.AddArc(0,     0,     r, r, 180, 90);
        path.AddArc(w - r, 0,     r, r, 270, 90);
        path.AddArc(w - r, h - r, r, r,   0, 90);
        path.AddArc(0,     h - r, r, r,  90, 90);
        path.CloseAllFigures();
        this.Region = new Region(path);
    }
}
