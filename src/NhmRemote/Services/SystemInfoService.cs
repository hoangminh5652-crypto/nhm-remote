using System.Net.NetworkInformation;
using System.Runtime.Versioning;
using System.Windows.Forms;
using NhmRemote.Native;

namespace NhmRemote.Services;

[SupportedOSPlatform("windows")]
public class SystemInfoService : IDisposable
{
    private readonly System.Threading.Timer _timer;
    private readonly object _lock = new();

    private ulong _lastIdle, _lastKernel, _lastUser;
    private long _lastNetBytesSent, _lastNetBytesRecv;
    private DateTime _lastSampleTime = DateTime.UtcNow;

    public double CpuPercent { get; private set; }
    public double NetUpBytesPerSec { get; private set; }
    public double NetDownBytesPerSec { get; private set; }

    public SystemInfoService()
    {
        SampleCpuBaseline();
        SampleNetworkBaseline();
        _timer = new System.Threading.Timer(_ => Sample(), null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
    }

    private void SampleCpuBaseline()
    {
        if (Win32.GetSystemTimes(out var idle, out var kernel, out var user))
        {
            _lastIdle = Win32.FileTimeToUInt64(idle);
            _lastKernel = Win32.FileTimeToUInt64(kernel);
            _lastUser = Win32.FileTimeToUInt64(user);
        }
    }

    private void SampleNetworkBaseline()
    {
        var (sent, recv) = GetTotalNetworkBytes();
        _lastNetBytesSent = sent;
        _lastNetBytesRecv = recv;
        _lastSampleTime = DateTime.UtcNow;
    }

    private void Sample()
    {
        lock (_lock)
        {
            if (Win32.GetSystemTimes(out var idleFt, out var kernelFt, out var userFt))
            {
                ulong idle = Win32.FileTimeToUInt64(idleFt);
                ulong kernel = Win32.FileTimeToUInt64(kernelFt);
                ulong user = Win32.FileTimeToUInt64(userFt);

                ulong idleDiff = idle - _lastIdle;
                ulong kernelDiff = kernel - _lastKernel;
                ulong userDiff = user - _lastUser;
                ulong totalDiff = kernelDiff + userDiff;

                CpuPercent = totalDiff == 0 ? 0 : Math.Clamp(100.0 * (totalDiff - idleDiff) / totalDiff, 0, 100);

                _lastIdle = idle;
                _lastKernel = kernel;
                _lastUser = user;
            }

            var now = DateTime.UtcNow;
            double elapsed = Math.Max((now - _lastSampleTime).TotalSeconds, 0.001);
            var (sent, recv) = GetTotalNetworkBytes();
            NetUpBytesPerSec = Math.Max(0, (sent - _lastNetBytesSent) / elapsed);
            NetDownBytesPerSec = Math.Max(0, (recv - _lastNetBytesRecv) / elapsed);
            _lastNetBytesSent = sent;
            _lastNetBytesRecv = recv;
            _lastSampleTime = now;
        }
    }

    private static (long Sent, long Recv) GetTotalNetworkBytes()
    {
        long sent = 0, recv = 0;
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            if (nic.OperationalStatus != OperationalStatus.Up) continue;
            var stats = nic.GetIPv4Statistics();
            sent += stats.BytesSent;
            recv += stats.BytesReceived;
        }
        return (sent, recv);
    }

    public SystemSnapshot GetSnapshot()
    {
        var mem = Win32.MEMORYSTATUSEX.Create();
        Win32.GlobalMemoryStatusEx(ref mem);

        double totalRamGb = mem.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
        double usedRamGb = (mem.ullTotalPhys - mem.ullAvailPhys) / 1024.0 / 1024.0 / 1024.0;

        int? batteryPercent = null;
        bool? charging = null;
        try
        {
            var ps = SystemInformation.PowerStatus;
            if (ps.BatteryChargeStatus != BatteryChargeStatus.NoSystemBattery &&
                ps.BatteryChargeStatus != BatteryChargeStatus.Unknown)
            {
                batteryPercent = (int)Math.Round(ps.BatteryLifePercent * 100);
                charging = ps.PowerLineStatus == PowerLineStatus.Online;
            }
        }
        catch { /* bo qua */ }

        double? diskFreeGb = null, diskTotalGb = null;
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\");
            diskFreeGb = drive.AvailableFreeSpace / 1024.0 / 1024.0 / 1024.0;
            diskTotalGb = drive.TotalSize / 1024.0 / 1024.0 / 1024.0;
        }
        catch { /* bo qua */ }

        double? cpuTempC = CpuTemperatureReader.TryRead();

        return new SystemSnapshot
        {
            CpuPercent = Math.Round(CpuPercent, 1),
            RamUsedGb = Math.Round(usedRamGb, 1),
            RamTotalGb = Math.Round(totalRamGb, 1),
            DiskFreeGb = diskFreeGb.HasValue ? Math.Round(diskFreeGb.Value, 1) : null,
            DiskTotalGb = diskTotalGb.HasValue ? Math.Round(diskTotalGb.Value, 1) : null,
            BatteryPercent = batteryPercent,
            Charging = charging,
            CpuTempC = cpuTempC,
            NetUpKBps = Math.Round(NetUpBytesPerSec / 1024.0, 1),
            NetDownKBps = Math.Round(NetDownBytesPerSec / 1024.0, 1),
            UptimeSeconds = Environment.TickCount64 / 1000,
            TailscaleIp = TailscaleService.FindTailscaleIPv4()?.ToString()
        };
    }

    public void Dispose() => _timer.Dispose();
}

public class SystemSnapshot
{
    public double CpuPercent { get; set; }
    public double RamUsedGb { get; set; }
    public double RamTotalGb { get; set; }
    public double? DiskFreeGb { get; set; }
    public double? DiskTotalGb { get; set; }
    public int? BatteryPercent { get; set; }
    public bool? Charging { get; set; }
    public double? CpuTempC { get; set; }
    public double NetUpKBps { get; set; }
    public double NetDownKBps { get; set; }
    public long UptimeSeconds { get; set; }
    public string? TailscaleIp { get; set; }
}
