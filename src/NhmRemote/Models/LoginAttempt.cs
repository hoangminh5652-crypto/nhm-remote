namespace NhmRemote.Models;

public class LoginAttempt
{
    public DateTimeOffset Time { get; set; } = DateTimeOffset.Now;
    public string Ip { get; set; } = "";
    public bool Success { get; set; }
}
