// 题目名称编辑窗体
namespace NOI_Server;

/// <summary>
/// 弹出式窗体：每个 TextBox 对应一道题目名称，点击"确认"后返回列表。
/// 用法：
///   using var f = new ProblemNamesForm(count, existingNames);
///   if (f.ShowDialog(owner) == DialogResult.OK)
///       names = f.ProblemNames;
/// </summary>
public partial class ProblemNamesForm : Form
{
    /// <summary>确认后由外部读取的题目名称列表（顺序同 TextBox 从上到下）</summary>
    public List<string> ProblemNames { get; private set; } = new();

    private readonly List<TextBox> _textBoxes = new();

    public ProblemNamesForm(int count, IReadOnlyList<string>? existingNames = null)
    {
        InitializeComponent(count, existingNames);
        WireEvents();
    }

    private void WireEvents()
    {
        btnConfirm.Click += OnConfirm;
        btnCancel.Click  += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
    }

    private void OnConfirm(object? sender, EventArgs e)
    {
        ProblemNames.Clear();
        foreach (var tb in _textBoxes)
        {
            var name = tb.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show($"第 {_textBoxes.IndexOf(tb) + 1} 题名称不能为空，请填写完整。",
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tb.Focus();
                return;
            }
            ProblemNames.Add(name);
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
