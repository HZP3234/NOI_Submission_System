// 签名窗体（考生用鼠标签名）
namespace NOI_Client;

public partial class SignatureForm : Form
{
    private readonly SignaturePad _sigPad;
    private readonly Label       _lblTitle;
    private readonly Label       _lblHint;
    private readonly Button      _btnClear;
    private readonly Button      _btnOk;
    private readonly Button      _btnCancel;

    public byte[]? SignatureImage { get; private set; }

    public SignatureForm(string title = "考生签名", string hint = "请用鼠标在下方区域签名")
    {
        Text = title;
        Size = new Size(700, 620);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Microsoft YaHei", 11f);

        var y = 20;
        // 标题
        _lblTitle = new Label
        {
            Text     = title,
            Location = new Point(30, y),
            AutoSize = true,
            Font     = new Font("Microsoft YaHei", 14f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 80, 160)
        };
        y += 45;

        // 提示
        _lblHint = new Label
        {
            Text     = hint,
            Location = new Point(30, y),
            AutoSize = true,
            ForeColor = Color.Gray
        };
        y += 30;

        // 签名画板（宽 640，高 350）
        _sigPad = new SignaturePad
        {
            Location = new Point(30, y),
            Size     = new Size(640, 350)
        };
        y += 350 + 20; // 画板底部 + 间距

        // 按钮行（清空居左，确认居中，取消居右）
        var btnY = y;
        var totalBtnW = 100 + 130 + 100 + 40; // 三个按钮 + 间距
        var startX = (700 - totalBtnW) / 2;

        _btnClear = new Button
        {
            Text     = "清空",
            Location = new Point(startX, btnY),
            Size     = new Size(100, 40),
            BackColor = Color.LightGray,
            FlatStyle = FlatStyle.Flat,
            Font     = new Font("Microsoft YaHei", 10f)
        };
        _btnClear.Click += (_, _) => _sigPad.Clear();

        _btnOk = new Button
        {
            Text      = "确认签名",
            Location  = new Point(startX + 100 + 20, btnY),
            Size      = new Size(130, 40),
            BackColor = Color.FromArgb(34, 139, 34),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Microsoft YaHei", 10f),
            DialogResult = DialogResult.OK
        };
        _btnOk.Click += OnConfirm;

        _btnCancel = new Button
        {
            Text          = "取消",
            Location      = new Point(startX + 100 + 20 + 130 + 20, btnY),
            Size          = new Size(100, 40),
            FlatStyle     = FlatStyle.Flat,
            Font          = new Font("Microsoft YaHei", 10f),
            DialogResult  = DialogResult.Cancel
        };

        Controls.AddRange(new Control[] { _lblTitle, _lblHint, _sigPad, _btnClear, _btnOk, _btnCancel });
        AcceptButton = _btnOk;
        CancelButton = _btnCancel;
    }

    private void OnConfirm(object? sender, EventArgs e)
    {
        if (_sigPad.IsEmpty)
        {
            MessageBox.Show("请先签名后再确认", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }
        SignatureImage = _sigPad.ExportToPng();
    }
}
