// NOI 试题收发系统 — 自定义 TCP 帧协议
// 帧格式: [4字节 MsgType][4字节 PayloadLen][PayloadLen字节 Payload]
// 所有多字节整数使用大端字节序

using System.Net.Sockets;

namespace NOI_Common.Net;

/// <summary>消息类型枚举（与 proto 消息一一对应）</summary>
public enum MsgType : int
{
    // ── 心跳 ──
    Heartbeat         = 1,
    HeartbeatAck      = 2,

    // ── 考场安排 ──
    ExamArrangeSync   = 10,

    // ── 考生登录 ──
    StudentLogin      = 20,
    StudentLoginAck   = 21,

    // ── 试题包下发 ──
    PushPackage       = 30,
    PushPackageAck    = 31,
    PushProblemInfo   = 32,
    PushProblemInfoAck= 33,
    PushUnpackPwd     = 34,
    PushUnpackPwdAck  = 35,

    // ── 答题检查 ──
    CheckAnswer       = 40,
    CheckAnswerAck    = 41,

    // ── 文件上传 ──
    UploadAnswer      = 50,
    UploadAnswerAck   = 51,
    UploadSignature   = 52,   // 电子签名单独上传
    UploadSignatureAck = 53, // 电子签名上传确认

    // ── 服务端指令 ──
    ServerCommand     = 60,
    CommandAck        = 61,

    // ── 收卷统计 ──
    QueryStat         = 70,
    QueryStatAck      = 71,
}

/// <summary>TCP 帧收发工具（同步阻塞，适合 WinForms 后台线程）</summary>
public static class TcpFrame
{
    private const int HeaderSize = 8; // 4(type) + 4(len)

    /// <summary>发送一帧</summary>
    public static void Send(NetworkStream stream, MsgType type, byte[] payload)
    {
        var buf = new byte[HeaderSize + payload.Length];
        WriteInt32BE(buf, 0, (int)type);
        WriteInt32BE(buf, 4, payload.Length);
        Buffer.BlockCopy(payload, 0, buf, HeaderSize, payload.Length);
        stream.Write(buf, 0, buf.Length);
    }

    /// <summary>阻塞接收一帧（返回消息类型和负载），读失败抛异常</summary>
    public static (MsgType type, byte[] payload) Receive(NetworkStream stream)
    {
        var header = ReadExact(stream, HeaderSize);
        var type   = (MsgType)ReadInt32BE(header, 0);
        var len    = ReadInt32BE(header, 4);
        var body   = len > 0 ? ReadExact(stream, len) : Array.Empty<byte>();
        return (type, body);
    }

    private static byte[] ReadExact(NetworkStream s, int n)
    {
        var buf = new byte[n];
        int read = 0;
        while (read < n)
        {
            int got = s.Read(buf, read, n - read);
            if (got == 0) throw new IOException("连接已断开");
            read += got;
        }
        return buf;
    }

    private static void WriteInt32BE(byte[] buf, int offset, int value)
    {
        buf[offset]     = (byte)(value >> 24);
        buf[offset + 1] = (byte)(value >> 16);
        buf[offset + 2] = (byte)(value >> 8);
        buf[offset + 3] = (byte)value;
    }

    private static int ReadInt32BE(byte[] buf, int offset)
        => (buf[offset] << 24) | (buf[offset + 1] << 16) | (buf[offset + 2] << 8) | buf[offset + 3];
}
