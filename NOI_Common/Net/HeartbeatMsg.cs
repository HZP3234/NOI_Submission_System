// 心跳消息（轻量 JSON，不使用 proto）
using System.Text;
using System.Text.Json;

namespace NOI_Common.Net;

public class HeartbeatMsg
{
    public string Ip        { get; set; } = "";
    public string Mac       { get; set; } = "";  // MAC 地址
    public string Hostname  { get; set; } = "";
    public string TicketId  { get; set; } = "";  // 登录后有值
    public string Name      { get; set; } = "";
    public string SeatNo    { get; set; } = "";
    public string ExamRoom  { get; set; } = "";
    public string Phase     { get; set; } = "未连接";
    public string ClientVer { get; set; } = "1.0";
}

public class HeartbeatAckMsg
{
    public string Phase      { get; set; } = "";
    public string NoticeText { get; set; } = "";  // 广播通知（为空则不显示）
    public string ServerTime { get; set; } = "";
    /// <summary>考试剩余秒数（-1 表示计时未启动）</summary>
    public int ExamRemainingSeconds { get; set; } = -1;
}

public static class HeartbeatSerializer
{
    public static byte[] Serialize(HeartbeatMsg msg)
        => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(msg));

    public static HeartbeatMsg? DeserializeMsg(byte[] data)
        => JsonSerializer.Deserialize<HeartbeatMsg>(Encoding.UTF8.GetString(data));

    public static byte[] SerializeAck(HeartbeatAckMsg ack)
        => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ack));

    public static HeartbeatAckMsg? DeserializeAck(byte[] data)
        => JsonSerializer.Deserialize<HeartbeatAckMsg>(Encoding.UTF8.GetString(data));
}
