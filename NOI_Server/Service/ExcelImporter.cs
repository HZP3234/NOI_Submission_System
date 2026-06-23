// Excel 考场安排导入工具（基于 NPOI）
using NPOI.SS.UserModel;
using NPOI.HSSF.UserModel;
using NPOI.XSSF.UserModel;
using NOI_Common.Proto;

namespace NOI_Server;

public static class ExcelImporter
{
    /// <summary>
    /// 读取考场安排 Excel，返回考生列表。
    /// 表头列：序号 | 组别 | 准考证 | 姓名 | 性别 | 身份证后四位 | 学籍学校 | 座号1 | 座号2 | 考场 | 座号
    /// 索引：   0     1      2      3     4        5            6        7       8      9     10
    /// </summary>
    public static (List<Student> students, string message) Import(string filePath)
    {
        var students = new List<Student>();
        IWorkbook workbook;

        try
        {
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            workbook = filePath.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
                ? (IWorkbook)new XSSFWorkbook(fs)
                : new HSSFWorkbook(fs);
        }
        catch (Exception ex)
        {
            return (students, $"打开文件失败：{ex.Message}");
        }

        var sheet = workbook.GetSheetAt(0);
        int skipped = 0, loaded = 0;

        for (int i = 1; i <= sheet.LastRowNum; i++)
        {
            var row = sheet.GetRow(i);
            if (row == null) continue;

            try
            {
                var ticketId  = GetString(row, 2);
                var name      = GetString(row, 3);
                var gender    = GetString(row, 4);
                var idLast4   = GetString(row, 5);
                var school    = GetString(row, 6);
                var roomNo    = GetString(row, 9);   // 考场编号（数字）
                var seatNo    = GetString(row, 10);  // 座号

                if (string.IsNullOrWhiteSpace(ticketId)) { skipped++; continue; }

                students.Add(new Student
                {
                    TicketId    = ticketId.Trim(),
                    Name        = name.Trim(),
                    Gender      = gender.Trim(),
                    IdCardLast4 = idLast4.Trim(),
                    School      = school.Trim(),
                    ExamRoomId  = roomNo.Trim(),
                    SeatNo      = seatNo.Trim()
                });
                loaded++;
            }
            catch { skipped++; }
        }

        return (students, $"成功导入 {loaded} 名考生，跳过 {skipped} 行");
    }

    private static string GetString(IRow row, int col)
    {
        var cell = row.GetCell(col);
        if (cell == null) return "";
        return cell.CellType switch
        {
            CellType.Numeric => cell.NumericCellValue.ToString("0"),
            CellType.String  => cell.StringCellValue,
            _                => cell.ToString() ?? ""
        };
    }
}
