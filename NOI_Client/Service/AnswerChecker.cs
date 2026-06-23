// 答题文件检查工具（本地目录结构检测、文件大小、MD5）
// 规则：文件存放位置不正确、文件夹/文件命名错误（大小写、拼写、多余空格）均导致该题成绩记0分
// 目录结构：D:\noip\{准考证号}\{题目名}\{题目名}.cpp
using System.IO.Compression;
using System.Security.Cryptography;
using NOI_Common.Proto;

namespace NOI_Client;

/// <summary>单题目录结构检测结果</summary>
public class DirectoryCheckResult
{
    public string ProblemName  { get; init; } = "";
    /// <summary>是否通过（目录和文件命名均正确，且文件非空）</summary>
    public bool   Passed       { get; set; }
    /// <summary>检测失败的原因说明（通过时为空）</summary>
    public string FailReason   { get; set; } = "";
    /// <summary>找到的答题文件路径（通过时有值）</summary>
    public string? FilePath    { get; set; }
    public long    FileSize    { get; set; }
    public string  FileMd5     { get; set; } = "";
}

public static class AnswerChecker
{
    private const string WorkRoot = @"D:\noip";

    // 支持的竞赛语言扩展名（按优先级）
    private static readonly string[] _extensions = { ".cpp", ".c", ".java", ".py" };

    /// <summary>
    /// 对所有题目执行目录结构检测。
    /// 目录结构：D:\noip\{ticketId}\{problemName}\{problemName}.cpp
    /// </summary>
    /// <param name="ticketId">考生准考证号（如 HE-0030）</param>
    /// <param name="problemNames">题目名称列表（如 matrix, phi, sssp）</param>
    /// <param name="workRoot">工作根目录，默认为 D:\noip</param>
    public static List<DirectoryCheckResult> CheckDirectoryStructure(
        string ticketId, IEnumerable<string> problemNames, string workRoot = WorkRoot)
    {
        var results = new List<DirectoryCheckResult>();

        // 构建准考证号目录路径：D:\noip\HE-0030
        var ticketDir = Path.Combine(workRoot, ticketId);

        foreach (var name in problemNames)
        {
            var result = new DirectoryCheckResult { ProblemName = name };
            var expectedProblemDir = Path.Combine(ticketDir, name);
            string? actualProblemDir = FindExactDirectory(ticketDir, name);

            // 兼容旧放置习惯：允许直接放在准考证号目录下（如 D:\noip\HE-0030\matrix.cpp）
            var rootLevelFile = TryFindNamedSourceFile(ticketDir, name);
            if (rootLevelFile != null)
            {
                var fiRoot = new FileInfo(rootLevelFile);
                if (fiRoot.Length == 0)
                {
                    result.Passed = false;
                    result.FailReason = $"答题文件 \"{Path.GetFileName(rootLevelFile)}\" 内容为空（大小为0）";
                    results.Add(result);
                    continue;
                }

                result.Passed = true;
                result.FilePath = rootLevelFile;
                result.FileSize = fiRoot.Length;
                result.FileMd5 = CalcMd5(rootLevelFile);
                results.Add(result);
                continue;
            }

            if (actualProblemDir == null)
            {
                if (!Directory.Exists(expectedProblemDir))
                {
                    result.Passed    = false;
                    result.FailReason = $"题目目录 \"{name}\" 不存在（路径：{expectedProblemDir}）";
                    results.Add(result);
                    continue;
                }
                // 目录存在但名称不匹配
                actualProblemDir = expectedProblemDir;
            }

            // 检查题目目录名拼写（区分大小写、空格）
            var actualDirName = Path.GetFileName(actualProblemDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (!string.Equals(actualDirName, name, StringComparison.Ordinal))
            {
                result.Passed     = false;
                result.FailReason = $"题目目录名称错误：找到 \"{actualDirName}\"，期望 \"{name}\"（请检查大小写和空格）";
                results.Add(result);
                continue;
            }

            // 在题目目录中查找正确命名的答题文件
            var foundFile = TryFindNamedSourceFile(actualProblemDir, name);

            if (foundFile == null)
            {
                // 目录下有其他文件但命名不符合规范
                var anyFiles = Directory.GetFiles(actualProblemDir, "*.*", SearchOption.TopDirectoryOnly);
                if (anyFiles.Length == 0)
                {
                    result.Passed     = false;
                    result.FailReason = $"题目目录 \"{name}\" 下没有任何文件";
                }
                else
                {
                    var fileList = string.Join("、", anyFiles.Select(Path.GetFileName));
                    result.Passed     = false;
                    result.FailReason = $"目录下找不到正确命名的答题文件（期望 \"{name}.cpp\" 等）\n"
                                      + $"实际存在文件：{fileList}\n"
                                      + "请检查文件命名拼写、大小写是否正确，是否有多余空格";
                }
                results.Add(result);
                continue;
            }

            // 查文件大小
            var fi = new FileInfo(foundFile);
            if (fi.Length == 0)
            {
                result.Passed     = false;
                result.FailReason = $"答题文件 \"{Path.GetFileName(foundFile)}\" 内容为空（大小为0）";
                results.Add(result);
                continue;
            }

            // 全部检查通过
            result.Passed   = true;
            result.FilePath = foundFile;
            result.FileSize = fi.Length;
            result.FileMd5  = CalcMd5(foundFile);
            results.Add(result);
        }

        return results;
    }

    /// <summary>
    /// 在指定父目录下精确匹配子目录名（区分大小写、空格）
    /// Windows 文件系统不区分大小写，此方法通过枚举实现严格比较
    /// </summary>
    private static string? FindExactDirectory(string parentDir, string exactName)
    {
        if (!Directory.Exists(parentDir)) return null;
        return Directory.GetDirectories(parentDir)
            .FirstOrDefault(d =>
                string.Equals(Path.GetFileName(d.TrimEnd('\\', '/')), exactName, StringComparison.Ordinal));
    }

    /// <summary>
    /// 在指定目录下精确匹配文件名
    /// </summary>
    private static string? FindExactFile(string dir, string exactFileName)
    {
        if (!Directory.Exists(dir)) return null;
        return Directory.GetFiles(dir)
            .FirstOrDefault(f =>
                string.Equals(Path.GetFileName(f), exactFileName, StringComparison.Ordinal));
    }

    /// <summary>
    /// 在指定目录中按“题目名 + 支持扩展名”精确匹配答题文件。
    /// </summary>
    private static string? TryFindNamedSourceFile(string dir, string problemName)
    {
        if (!Directory.Exists(dir)) return null;

        foreach (var ext in _extensions)
        {
            var exact = FindExactFile(dir, problemName + ext);
            if (exact != null)
            {
                var exactFileName = Path.GetFileName(exact);
                if (!string.Equals(exactFileName, problemName + ext, StringComparison.Ordinal))
                    return null;
                return exact;
            }
        }

        return null;
    }

    /// <summary>将答题目录打包为 ZIP（提交给服务器）</summary>
    /// <param name="ticketId">考生准考证号（如 HE-0030）</param>
    /// <param name="problemNames">题目名称列表</param>
    /// <param name="workRoot">工作根目录，默认为 D:\noip</param>
    /// <param name="signatureImage">考生电子签名（PNG 字节数组），会作为 {ticketId}_signature.png 存入 ZIP</param>
    public static string PackAnswerZip(string ticketId, IEnumerable<string> problemNames,
        string workRoot = WorkRoot, byte[]? signatureImage = null)
    {
        var tmpZip = Path.Combine(Path.GetTempPath(), $"{ticketId}_{DateTime.Now:HHmmss}.zip");

        // 准考证号目录：D:\noip\HE-0030
        var ticketDir = Path.Combine(workRoot, ticketId);

        using var zip = ZipFile.Open(tmpZip, ZipArchiveMode.Create);

        // ① 打包答题文件：ZIP 内结构为 HE-0030/matrix/matrix.cpp
        foreach (var name in problemNames)
        {
            var problemDir = Path.Combine(ticketDir, name);
            if (Directory.Exists(problemDir))
            {
                foreach (var file in Directory.GetFiles(problemDir, "*.*", SearchOption.AllDirectories))
                {
                    var entryName = Path.Combine(ticketId, name, Path.GetFileName(file));
                    zip.CreateEntryFromFile(file, entryName);
                }
                continue;
            }

            // 兼容旧布局：D:\noip\{ticketId}\{problemName}.cpp
            var rootLevelFile = TryFindNamedSourceFile(ticketDir, name);
            if (rootLevelFile != null)
            {
                var entryName = Path.Combine(ticketId, Path.GetFileName(rootLevelFile));
                zip.CreateEntryFromFile(rootLevelFile, entryName);
            }
        }

        // ② 将考生电子签名写入 ZIP（与答题文件同级：HE-0030_signature.png）
        if (signatureImage != null && signatureImage.Length > 0)
        {
            var sigEntry = zip.CreateEntry($"{ticketId}_signature.png");
            using var sigStream = sigEntry.Open();
            sigStream.Write(signatureImage, 0, signatureImage.Length);
        }

        return tmpZip;
    }

    public static string CalcMd5(string filePath)
    {
        using var fs = File.OpenRead(filePath);
        return Convert.ToHexString(MD5.Create().ComputeHash(fs)).ToLower();
    }
}
