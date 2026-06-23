// 壁纸设置工具 — 将考生信息以壁纸形式显示在桌面上
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace NOI_Client;

public static class WallpaperHelper
{
    // P/Invoke: 设置系统壁纸
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

    private const int SPI_SETDESKWALLPAPER = 0x0014;
    private const int SPIF_UPDATEINIFILE = 0x01;
    private const int SPIF_SENDCHANGE = 0x02;

    /// <summary>
    /// 生成并设置考生信息壁纸
    /// </summary>
    /// <param name="ticketId">准考证号</param>
    /// <param name="name">考生姓名</param>
    /// <param name="examRoom">考场号</param>
    /// <param name="seatNo">座位号</param>
    /// <returns>壁纸图片保存路径</returns>
    public static string SetStudentWallpaper(string ticketId, string name, string examRoom, string seatNo)
    {
        // 创建壁纸图像
        using var bitmap = CreateWallpaperImage(ticketId, name, examRoom, seatNo);

        // 保存到临时目录
        var tempPath = Path.Combine(Path.GetTempPath(), "noi_wallpaper.bmp");
        bitmap.Save(tempPath, System.Drawing.Imaging.ImageFormat.Bmp);

        // 设置系统壁纸
        SystemParametersInfo(
            SPI_SETDESKWALLPAPER,
            0,
            tempPath,
            SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);

        Console.WriteLine($"[壁纸] 已设置桌面壁纸: {tempPath}");
        return tempPath;
    }

    /// <summary>
    /// 创建考生信息壁纸图像
    /// </summary>
    private static Bitmap CreateWallpaperImage(string ticketId, string name, string examRoom, string seatNo)
    {
        // 获取屏幕尺寸
        var screenWidth = Screen.PrimaryScreen?.Bounds.Width ?? 1920;
        var screenHeight = Screen.PrimaryScreen?.Bounds.Height ?? 1080;

        var bitmap = new Bitmap(screenWidth, screenHeight);
        using var g = Graphics.FromImage(bitmap);

        // 设置高质量渲染
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        // 绘制背景渐变
        using var bgBrush = new LinearGradientBrush(
            new Rectangle(0, 0, screenWidth, screenHeight),
            Color.FromArgb(30, 60, 120),   // 深蓝色
            Color.FromArgb(15, 30, 80),   // 更深的蓝色
            LinearGradientMode.Vertical);
        g.FillRectangle(bgBrush, 0, 0, screenWidth, screenHeight);

        // 绘制网格线（增加科技感）
        using var gridPen = new Pen(Color.FromArgb(30, 100, 180), 1);
        for (int x = 0; x < screenWidth; x += 50)
            g.DrawLine(gridPen, x, 0, x, screenHeight);
        for (int y = 0; y < screenHeight; y += 50)
            g.DrawLine(gridPen, 0, y, screenWidth, y);

        // 中心信息卡片背景
        var cardWidth = 600;
        var cardHeight = 400;
        var cardX = (screenWidth - cardWidth) / 2;
        var cardY = (screenHeight - cardHeight) / 2;

        using var cardBg = new SolidBrush(Color.FromArgb(200, 20, 40, 100));
        using var cardPen = new Pen(Color.FromArgb(100, 100, 200), 2);
        g.FillRectangle(cardBg, cardX, cardY, cardWidth, cardHeight);
        g.DrawRectangle(cardPen, cardX, cardY, cardWidth, cardHeight);

        // 绘制标题
        using var titleFont = new Font("Microsoft YaHei UI", 36, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Color.FromArgb(255, 255, 200));
        var title = "NOI 考试信息";
        var titleSize = g.MeasureString(title, titleFont);
        g.DrawString(title, titleFont, titleBrush,
            (screenWidth - titleSize.Width) / 2, cardY + 30);

        // 分隔线
        using var linePen = new Pen(Color.FromArgb(100, 150, 220), 2);
        g.DrawLine(linePen, cardX + 50, cardY + 90, cardX + cardWidth - 50, cardY + 90);

        // 绘制考生信息
        var infoItems = new[]
        {
            ("姓名", name),
            ("准考证号", ticketId),
            ("考场", examRoom),
            ("座位号", seatNo)
        };

        using var labelFont = new Font("Microsoft YaHei UI", 18, FontStyle.Regular);
        using var valueFont = new Font("Microsoft YaHei UI", 24, FontStyle.Bold);
        using var labelBrush = new SolidBrush(Color.FromArgb(180, 200, 230));
        using var valueBrush = new SolidBrush(Color.White);

        var startY = cardY + 120;
        var lineHeight = 65;

        foreach (var (label, value) in infoItems)
        {
            g.DrawString(label, labelFont, labelBrush, cardX + 60, startY);
            g.DrawString(value, valueFont, valueBrush, cardX + 200, startY);
            startY += lineHeight;
        }

        // 底部提示
        using var hintFont = new Font("Microsoft YaHei UI", 14, FontStyle.Italic);
        using var hintBrush = new SolidBrush(Color.FromArgb(150, 180, 220));
        var hint = "请在考试期间保持此界面";
        var hintSize = g.MeasureString(hint, hintFont);
        g.DrawString(hint, hintFont, hintBrush,
            (screenWidth - hintSize.Width) / 2, cardY + cardHeight - 50);

        // 添加装饰性图标
        DrawDecorativeElements(g, screenWidth, screenHeight);

        return bitmap;
    }

    /// <summary>
    /// 绘制装饰性元素
    /// </summary>
    private static void DrawDecorativeElements(Graphics g, int width, int height)
    {
        // 左上角圆形装饰
        using var circlePen = new Pen(Color.FromArgb(50, 100, 180), 2);
        g.DrawEllipse(circlePen, 50, 50, 150, 150);
        g.DrawEllipse(circlePen, 80, 80, 90, 90);

        // 右下角圆形装饰
        g.DrawEllipse(circlePen, width - 200, height - 200, 150, 150);
        g.DrawEllipse(circlePen, width - 170, height - 170, 90, 90);

        // 顶部横线装饰
        using var topLinePen = new Pen(Color.FromArgb(80, 120, 200), 3);
        g.DrawLine(topLinePen, 300, 30, width / 2 - 100, 30);
        g.DrawLine(topLinePen, width / 2 + 100, 30, width - 300, 30);

        // 底部横线装饰
        g.DrawLine(topLinePen, 300, height - 30, width / 2 - 100, height - 30);
        g.DrawLine(topLinePen, width / 2 + 100, height - 30, width - 300, height - 30);
    }
}
