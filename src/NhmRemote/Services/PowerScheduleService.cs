using System.Diagnostics;

namespace NhmRemote.Services;

public class PowerScheduleService
{
    private DateTimeOffset? _scheduledAt;

    public DateTimeOffset? ScheduledAt => _scheduledAt;

    public void ScheduleShutdown(int minutes)
    {
        minutes = Math.Clamp(minutes, 1, 1440);
        RunShutdownExe($"/s /t {minutes * 60}");
        _scheduledAt = DateTimeOffset.Now.AddMinutes(minutes);
    }

    public void Cancel()
    {
        RunShutdownExe("/a");
        _scheduledAt = null;
    }

    private static void RunShutdownExe(string args)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "shutdown.exe",
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
        catch { /* bo qua, API se bao loi cho client */ }
    }
}
