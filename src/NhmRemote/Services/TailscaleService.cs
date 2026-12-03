using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace NhmRemote.Services;

public static class TailscaleService
{
    /// <summary>
    /// Tim dia chi IPv4 Tailscale (dai 100.64.0.0/10, theo chuan CGNAT ma Tailscale dung).
    /// </summary>
    public static IPAddress? FindTailscaleIPv4()
    {
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up) continue;

            foreach (var addrInfo in nic.GetIPProperties().UnicastAddresses)
            {
                if (addrInfo.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                if (IsTailscaleRange(addrInfo.Address)) return addrInfo.Address;
            }
        }
        return null;
    }

    private static bool IsTailscaleRange(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        // 100.64.0.0/10 => 100.64.0.0 - 100.127.255.255
        return bytes[0] == 100 && bytes[1] >= 64 && bytes[1] <= 127;
    }

    /// <summary>
    /// Dia chi tot nhat de hien thi/quet QR, tinh lai tai thoi diem goi (khong dung gia tri
    /// cu luc khoi dong) vi Tailscale co the cap IP tre hon luc app vua mo.
    /// </summary>
    public static string GetBestAccessUrl(int port)
    {
        var ip = FindTailscaleIPv4();
        return ip != null ? $"http://{ip}:{port}" : $"http://127.0.0.1:{port}";
    }
}
