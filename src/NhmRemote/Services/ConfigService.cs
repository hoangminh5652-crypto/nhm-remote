using System.Text.Json;
using NhmRemote.Models;

namespace NhmRemote.Services;

public class ConfigService
{
    private static readonly string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NHM Remote");

    private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly object _lock = new();
    public AppConfig Config { get; private set; }

    public ConfigService()
    {
        Config = Load();
    }

    public static string GetConfigDir() => ConfigDir;

    public bool IsFirstRun => string.IsNullOrEmpty(Config.PasswordHash);

    private static AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json);
                if (cfg != null) return cfg;
            }
        }
        catch
        {
            // File hong hoac khong doc duoc -> tao moi
        }
        return new AppConfig();
    }

    public void Save()
    {
        lock (_lock)
        {
            Directory.CreateDirectory(ConfigDir);
            string json = JsonSerializer.Serialize(Config, JsonOptions);
            File.WriteAllText(ConfigPath, json);
        }
    }

    public void AddLoginAttempt(string ip, bool success)
    {
        lock (_lock)
        {
            Config.LoginHistory.Insert(0, new LoginAttempt { Ip = ip, Success = success });
            while (Config.LoginHistory.Count > 20)
                Config.LoginHistory.RemoveAt(Config.LoginHistory.Count - 1);
        }
        Save();
    }
}
