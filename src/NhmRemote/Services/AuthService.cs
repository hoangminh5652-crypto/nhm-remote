using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace NhmRemote.Services;

public class AuthService
{
    private const string CookieName = "nhm_session";
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(30);
    private static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(15);
    private const int MaxFailedAttempts = 5;

    private readonly ConfigService _config;
    private readonly ConcurrentDictionary<string, DateTimeOffset> _sessions = new();
    private readonly ConcurrentDictionary<string, (int Count, DateTimeOffset FirstFailure, DateTimeOffset? LockedUntil)> _failures = new();

    public AuthService(ConfigService config)
    {
        _config = config;
    }

    public void SetPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        int iterations = _config.Config.PasswordIterations;
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);

        _config.Config.PasswordSalt = Convert.ToBase64String(salt);
        _config.Config.PasswordHash = Convert.ToBase64String(hash);
        _config.Save();
    }

    public bool IsLockedOut(string ip)
    {
        if (_failures.TryGetValue(ip, out var entry) && entry.LockedUntil is { } until)
        {
            if (DateTimeOffset.Now < until) return true;
            _failures.TryRemove(ip, out _);
        }
        return false;
    }

    public TimeSpan? GetLockoutRemaining(string ip)
    {
        if (_failures.TryGetValue(ip, out var entry) && entry.LockedUntil is { } until && DateTimeOffset.Now < until)
            return until - DateTimeOffset.Now;
        return null;
    }

    public bool VerifyPassword(string password, string ip)
    {
        if (string.IsNullOrEmpty(_config.Config.PasswordHash) || string.IsNullOrEmpty(_config.Config.PasswordSalt))
        {
            return false;
        }

        byte[] salt = Convert.FromBase64String(_config.Config.PasswordSalt);
        byte[] expected = Convert.FromBase64String(_config.Config.PasswordHash);
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, _config.Config.PasswordIterations, HashAlgorithmName.SHA256, 32);

        bool ok = CryptographicOperations.FixedTimeEquals(expected, actual);

        if (ok)
        {
            _failures.TryRemove(ip, out _);
        }
        else
        {
            RegisterFailure(ip);
        }

        _config.AddLoginAttempt(ip, ok);
        return ok;
    }

    private void RegisterFailure(string ip)
    {
        _failures.AddOrUpdate(ip,
            _ => (1, DateTimeOffset.Now, null),
            (_, old) =>
            {
                int count = old.Count + 1;
                if (DateTimeOffset.Now - old.FirstFailure > LockoutWindow)
                {
                    count = 1;
                    return (count, DateTimeOffset.Now, null);
                }
                DateTimeOffset? lockedUntil = count >= MaxFailedAttempts
                    ? DateTimeOffset.Now + LockoutWindow
                    : null;
                return (count, old.FirstFailure, lockedUntil);
            });
    }

    public string CreateSession()
    {
        string token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').Replace("=", "");
        _sessions[token] = DateTimeOffset.Now + SessionLifetime;
        return token;
    }

    public bool ValidateSession(string? token)
    {
        if (string.IsNullOrEmpty(token)) return false;
        if (_sessions.TryGetValue(token, out var expiry))
        {
            if (DateTimeOffset.Now < expiry) return true;
            _sessions.TryRemove(token, out _);
        }
        return false;
    }

    public void InvalidateSession(string? token)
    {
        if (!string.IsNullOrEmpty(token))
            _sessions.TryRemove(token, out _);
    }

    public static string GetCookieName() => CookieName;

    public bool IsAuthenticated(HttpContext ctx)
    {
        string? token = ctx.Request.Cookies[CookieName];
        return ValidateSession(token);
    }
}
