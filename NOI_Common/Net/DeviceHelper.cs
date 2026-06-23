// 设备信息工具 — 获取本机 IP / MAC / 主机名
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using NOI_Common.Proto;

namespace NOI_Common.Net;

public static class DeviceHelper
{
    public static DeviceBind GetLocalDevice()
    {
        var bind = new DeviceBind
        {
            HostName = Dns.GetHostName()
        };

        // 取第一块物理网卡
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            if (nic.OperationalStatus != OperationalStatus.Up) continue;

            bind.Mac = string.Join(":", nic.GetPhysicalAddress().GetAddressBytes()
                                           .Select(b => b.ToString("X2")));

            foreach (var uni in nic.GetIPProperties().UnicastAddresses)
            {
                if (uni.Address.AddressFamily == AddressFamily.InterNetwork)
                {
                    bind.Ip = uni.Address.ToString();
                    break;
                }
            }
            if (!string.IsNullOrEmpty(bind.Ip)) break;
        }

        if (string.IsNullOrEmpty(bind.Ip)) bind.Ip = "127.0.0.1";
        return bind;
    }

    public static Header MakeHeader(string? seqId = null)
        => new Header
        {
            SeqId  = seqId ?? Guid.NewGuid().ToString("N")[..8],
            Device = GetLocalDevice()
        };
}
