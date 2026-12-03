using System.Diagnostics;
using System.Runtime.Versioning;

namespace NhmRemote.Services;

[SupportedOSPlatform("windows")]
public static class WatchdogInstaller
{
    private const string ServiceName = "NhmRemoteWatchdog";

    private static string ExePathFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "NHM Remote", "exe-path.txt");

    public static void WriteExePathForWatchdog()
    {
        try
        {
            string dir = Path.GetDirectoryName(ExePathFile)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(ExePathFile, Application.ExecutablePath);
        }
        catch { /* khong the ghi -> watchdog se khong tim thay, bo qua */ }
    }

    public static bool IsAdministrator()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var principal = new System.Security.Principal.WindowsPrincipal(identity);
        return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    public static bool IsServiceInstalled()
    {
        try
        {
            using var sc = ServiceControllerSafe.TryOpen(ServiceName);
            return sc != null;
        }
        catch { return false; }
    }

    /// <summary>
    /// Khoi dong lai chinh app nay voi quyen Admin de cai dat watchdog, roi thoat tien trinh hien tai.
    /// Goi tu luong khong-Admin. Tra ve false neu nguoi dung tu choi UAC.
    /// </summary>
    public static bool RelaunchElevatedToInstall()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = Application.ExecutablePath,
                UseShellExecute = true,
                Verb = "runas",
                Arguments = "--install-watchdog"
            };
            Process.Start(psi);
            return true;
        }
        catch
        {
            return false; // nguoi dung bam "No" tren hop thoai UAC, hoac loi khac
        }
    }

    /// <summary>
    /// Phai duoc goi khi tien trinh DA chay voi quyen Admin (sau khi RelaunchElevatedToInstall).
    /// </summary>
    public static bool InstallServiceElevated(string watchdogExePath)
    {
        if (!File.Exists(watchdogExePath)) return false;

        RunSc($"create {ServiceName} binPath= \"{watchdogExePath}\" start= auto DisplayName= \"NHM Remote Watchdog Service\"");
        RunSc($"failure {ServiceName} reset= 0 actions= restart/5000");
        RunSc($"description {ServiceName} \"Tu khoi dong lai NHM Remote neu bi dong. Co the go trong NHM Remote.\"");
        int result = RunSc($"start {ServiceName}");

        return result == 0 || IsServiceInstalled();
    }

    public static void UninstallServiceElevated()
    {
        RunSc($"stop {ServiceName}");
        RunSc($"delete {ServiceName}");
    }

    private static int RunSc(string arguments)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo
            {
                FileName = "sc.exe",
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            p?.WaitForExit(15000);
            return p?.ExitCode ?? -1;
        }
        catch
        {
            return -1;
        }
    }
}

/// <summary>Bao boc ServiceController de kiem tra service ton tai ma khong nem exception ra ngoai.</summary>
internal static class ServiceControllerSafe
{
    public static System.ServiceProcess.ServiceController? TryOpen(string name)
    {
        try
        {
            var sc = new System.ServiceProcess.ServiceController(name);
            _ = sc.Status; // Nem exception neu service khong ton tai
            return sc;
        }
        catch
        {
            return null;
        }
    }
}
