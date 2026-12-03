using NhmRemote.Services;
using NhmRemote.UI;

namespace NhmRemote;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Per-Monitor V2: can thiet de toa do GetCursorInfo/SetCursorPos/CopyFromScreen
        // khop chinh xac voi pixel that cua man hinh khi Windows dang dung ti le phong
        // to (125%/150%...). Neu khong, con tro chuot co the bi ve sai vi tri (thap chi
        // ra ngoai vung anh) tren may dang bat DPI scaling - rat pho bien tren laptop/PC.
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (args.Contains("--install-watchdog"))
        {
            RunWatchdogInstall();
            return;
        }

        var configService = new ConfigService();
        var authService = new AuthService(configService);
        var screenCapture = new ScreenCaptureService();
        var inputService = new InputService();
        var systemInfo = new SystemInfoService();

        using var hiddenHost = new Form { ShowInTaskbar = false, WindowState = FormWindowState.Minimized, Opacity = 0 };
        hiddenHost.Load += (_, _) => hiddenHost.Hide();
        UiDispatcher.Initialize(hiddenHost);
        hiddenHost.Show();
        hiddenHost.Hide();

        var (app, urls) = WebServerBuilder.Build(configService, authService, screenCapture, inputService, systemInfo);
        _ = app.RunAsync();

        if (configService.Config.StartWithWindows)
        {
            try { StartupRegistryService.SetEnabled(true); } catch { /* bo qua */ }
        }

        if (configService.IsFirstRun)
        {
            using var setupForm = new SetupPasswordForm(authService);
            if (setupForm.ShowDialog() != DialogResult.OK)
            {
                app.StopAsync().Wait(2000);
                return;
            }

            WatchdogInstaller.WriteExePathForWatchdog();
            if (!WatchdogInstaller.IsAdministrator())
            {
                WatchdogInstaller.RelaunchElevatedToInstall();
            }
        }
        else
        {
            WatchdogInstaller.WriteExePathForWatchdog();
        }

        var trayContext = new TrayApplicationContext(configService, authService, systemInfo, urls);
        Application.Run(trayContext);

        app.StopAsync().Wait(2000);
        systemInfo.Dispose();
    }

    /// <summary>
    /// Nhanh rieng: tien trinh nay duoc khoi dong lai voi quyen Admin (sau UAC) chi de
    /// cai dich vu Watchdog, roi tu dong khoi dong lai ban thuong (khong Admin) va thoat.
    /// </summary>
    private static void RunWatchdogInstall()
    {
        try
        {
            string exeDir = AppContext.BaseDirectory;
            string watchdogExe = Path.Combine(exeDir, "NHM-Remote-Service.exe");

            var configService = new ConfigService();

            bool ok = WatchdogInstaller.InstallServiceElevated(watchdogExe);
            configService.Config.WatchdogInstalled = ok;
            configService.Save();

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = Path.Combine(exeDir, "NHM-Remote.exe"),
                UseShellExecute = true
            });
        }
        catch
        {
            // Nguoi dung co the da thay UAC that bai; khong con gi de bao vi khong con UI o nhanh nay
        }
    }
}
