//电子签名画板控件（支持鼠标/触摸书写）
using System.Drawing.Drawing2D;

namespace NOI_Client;

public class SignaturePad : Panel
{
    private readonly List<List<Point>> _strokes = new();   // 所有笔画
    private List<Point> _currentStroke = new();             // 当前笔画
    private bool _isDrawing;
    private bool _eraserMode;

    public Color PenColor { get; set; } = Color.Black;
    public int PenWidth { get; set; } = 3;
    public bool IsEmpty => _strokes.Count == 0;

    public SignaturePad()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
        BorderStyle = BorderStyle.FixedSingle;
        Cursor = Cursors.Cross;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _isDrawing = true;
            _currentStroke = new List<Point> { e.Location };
            Invalidate();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!_isDrawing) return;

        if (_eraserMode)
        {
            // 橡皮擦：移除经过的笔画
            var rect = new Rectangle(e.X - PenWidth * 5, e.Y - PenWidth * 5, PenWidth * 10, PenWidth * 10);
            _strokes.RemoveAll(s => s.Any(p => rect.Contains(p)));
            _currentStroke.Clear();
        }
        else
        {
            _currentStroke.Add(e.Location);
        }
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!_isDrawing) return;
        _isDrawing = false;

        if (!_eraserMode && _currentStroke.Count > 0)
        {
            _strokes.Add(_currentStroke);
            _currentStroke = new List<Point>();
        }
    }

    public void SetEraser(bool enabled)
    {
        _eraserMode = enabled;
        Cursor = enabled ? Cursors.Hand : Cursors.Cross;
    }

    public void Clear()
    {
        _strokes.Clear();
        _currentStroke.Clear();
        Invalidate();
    }

    /// <summary>导出为 PNG 图片字节数组</summary>
    public byte[] ExportToPng()
    {
        using var bmp = new Bitmap(Width, Height);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        DrawStrokes(g);
        using var ms = new MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return ms.ToArray();
    }

    /// <summary>导出为透明背景 PNG</summary>
    public Bitmap ExportToBitmap()
    {
        var bmp = new Bitmap(Width, Height);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);
        DrawStrokes(g);
        return bmp;
    }

    private void DrawStrokes(Graphics g)
    {
        using var pen = new Pen(PenColor, PenWidth);
        pen.LineJoin = LineJoin.Round;
        pen.StartCap = LineCap.Round;
        pen.EndCap = LineCap.Round;

        foreach (var stroke in _strokes)
        {
            DrawStroke(g, pen, stroke);
        }
        if (_currentStroke.Count > 0)
        {
            DrawStroke(g, pen, _currentStroke);
        }
    }

    private static void DrawStroke(Graphics g, Pen pen, List<Point> points)
    {
        if (points.Count < 2) return;
        using var path = new GraphicsPath();
        path.AddLine(points[0], points[1]);
        for (int i = 2; i < points.Count; i++)
        {
            path.AddLine(points[i - 1], points[i]);
        }
        g.DrawPath(pen, path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        DrawStrokes(e.Graphics);
    }
}
