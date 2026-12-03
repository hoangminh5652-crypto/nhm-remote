using System.Runtime.Versioning;
using NhmRemote.Services;

namespace NhmRemote.UI;

[SupportedOSPlatform("windows")]
public class TrayApplicationContext : ApplicationContext
{
    private readonly ConfigService _config;
    private readonly AuthService _auth;
    private readonly SystemInfoService _systemInfo;
    private readonly string[] _urls;

    private readonly NotifyIcon _trayIcon;
    private readonly MainForm _mainForm;
    private readonly ToolStripMenuItem _itemStartup;
    private readonly ToolStripMenuItem _itemWatchdogStatus;
    private readonly ToolStripMenuItem _itemWatchdogInstall;
    private readonly ToolStripMenuItem _itemWatchdogUninstall;

    public TrayApplicationContext(ConfigService config, AuthService auth, SystemInfoService systemInfo, string[] urls)
    {
        _config = config;
        _auth = auth;
        _systemInfo = systemInfo;
        _urls = urls;

        _mainForm = new MainForm(_config, _auth, _urls);

        var menu = new ContextMenuStrip();

        var itemOpen = new ToolStripMenuItem("Mo NHM Remote", null, (_, _) => ShowMainForm());
        menu.Items.Add(itemOpen);
        menu.Items.Add(new ToolStripSeparator());

        var itemCopy = new ToolStripMenuItem("Sao chep dia chi truy cap", null, (_, _) => CopyAddress());
        menu.Items.Add(itemCopy);

        var itemPassword = new ToolStripMenuItem("Doi mat khau", null, (_, _) => ChangePassword());
        menu.Items.Add(itemPassword);

        menu.Items.Add(new ToolStripSeparator());

        _itemStartup = new ToolStripMenuItem("Tu khoi dong cung Windows", null, (_, _) => ToggleStartup())
        {
            Checked = StartupRegistryService.IsEnabled(),
            CheckOnClick = false
        };
        menu.Items.Add(_itemStartup);

        var watchdogMenu = new ToolStripMenuItem("Dich vu bao ve (Watchdog)");
        _itemWatchdogStatus = new ToolStripMenuItem("Trang thai: dang kiem tra...") { Enabled = false };
        _itemWatchdogInstall = new ToolStripMenuItem("Cai dat / Sua dich vu bao ve", null, (_, _) => InstallWatchdog());
        _itemWatchdogUninstall = new ToolStripMenuItem("Go dich vu bao ve", null, (_, _) => UninstallWatchdog());
        watchdogMenu.DropDownItems.Add(_itemWatchdogStatus);
        watchdogMenu.DropDownItems.Add(new ToolStripSeparator());
        watchdogMenu.DropDownItems.Add(_itemWatchdogInstall);
        watchdogMenu.DropDownItems.Add(_itemWatchdogUninstall);
        menu.Items.Add(watchdogMenu);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Thoat NHM Remote", null, (_, _) => ExitApp()));

        menu.Opening += (_, _) => RefreshWatchdogStatus();

        Icon trayIconImage;
        try
        {
            trayIconImage = new Icon(Path.Combine(AppContext.BaseDirectory, "Assets", "nhm.ico"));
        }
        catch
        {
            trayIconImage = SystemIcons.Information;
        }

        _trayIcon = new NotifyIcon
        {
            Icon = trayIconImage,
            Text = "NHM Remote - Dieu khien may tinh tu xa",
            ContextMenuStrip = menu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => ShowMainForm();

        RefreshWatchdogStatus();
    }

    private void ShowMainForm()
    {
        if (!_mainForm.Visible) _mainForm.Show();
        _mainForm.WindowState = FormWindowState.Normal;
        _mainForm.Activate();
    }

    private void CopyAddress()
    {
        var url = _urls.FirstOrDefault(u => !u.Contains("127.0.0.1")) ?? _urls.FirstOrDefault() ?? "";
        if (!string.IsNullOrEmpty(url))
        {
            Clipboard.SetText(url);
            _trayIcon.ShowBalloonTip(2000, "NHM Remote", "Da sao chep dia chi truy cap.", ToolTipIcon.Info);
        }
    }

    private void ChangePassword()
    {
        using var dlg = new ChangePasswordForm(_auth);
        dlg.ShowDialog();
    }

    private void ToggleStartup()
    {
        bool newState = !_itemStartup.Checked;
        StartupRegistryService.SetEnabled(newState);
        _config.Config.StartWithWindows = newState;
        _config.Save();
        _itemStartup.Checked = newState;
    }

    private void RefreshWatchdogStatus()
    {
        bool installed = _config.Config.WatchdogInstalled || WatchdogInstaller.IsServiceInstalled();
        _itemWatchdogStatus.Text = installed
            ? "Trang thai: Dang bao ve (tu khoi dong lai neu bi dong)"
            : "Trang thai: Chua cai dat";
        _itemWatchdogUninstall.Enabled = installed;
    }

    private void InstallWatchdog()
    {
        WatchdogInstaller.WriteExePathForWatchdog();
        bool started = WatchdogInstaller.RelaunchElevatedToInstall();
        if (!started)
        {
            MessageBox.Show("Khong the mo hop thoai cap quyen Admin. Hay thu lai va chon 'Yes' tren hop thoai UAC.",
                "NHM Remote", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void UninstallWatchdog()
    {
        var result = MessageBox.Show(
            "Go dich vu bao ve se khien NHM Remote KHONG tu khoi dong lai neu ai do dong app. Ban co chac khong?",
            "NHM Remote", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (result != DialogResult.Yes) return;

        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -WindowStyle Hidden -Command \"sc.exe stop NhmRemoteWatchdog; sc.exe delete NhmRemoteWatchdog\"",
                UseShellExecute = true,
                Verb = "runas"
            };
            System.Diagnostics.Process.Start(psi);
            _config.Config.WatchdogInstalled = false;
            _config.Save();
        }
        catch { /* nguoi dung co the da tu choi UAC */ }
    }

    private void ExitApp()
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _mainForm.Dispose();
        ExitThread();
    }
}
