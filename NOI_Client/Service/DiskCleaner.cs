// 磁盘清理工具 - 只删除考试产生的临时/垃圾文件，保留考生答案
namespace NOI_Client;

/// <summary>
/// 磁盘清理结果
/// </summary>
public class DiskCleanResult
{
    /// <summary>是否成功</summary>
    public bool Success { get; set; }
    /// <summary>清理的文件数</summary>
    public int FilesDeleted { get; set; }
    /// <summary>删除的目录数</summary>
    public int DirsDeleted { get; set; }
    /// <summary>释放的空间（字节）</summary>
    public long BytesFreed { get; set; }
    /// <summary>错误信息</summary>
    public string? ErrorMessage { get; set; }
    /// <summary>删除的文件列表（用于日志）</summary>
    public List<string> DeletedFiles { get; set; } = new();
    /// <summary>跳过的文件/目录列表（用于日志）</summary>
    public List<string> SkippedItems { get; set; } = new();
}

/// <summary>
/// 磁盘清理服务 - 智能清理考试临时文件
///
/// D:\NOIP 目录典型结构：
///   D:\NOIP\
///   ├── password.txt          ← 考试密码（临时文件，删除）
///   ├── 试题包.zip             ← 加密试题包（临时文件，删除）
///   ├── HE-0030\              ← 考生答案目录（保留）
///   │   ├── problem1\
///   │   │   └── code.cpp      ← 考生代码（保留）
///   │   ├── problem2\
///   │   └── ...
///   ├── HE-0031\              ← 另一个考生（保留）
///   └── ...
///
/// 清理策略：
///   - 直接文件：.zip、password.txt 等考试临时文件 → 删除
///   - 根目录下非考生目录（非 HE-xxx/河北-xxx 格式）→ 删除
///   - 考生答案目录（准考证号命名）→ 保留不动
///   - 系统目录（System Volume Information 等）→ 跳过
/// </summary>
public static class DiskCleaner
{
    /// <summary>
    /// 清理指定工作盘中的考试临时文件
    /// </summary>
    /// <param name="workDisk">工作盘根目录（如 D:\NOIP）</param>
    /// <returns>清理结果</returns>
    public static DiskCleanResult Clean(string workDisk)
    {
        var result = new DiskCleanResult { Success = true };
        workDisk = workDisk.TrimEnd('\\', '/');

        Console.WriteLine($"[DiskCleaner] 开始清理工作盘: {workDisk}");

        if (!Directory.Exists(workDisk))
        {
            result.Success = false;
            result.ErrorMessage = $"目录不存在: {workDisk}";
            Console.WriteLine($"[DiskCleaner] {result.ErrorMessage}，无需清理");
            return result;
        }

        try
        {
            // ── 第一阶段：删除根目录下的临时文件 ──
            var rootFiles = Directory.GetFiles(workDisk);
            foreach (var file in rootFiles)
            {
                var fileName = Path.GetFileName(file);
                if (IsExamTempFile(fileName))
                {
                    try
                    {
                        var size = new FileInfo(file).Length;
                        File.Delete(file);
                        result.FilesDeleted++;
                        result.BytesFreed += size;
                        result.DeletedFiles.Add(file);
                        Console.WriteLine($"[DiskCleaner] 已删除文件: {file} ({FormatSize(size)})");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[DiskCleaner] 删除文件失败: {file} - {ex.Message}");
                    }
                }
                else
                {
                    result.SkippedItems.Add($"[文件] {fileName}");
                }
            }

            // ── 第二阶段：遍历根目录下的子目录 ──
            var rootDirs = Directory.GetDirectories(workDisk);
            foreach (var dir in rootDirs)
            {
                var dirName = Path.GetFileName(dir);

                // 跳过系统目录
                if (IsSystemDirectory(dirName))
                {
                    result.SkippedItems.Add($"[系统目录] {dirName}");
                    continue;
                }

                // 考生答案目录（准考证号格式）→ 保留
                if (IsStudentDirectory(dirName))
                {
                    result.SkippedItems.Add($"[考生答案] {dirName}");
                    Console.WriteLine($"[DiskCleaner] 保留考生目录: {dir}");
                    continue;
                }

                // 其他目录 → 删除（可能是解压产生的临时目录等）
                try
                {
                    var dirSize = GetDirectorySize(dir);
                    DeleteDirectory(dir);
                    result.DirsDeleted++;
                    result.BytesFreed += dirSize;
                    result.DeletedFiles.Add(dir);
                    Console.WriteLine($"[DiskCleaner] 已删除目录: {dir} ({FormatSize(dirSize)})");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[DiskCleaner] 删除目录失败: {dir} - {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = $"清理异常: {ex.Message}";
            Console.WriteLine($"[DiskCleaner] 错误: {result.ErrorMessage}");
        }

        Console.WriteLine($"[DiskCleaner] 清理完成: 删除 {result.FilesDeleted} 文件, {result.DirsDeleted} 目录, 释放 {FormatSize(result.BytesFreed)}");
        return result;
    }

    /// <summary>
    /// 判断文件是否为考试临时文件
    /// </summary>
    private static bool IsExamTempFile(string fileName)
    {
        // 密码文件
        if (string.Equals(fileName, "password.txt", StringComparison.OrdinalIgnoreCase))
            return true;

        // 试题包（常见扩展名）
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext is ".zip" or ".rar" or ".7z" or ".tar" or ".gz")
            return true;

        return false;
    }

    /// <summary>
    /// 判断是否为系统目录（不应删除）
    /// </summary>
    private static bool IsSystemDirectory(string dirName)
    {
        var lower = dirName.ToLowerInvariant();
        return lower is "system volume information"
            or "$recycle.bin"
            or "recovery"
            or "program files"
            or "program files (x86)"
            or "programdata"
            or "windows"
            or "users"
            or "program files (arm64)";
    }

    /// <summary>
    /// 判断是否为考生答案目录（准考证号格式）
    /// NOIP 考号格式：省份代码-序号，如 HE-0030、河北-0030 等
    /// 也兼容纯数字准考证号
    /// </summary>
    private static bool IsStudentDirectory(string dirName)
    {
        // 格式：XX-XXXX 或 XXX-XXXX（省份代码-序号）
        if (System.Text.RegularExpressions.Regex.IsMatch(dirName, @"^[A-Za-z\u4e00-\u9fa5]+-\d+$"))
            return true;

        // 纯数字考号（兼容其他格式）
        if (System.Text.RegularExpressions.Regex.IsMatch(dirName, @"^\d+$"))
            return true;

        return false;
    }

    /// <summary>
    /// 递归删除目录及其所有内容
    /// </summary>
    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            foreach (var dir in Directory.GetDirectories(path))
            {
                DeleteDirectory(dir);
            }

            foreach (var file in Directory.GetFiles(path))
            {
                try { File.Delete(file); }
                catch (Exception ex)
                {
                    Console.WriteLine($"[DiskCleaner] 删除文件失败: {file} - {ex.Message}");
                }
            }

            Directory.Delete(path, false);
        }
    }

    /// <summary>
    /// 计算目录大小
    /// </summary>
    private static long GetDirectorySize(string path)
    {
        long size = 0;
        try
        {
            foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
            {
                try { size += new FileInfo(file).Length; }
                catch { }
            }
        }
        catch { }
        return size;
    }

    /// <summary>
    /// 格式化字节大小
    /// </summary>
    public static string FormatSize(long bytes)
    {
        string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
        int suffixIndex = 0;
        double size = bytes;
        while (size >= 1024 && suffixIndex < suffixes.Length - 1)
        {
            size /= 1024;
            suffixIndex++;
        }
        return $"{size:F2} {suffixes[suffixIndex]}";
    }
}
