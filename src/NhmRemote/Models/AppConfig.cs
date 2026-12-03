namespace NhmRemote.Models;

public class AppConfig
{
    public string? PasswordHash { get; set; }
    public string? PasswordSalt { get; set; }
    public int PasswordIterations { get; set; } = 210_000;

    public int Port { get; set; } = 8787;
    public bool StartWithWindows { get; set; } = true;
    public int JpegQuality { get; set; } = 55;
    public int StreamFps { get; set; } = 10;

    public bool WatchdogInstalled { get; set; } = false;
    public bool WatchdogDeclinedOnce { get; set; } = false;

    public List<ShortcutItem> Shortcuts { get; set; } = new();
    public List<LoginAttempt> LoginHistory { get; set; } = new();
}
