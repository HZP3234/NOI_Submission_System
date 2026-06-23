// 答题信息确认表窗体（自动计算文件信息，无需考生手动录入）
using NOI_Common.Proto;

namespace NOI_Client;

public class AnswerInfoForm : Form
{
    private readonly DataGridView _grid;
    private readonly Label        _lblStudent;
    private readonly Label        _lblTicketId;
    private readonly Label        _lblExamRoom;
    private readonly Label        _lblSeatNo;
    private readonly Label        _lblTime;
    private readonly Label        _lblWarning;
    private readonly Button       _btnConfirm;
    private readonly Button       _btnCancel;

    /// <summary>点击"确认"后返回 true；点击"取消"返回 false</summary>
    public bool Confirmed { get; private set; }

    /// <summary>
    /// 构造答题信息确认表
    /// </summary>
    /// <param name="student">考生信息</param>
    /// <param name="checkResults">检测结果</param>
    /// <param name="checkTime">检测时间</param>
    /// <param name="forceConfirm">强制确认模式（自动提交时为true），隐藏取消按钮</param>
    public AnswerInfoForm(
        Student student,
        List<DirectoryCheckResult> checkResults,
        DateTime checkTime,
        bool forceConfirm = false)
    {
        Text = "考生答题信息确认单";
        Size = new Size(820, 680);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Microsoft YaHei", 10f);

        int y = 15;

        // ── 标题
        var lblTitle = new Label
        {
            Text     = "NOIP 考生答题信息确认单",
            Location = new Point(250, y),
            AutoSize = true,
            Font     = new Font("Microsoft YaHei", 16f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 80, 160)
        };
        y += 42;

        // ── 考生基本信息
        var infoPanel = new TableLayoutPanel
        {
            Location  = new Point(30, y),
            Size      = new Size(740, 90),
            ColumnCount = 4,
            RowCount  = 2,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
            Font      = new Font("Microsoft YaHei", 10f)
        };
        infoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        infoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        infoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        infoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        infoPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        infoPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        void AddInfoCell(int col, int row, string label, string value)
        {
            var lbl = new Label { Text = label, Dock = DockStyle.Fill, Padding = new Padding(8, 4, 4, 4), BackColor = Color.FromArgb(240, 240, 240) };
            var val = new Label { Text = value, Dock = DockStyle.Fill, Padding = new Padding(4, 4, 8, 4), TextAlign = ContentAlignment.MiddleLeft };
            infoPanel.Controls.Add(lbl, col, row);
            infoPanel.Controls.Add(val, col + 1, row);
        }

        AddInfoCell(0, 0, "考号：", student.TicketId);
        AddInfoCell(2, 0, "姓名：", student.Name);
        AddInfoCell(0, 1, "考场：", student.ExamRoomId);
        AddInfoCell(2, 1, "座号：", student.SeatNo);

        y += 100;

        // ── 检测时间
        _lblTime = new Label
        {
            Text     = $"检测时间：{checkTime:yyyy-MM-dd HH:mm:ss}",
            Location = new Point(30, y),
            AutoSize = true,
            ForeColor = Color.Gray
        };
        y += 25;

        // ── DataGridView：答题文件列表
        _grid = new DataGridView
        {
            Location  = new Point(30, y),
            Size      = new Size(740, 300),
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 32,
            RowTemplate = { Height = 26 },
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Microsoft YaHei", 10f),
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        // 列定义
        var colIndex = new DataGridViewTextBoxColumn
        {
            HeaderText = "题号", Width = 60, ReadOnly = true
        };
        var colFileName = new DataGridViewTextBoxColumn
        {
            HeaderText = "源程序文件名", Width = 200, ReadOnly = true
        };
        var colFileSize = new DataGridViewTextBoxColumn
        {
            HeaderText = "文件大小(字节)", Width = 120, ReadOnly = true
        };
        var colMd5 = new DataGridViewTextBoxColumn
        {
            HeaderText = "MD5", Width = 220, ReadOnly = true
        };
        var colStatus = new DataGridViewTextBoxColumn
        {
            HeaderText = "状态", Width = 100, ReadOnly = true
        };

        _grid.Columns.AddRange(new DataGridViewColumn[] { colIndex, colFileName, colFileSize, colMd5, colStatus });

        // 填充数据
        int idx = 1;
        foreach (var r in checkResults)
        {
            var row = new DataGridViewRow();
            row.Cells.Add(new DataGridViewTextBoxCell { Value = idx.ToString() });
            row.Cells.Add(new DataGridViewTextBoxCell
            {
                Value = r.Passed ? Path.GetFileName(r.FilePath ?? "") : "（未提交）"
            });
            row.Cells.Add(new DataGridViewTextBoxCell
            {
                Value = r.Passed ? r.FileSize.ToString() : "—"
            });
            row.Cells.Add(new DataGridViewTextBoxCell
            {
                Value = r.Passed ? r.FileMd5 : "—"
            });
            row.Cells.Add(new DataGridViewTextBoxCell
            {
                Value = r.Passed ? "✔ 正常" : "✗ 成绩记0分",
                Style = new DataGridViewCellStyle
                {
                    ForeColor = r.Passed ? Color.Green : Color.Red,
                    Font = new Font("Microsoft YaHei", 10f, FontStyle.Bold)
                }
            });

            // 未通过的整行标红
            if (!r.Passed)
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(255, 230, 230);
            }
            _grid.Rows.Add(row);
            idx++;
        }

        // 设置列头背景色
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 80, 160);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 10f, FontStyle.Bold);
        _grid.EnableHeadersVisualStyles = false;

        y += 305;

        // ── 警告
        _lblWarning = new Label
        {
            Text     = "请确认正确之后再提交",
            Location = new Point(30, y),
            Size     = new Size(740, 35),
            ForeColor = Color.FromArgb(200, 60, 0),
            Font     = new Font("Microsoft YaHei", 10f, FontStyle.Bold),
            BackColor = Color.FromArgb(255, 245, 230),
            Padding  = new Padding(8, 4, 8, 4)
        };
        y += 35;

        // ── 按钮
        _btnConfirm = new Button
        {
            Text      = "请完成签名",
            Location  = forceConfirm ? new Point(450, y) : new Point(450, y),
            Size      = new Size(320, 42),
            BackColor = Color.FromArgb(30, 100, 200),
            ForeColor = Color.White,
            Font      = new Font("Microsoft YaHei", 12f, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            DialogResult = DialogResult.OK
        };
        _btnConfirm.Click += (_, _) => { Confirmed = true; };

        _btnCancel = new Button
        {
            Text          = "取消",
            Location      = new Point(620, y),
            Size          = new Size(100, 42),
            DialogResult  = DialogResult.Cancel,
            Visible       = !forceConfirm  // 强制确认模式下隐藏取消按钮
        };

        Controls.AddRange(new Control[]
        {
            lblTitle, infoPanel, _lblTime, _grid, _lblWarning, _btnConfirm, _btnCancel
        });

        AcceptButton = _btnConfirm;
        if (!forceConfirm) CancelButton = _btnCancel;  // 强制确认模式下禁用 ESC 取消

        // 强制确认模式：标题变为红色警告
        if (forceConfirm)
        {
            _lblWarning.Text = "考试已结束，请仔细核对答题信息，确认后完成电子签名";
            _lblWarning.ForeColor = Color.Red;
            _lblWarning.BackColor = Color.FromArgb(255, 235, 235);
        }
    }
}
