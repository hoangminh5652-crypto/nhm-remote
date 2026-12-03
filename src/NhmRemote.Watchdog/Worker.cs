namespace NhmRemote.Watchdog;

/// <summary>
/// Dịch vụ "lính gác": cứ vài giây kiểm tra NHM-Remote.exe còn chạy trong phiên
/// desktop đang đăng nhập hay không, nếu không thì tự khởi động lại nó.
/// </summary>
public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;

    private static readonly string PathFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "NHM Remote", "exe-path.txt");

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("NHM Remote Watchdog da khoi dong");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                CheckAndRelaunch();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Loi khi kiem tra NHM Remote");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(12), stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
    }

    private void CheckAndRelaunch()
    {
        if (!File.Exists(PathFile))
        {
            return; // App chinh chua ghi duong dan cai dat -> chua san sang
        }

        string exePath = File.ReadAllText(PathFile).Trim();
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
        {
            return;
        }

        uint? sessionId = SessionLauncher.GetActiveSessionId();
        if (sessionId is null)
        {
            return; // Chua co ai dang nhap Windows (man hinh khoa / khong co phien)
        }

        string exeName = Path.GetFileNameWithoutExtension(exePath);
        bool isRunning = false;

        foreach (var process in System.Diagnostics.Process.GetProcessesByName(exeName))
        {
            try
            {
                if ((uint)process.SessionId == sessionId.Value)
                {
                    isRunning = true;
                    break;
                }
            }
            catch
            {
                // Tien trinh co the da thoat giua chung, bo qua
            }
        }

        if (!isRunning)
        {
            _logger.LogInformation("NHM Remote khong chay trong session {Session}, dang khoi dong lai", sessionId);
            SessionLauncher.TryLaunchInSession(sessionId.Value, exePath);
        }
    }
}
