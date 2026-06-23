// 题目名称编辑窗体
namespace NOI_Server;

partial class ProblemNamesForm
{
    private System.ComponentModel.IContainer? components = null;

    private System.Windows.Forms.Panel       pnlScroll;
    private System.Windows.Forms.Button      btnConfirm;
    private System.Windows.Forms.Button      btnCancel;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    /// <summary>
    /// 根据题目数量动态生成若干行 Label + TextBox。
    /// </summary>
    private void InitializeComponent(int count, IReadOnlyList<string>? existing)
    {
        components = new System.ComponentModel.Container();
        SuspendLayout();

        // ── 窗体属性
        Text            = "设置题目名称";
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox     = false;
        MinimizeBox     = false;
        StartPosition   = System.Windows.Forms.FormStartPosition.CenterParent;
        Font            = new System.Drawing.Font("Microsoft YaHei", 10f);

        // 每行高 44px，最多显示 8 行，超出滚动
        const int rowH   = 44;
        const int maxVis = 8;
        int visRows      = Math.Min(count, maxVis);
        int panelH       = visRows * rowH + 8;
        int formW        = 420;
        int formH        = panelH + 80; // 留底部按钮

        ClientSize = new System.Drawing.Size(formW, formH);

        // ── 滚动面板（容纳所有行）
        pnlScroll = new System.Windows.Forms.Panel
        {
            Location       = new System.Drawing.Point(0, 0),
            Size           = new System.Drawing.Size(formW, panelH),
            AutoScroll     = true,
            BorderStyle    = System.Windows.Forms.BorderStyle.None
        };

        for (int i = 0; i < count; i++)
        {
            var lbl = new System.Windows.Forms.Label
            {
                Text     = $"{i + 1}题：",
                Location = new System.Drawing.Point(12, i * rowH + 10),
                Size     = new System.Drawing.Size(70, 26),
                TextAlign = System.Drawing.ContentAlignment.MiddleRight
            };

            var tb = new System.Windows.Forms.TextBox
            {
                Location        = new System.Drawing.Point(88, i * rowH + 10),
                Size            = new System.Drawing.Size(300, 26),
                Text            = (existing != null && i < existing.Count)
                                    ? existing[i]
                                    : $"题目{i + 1}",
                MaxLength       = 64,
                PlaceholderText = $"题目 {i + 1} 的名称（如 aplusb）"
            };

            _textBoxes.Add(tb);
            pnlScroll.Controls.AddRange(new System.Windows.Forms.Control[] { lbl, tb });
        }

        // ── 底部按钮
        btnConfirm = new System.Windows.Forms.Button
        {
            Text      = "确认",
            Size      = new System.Drawing.Size(110, 38),
            Location  = new System.Drawing.Point(formW / 2 - 125, panelH + 14),
            BackColor = System.Drawing.Color.FromArgb(34, 139, 34),
            ForeColor = System.Drawing.Color.White,
            Font      = new System.Drawing.Font("Microsoft YaHei", 10f, System.Drawing.FontStyle.Bold),
            FlatStyle = System.Windows.Forms.FlatStyle.Flat
        };
        btnConfirm.FlatAppearance.BorderSize = 0;

        btnCancel = new System.Windows.Forms.Button
        {
            Text      = "取消",
            Size      = new System.Drawing.Size(110, 38),
            Location  = new System.Drawing.Point(formW / 2 + 15, panelH + 14),
            FlatStyle = System.Windows.Forms.FlatStyle.Flat
        };

        Controls.AddRange(new System.Windows.Forms.Control[] { pnlScroll, btnConfirm, btnCancel });
        ResumeLayout(false);
    }
}
