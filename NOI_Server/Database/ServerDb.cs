// 服务端 SQLite 数据库操作层
using System.Data.SQLite;
using System.Security.Cryptography;
using System.Text;
using Google.Protobuf;
using NOI_Common.Proto;

namespace NOI_Server;

public class ServerDb : IDisposable
{
    private readonly SQLiteConnection _conn;

    public ServerDb(string dbPath)
    {
        _conn = new SQLiteConnection($"Data Source={dbPath};Version=3;");
        _conn.Open();
        InitSchema();
    }

    private void InitSchema()
    {
        Exec(@"
            PRAGMA journal_mode=WAL;
            CREATE TABLE IF NOT EXISTS students (
                ticket_id     TEXT PRIMARY KEY,
                name          TEXT,
                id_card_last4 TEXT,
                gender        TEXT,
                school        TEXT,
                exam_room_id  TEXT,
                seat_no       TEXT
            );
            CREATE TABLE IF NOT EXISTS logins (
                ticket_id  TEXT,
                ip         TEXT,
                login_time TEXT
            );
            CREATE TABLE IF NOT EXISTS uploads (
                upload_id       INTEGER PRIMARY KEY AUTOINCREMENT,
                ticket_id      TEXT,
                name           TEXT,
                exam_room_id   TEXT,
                seat_no        TEXT,
                ip             TEXT,
                upload_time    TEXT,
                save_path      TEXT,
                file_count     INTEGER,
                teacher_sign   TEXT,
                is_auto_submit INTEGER DEFAULT 0,
                signature_path TEXT,
                completed_problems INTEGER DEFAULT 0
            );
        ");
        // 兼容旧数据库：添加缺失的列（如果已存在会静默失败）
        AddColumnIfNotExists("uploads", "is_auto_submit", "INTEGER DEFAULT 0");
        AddColumnIfNotExists("uploads", "signature_path", "TEXT");
        AddColumnIfNotExists("uploads", "completed_problems", "INTEGER DEFAULT 0");
    }

    /// <summary>安全地添加列（如果不存在）</summary>
    private void AddColumnIfNotExists(string table, string column, string definition)
    {
        try
        {
            Exec($"ALTER TABLE {table} ADD COLUMN {column} {definition}");
            Console.WriteLine($"[DB] 已添加列 {table}.{column}");
        }
        catch (SQLiteException ex) when (ex.Message.Contains("duplicate column"))
        {
            // 列已存在，忽略
        }
    }

    // ── 批量写入考场安排
    public void SaveStudents(IEnumerable<Student> students)
    {
        using var tx = _conn.BeginTransaction();
        Exec("DELETE FROM students");
        using var cmd = new SQLiteCommand(
            "INSERT INTO students VALUES (@tid,@name,@id4,@gender,@school,@room,@seat)", _conn, tx);

        foreach (var s in students)
        {
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("@tid",    Encrypt(s.TicketId));
            cmd.Parameters.AddWithValue("@name",   Encrypt(s.Name));
            cmd.Parameters.AddWithValue("@id4",    Encrypt(s.IdCardLast4));
            cmd.Parameters.AddWithValue("@gender", s.Gender);
            cmd.Parameters.AddWithValue("@school", s.School);
            cmd.Parameters.AddWithValue("@room",   s.ExamRoomId);
            cmd.Parameters.AddWithValue("@seat",   s.SeatNo);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    // ── 查询考生（用于登录验证）
    public Student? FindStudent(string ticketId, string idLast4)
    {
        using var cmd = new SQLiteCommand(
            "SELECT * FROM students WHERE ticket_id=@tid AND id_card_last4=@id4", _conn);
        cmd.Parameters.AddWithValue("@tid", Encrypt(ticketId));
        cmd.Parameters.AddWithValue("@id4", Encrypt(idLast4));
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Student
        {
            TicketId     = ticketId,
            Name         = Decrypt(r.GetString(1)),
            IdCardLast4  = idLast4,
            Gender       = r.GetString(3),
            School       = r.GetString(4),
            ExamRoomId   = r.GetString(5),
            SeatNo       = r.GetString(6)
        };
    }

    // ── 加载全部考生（用于内存查询）
    public List<Student> LoadAllStudents()
    {
        var list = new List<Student>();
        using var cmd = new SQLiteCommand("SELECT * FROM students", _conn);
        using var r   = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Student
            {
                TicketId    = Decrypt(r.GetString(0)),
                Name        = Decrypt(r.GetString(1)),
                IdCardLast4 = Decrypt(r.GetString(2)),
                Gender      = r.GetString(3),
                School      = r.GetString(4),
                ExamRoomId  = r.GetString(5),
                SeatNo      = r.GetString(6)
            });
        }
        return list;
    }

    public int StudentCount()
    {
        using var cmd = new SQLiteCommand("SELECT COUNT(*) FROM students", _conn);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>检查指定考号是否已上传过答题文件（防重复考号）</summary>
    public bool HasUploaded(string ticketId)
    {
        using var cmd = new SQLiteCommand("SELECT COUNT(*) FROM uploads WHERE ticket_id=@tid", _conn);
        cmd.Parameters.AddWithValue("@tid", ticketId);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    /// <summary>删除指定考号的上传记录（用于重新上传测试）</summary>
    public bool DeleteUpload(string ticketId)
    {
        try
        {
            // 先获取保存路径，删除文件
            var path = GetUploadSavePath(ticketId);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                File.Delete(path);
                Console.WriteLine($"[DB] 已删除上传文件: {path}");
            }
            // 删除签名文件
            var sigPath = GetSignaturePath(ticketId);
            if (!string.IsNullOrEmpty(sigPath) && File.Exists(sigPath))
            {
                File.Delete(sigPath);
                Console.WriteLine($"[DB] 已删除签名文件: {sigPath}");
            }
            // 删除数据库记录
            using var cmd = new SQLiteCommand("DELETE FROM uploads WHERE ticket_id=@tid", _conn);
            cmd.Parameters.AddWithValue("@tid", ticketId);
            int rows = cmd.ExecuteNonQuery();
            Console.WriteLine($"[DB] 已删除上传记录: {ticketId}, 影响行数: {rows}");
            return rows > 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DB] 删除上传记录失败: {ex.Message}");
            return false;
        }
    }

    /// <summary>获取指定考号的上传文件路径</summary>
    public string GetUploadSavePath(string ticketId)
    {
        using var cmd = new SQLiteCommand("SELECT save_path FROM uploads WHERE ticket_id=@tid", _conn);
        cmd.Parameters.AddWithValue("@tid", ticketId);
        return cmd.ExecuteScalar()?.ToString() ?? "";
    }

    /// <summary>获取指定考号的签名文件路径</summary>
    public string GetSignaturePath(string ticketId)
    {
        using var cmd = new SQLiteCommand("SELECT signature_path FROM uploads WHERE ticket_id=@tid", _conn);
        cmd.Parameters.AddWithValue("@tid", ticketId);
        return cmd.ExecuteScalar()?.ToString() ?? "";
    }

    public void RecordLogin(string ticketId, string ip)
    {
        Exec($"INSERT INTO logins VALUES ('{ticketId}','{ip}','{DateTime.Now:yyyy-MM-dd HH:mm:ss}')");
    }

    public void RecordUpload(Student s, string savePath, AnswerInfoTable table, bool isAutoSubmit = false)
    {
        using var cmd = new SQLiteCommand(@"
            INSERT INTO uploads
            (ticket_id, name, exam_room_id, seat_no, ip, upload_time, save_path, file_count, teacher_sign, is_auto_submit, completed_problems)
            VALUES (@tid,@name,@room,@seat,@ip,@time,@path,@cnt,@sign,@auto,@completed)", _conn);
        cmd.Parameters.AddWithValue("@tid",  s.TicketId);
        cmd.Parameters.AddWithValue("@name", s.Name);
        cmd.Parameters.AddWithValue("@room", s.ExamRoomId);
        cmd.Parameters.AddWithValue("@seat", s.SeatNo);
        cmd.Parameters.AddWithValue("@ip",   s.BindDevice?.Ip ?? "");
        cmd.Parameters.AddWithValue("@time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.Parameters.AddWithValue("@path", savePath);
        cmd.Parameters.AddWithValue("@cnt",  table.Answers.Count);
        cmd.Parameters.AddWithValue("@sign", table.TeacherSign);
        cmd.Parameters.AddWithValue("@auto", isAutoSubmit ? 1 : 0);
        cmd.Parameters.AddWithValue("@completed", table.Answers.Count(a => !string.IsNullOrEmpty(a.FilePath)));
        cmd.ExecuteNonQuery();
    }

    /// <summary>记录电子签名上传路径</summary>
    public void RecordSignature(string ticketId, string signaturePath)
    {
        using var cmd = new SQLiteCommand(
            "UPDATE uploads SET signature_path=@sigPath WHERE ticket_id=@tid AND signature_path IS NULL",
            _conn);
        cmd.Parameters.AddWithValue("@sigPath", signaturePath);
        cmd.Parameters.AddWithValue("@tid", ticketId);
        var rows = cmd.ExecuteNonQuery();

        // 如果没有找到对应记录，说明签名先于答题包上传，需要单独插入一条记录
        if (rows == 0)
        {
            using var insertCmd = new SQLiteCommand(@"
                INSERT INTO uploads (ticket_id, name, exam_room_id, seat_no, upload_time, signature_path)
                VALUES (@tid,'','','',@time,@sigPath)", _conn);
            insertCmd.Parameters.AddWithValue("@tid", ticketId);
            insertCmd.Parameters.AddWithValue("@time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            insertCmd.Parameters.AddWithValue("@sigPath", signaturePath);
            insertCmd.ExecuteNonQuery();
        }
    }

    public List<UploadRecord> LoadUploads()
    {
        var list = new List<UploadRecord>();
        using var cmd = new SQLiteCommand(
            "SELECT ticket_id, name, exam_room_id, seat_no, ip, upload_time, save_path, " +
            "file_count, teacher_sign, is_auto_submit, signature_path, completed_problems " +
            "FROM uploads ORDER BY upload_time DESC", _conn);
        using var r   = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new UploadRecord
            {
                TicketId          = r.IsDBNull(0) ? "" : r.GetString(0),
                Name              = r.IsDBNull(1) ? "" : r.GetString(1),
                ExamRoom          = r.IsDBNull(2) ? "" : r.GetString(2),
                Seat              = r.IsDBNull(3) ? "" : r.GetString(3),
                Ip                = r.IsDBNull(4) ? "" : r.GetString(4),
                UploadTime        = r.IsDBNull(5) ? "" : r.GetString(5),
                SavePath          = r.IsDBNull(6) ? "" : r.GetString(6),
                FileCount         = r.IsDBNull(7) ? 0 : r.GetInt32(7),
                TeacherSign       = r.IsDBNull(8) ? "" : r.GetString(8),
                IsAutoSubmit      = r.IsDBNull(9) ? false : r.GetInt32(9) == 1,
                SignaturePath     = r.IsDBNull(10) ? "" : r.GetString(10),
                CompletedProblems = r.IsDBNull(11) ? 0 : r.GetInt32(11)
            });
        }
        return list;
    }

    // ────── 简单 AES-128 ECB 加密（绿色版本地数据库保护）──────
    private static readonly byte[] _key = Encoding.UTF8.GetBytes("NOI@2025-ExamKey");
    private static string Encrypt(string plain)
    {
        using var aes = Aes.Create();
        aes.Key     = _key;
        aes.Mode    = CipherMode.ECB;
        aes.Padding = PaddingMode.PKCS7;
        var enc = aes.CreateEncryptor();
        var buf = Encoding.UTF8.GetBytes(plain);
        return Convert.ToBase64String(enc.TransformFinalBlock(buf, 0, buf.Length));
    }

    private static string Decrypt(string cipher)
    {
        try
        {
            using var aes = Aes.Create();
            aes.Key     = _key;
            aes.Mode    = CipherMode.ECB;
            aes.Padding = PaddingMode.PKCS7;
            var dec = aes.CreateDecryptor();
            var buf = Convert.FromBase64String(cipher);
            return Encoding.UTF8.GetString(dec.TransformFinalBlock(buf, 0, buf.Length));
        }
        catch { return cipher; } // 兼容旧明文数据
    }

    private void Exec(string sql)
    {
        using var cmd = new SQLiteCommand(sql, _conn);
        cmd.ExecuteNonQuery();
    }

    public void Dispose() => _conn.Dispose();
}

public record UploadRecord
{
    public string TicketId    { get; init; } = "";
    public string Name        { get; init; } = "";
    public string ExamRoom    { get; init; } = "";
    public string Seat        { get; init; } = "";
    public string Ip          { get; init; } = "";
    public string UploadTime  { get; init; } = "";
    public string SavePath    { get; init; } = "";
    public int    FileCount   { get; init; }
    public string TeacherSign { get; init; } = "";
    /// <summary>是否为时间到自动提交</summary>
    public bool IsAutoSubmit { get; init; } = false;
    /// <summary>电子签名文件路径</summary>
    public string SignaturePath { get; init; } = "";
    /// <summary>完成题目数</summary>
    public int CompletedProblems { get; init; } = 0;
}
