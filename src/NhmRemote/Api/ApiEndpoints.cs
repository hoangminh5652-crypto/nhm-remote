using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using NhmRemote.Models;
using NhmRemote.Services;

namespace NhmRemote.Api;

public static class ApiEndpoints
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public static void MapNhmApi(this WebApplication app)
    {
        MapAuth(app);
        MapInfo(app);
        MapScreens(app);
        MapStream(app);
        MapInputWs(app);
        MapPower(app);
        MapShortcuts(app);
        MapClipboardAndType(app);
        MapScreenshot(app);
        MapPrivacy(app);
        MapWatchdog(app);
    }

    private static string ClientIp(HttpContext ctx) =>
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static bool RequireAuth(HttpContext ctx, AuthService auth)
    {
        if (auth.IsAuthenticated(ctx)) return true;
        ctx.Response.StatusCode = 401;
        return false;
    }

    // ------------------------------------------------------------ Auth

    private static void MapAuth(WebApplication app)
    {
        app.MapGet("/api/auth/state", (ConfigService config, AuthService auth, HttpContext ctx) =>
        {
            return Results.Json(new
            {
                firstRun = config.IsFirstRun,
                authenticated = auth.IsAuthenticated(ctx)
            });
        });

        app.MapPost("/api/auth/first-run", IResult (LoginRequest req, ConfigService config, AuthService auth) =>
        {
            if (!config.IsFirstRun) return Results.BadRequest(new { error = "Da dat mat khau roi" });
            if (string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
                return Results.BadRequest(new { error = "Mat khau can it nhat 6 ky tu" });

            auth.SetPassword(req.Password);
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/auth/login", IResult (LoginRequest req, AuthService auth, ConfigService config, HttpContext ctx) =>
        {
            string ip = ClientIp(ctx);

            if (config.IsFirstRun)
                return Results.BadRequest(new { error = "Chua dat mat khau" });

            if (auth.IsLockedOut(ip))
            {
                var remaining = auth.GetLockoutRemaining(ip);
                return Results.Json(new { ok = false, lockedSeconds = (int)(remaining?.TotalSeconds ?? 0) }, statusCode: 429);
            }

            bool ok = auth.VerifyPassword(req.Password ?? "", ip);
            if (!ok) return Results.Json(new { ok = false, error = "Sai mat khau" }, statusCode: 401);

            string token = auth.CreateSession();
            ctx.Response.Cookies.Append(AuthService.GetCookieName(), token, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.Now.AddDays(30),
                Path = "/"
            });
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/auth/logout", (HttpContext ctx, AuthService auth) =>
        {
            auth.InvalidateSession(ctx.Request.Cookies[AuthService.GetCookieName()]);
            ctx.Response.Cookies.Delete(AuthService.GetCookieName());
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/auth/change-password", IResult (ChangePasswordRequest req, HttpContext ctx, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            if (!auth.VerifyPassword(req.CurrentPassword ?? "", ClientIp(ctx)))
                return Results.BadRequest(new { error = "Mat khau hien tai khong dung" });
            if (string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 6)
                return Results.BadRequest(new { error = "Mat khau moi can it nhat 6 ky tu" });

            auth.SetPassword(req.NewPassword);
            return Results.Ok(new { ok = true });
        });

        app.MapGet("/api/loginlog", IResult (HttpContext ctx, AuthService auth, ConfigService config) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            return Results.Json(config.Config.LoginHistory);
        });
    }

    // ------------------------------------------------------------ Dashboard info

    private static void MapInfo(WebApplication app)
    {
        app.MapGet("/api/status", IResult (HttpContext ctx, AuthService auth, SystemInfoService sysInfo,
            ConfigService config, PrivacyService privacy, PowerScheduleService schedule) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();

            var snap = sysInfo.GetSnapshot();
            return Results.Json(new
            {
                snap.CpuPercent,
                snap.RamUsedGb,
                snap.RamTotalGb,
                snap.DiskFreeGb,
                snap.DiskTotalGb,
                snap.BatteryPercent,
                snap.Charging,
                snap.CpuTempC,
                snap.NetUpKBps,
                snap.NetDownKBps,
                snap.UptimeSeconds,
                snap.TailscaleIp,
                port = config.Config.Port,
                privacyEnabled = privacy.IsEnabled,
                watchdogInstalled = config.Config.WatchdogInstalled,
                scheduledShutdownAt = schedule.ScheduledAt
            });
        });
    }

    // ------------------------------------------------------------ Danh sach man hinh

    private static void MapScreens(WebApplication app)
    {
        app.MapGet("/api/screens", IResult (HttpContext ctx, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            return Results.Json(ScreenCaptureService.GetScreens());
        });
    }

    // ------------------------------------------------------------ MJPEG stream

    private static void MapStream(WebApplication app)
    {
        app.MapGet("/api/stream.mjpg", async (HttpContext ctx, ScreenCaptureService capture,
            ConfigService config, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return;

            int screenIndex = int.TryParse(ctx.Request.Query["screen"], out var s) ? s : 0;

            ctx.Response.ContentType = "multipart/x-mixed-replace; boundary=nhmframe";
            ctx.Response.Headers.CacheControl = "no-cache";

            int delayMs = Math.Max(30, 1000 / Math.Max(1, config.Config.StreamFps));

            try
            {
                while (!ctx.RequestAborted.IsCancellationRequested)
                {
                    byte[]? jpeg = null;
                    try { jpeg = capture.CaptureJpeg(config.Config.JpegQuality, screenIndex); }
                    catch { /* man hinh dang khoa hoac loi tam thoi, bo qua frame nay */ }

                    if (jpeg != null)
                    {
                        string header = $"--nhmframe\r\nContent-Type: image/jpeg\r\nContent-Length: {jpeg.Length}\r\n\r\n";
                        await ctx.Response.Body.WriteAsync(Encoding.ASCII.GetBytes(header), ctx.RequestAborted);
                        await ctx.Response.Body.WriteAsync(jpeg, ctx.RequestAborted);
                        await ctx.Response.Body.WriteAsync(Encoding.ASCII.GetBytes("\r\n"), ctx.RequestAborted);
                        await ctx.Response.Body.FlushAsync(ctx.RequestAborted);
                    }

                    await Task.Delay(delayMs, ctx.RequestAborted);
                }
            }
            catch (OperationCanceledException) { /* client ngat xem, binh thuong */ }
            catch (IOException) { /* client ngat ket noi dot ngot, binh thuong */ }
        });
    }

    // ------------------------------------------------------------ Input via WebSocket

    private static void MapInputWs(WebApplication app)
    {
        app.Map("/ws/input", async (HttpContext ctx, InputService input, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return;
            if (!ctx.WebSockets.IsWebSocketRequest)
            {
                ctx.Response.StatusCode = 400;
                return;
            }

            using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
            var buffer = new byte[8192];

            while (ws.State == WebSocketState.Open)
            {
                WebSocketReceiveResult result;
                try
                {
                    result = await ws.ReceiveAsync(buffer, ctx.RequestAborted);
                }
                catch { break; }

                if (result.MessageType == WebSocketMessageType.Close) break;
                if (result.Count == 0) continue;

                string json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                InputMessage? msg;
                try { msg = JsonSerializer.Deserialize<InputMessage>(json, JsonOpts); }
                catch { continue; }
                if (msg == null) continue;

                HandleInputMessage(msg, input);
            }
        });
    }

    private static void HandleInputMessage(InputMessage msg, InputService input)
    {
        try
        {
            switch (msg.Type)
            {
                case "move":
                    if (msg.X is { } x && msg.Y is { } y) input.MoveMouseAbsolutePercent(x, y, msg.Screen ?? 0);
                    break;
                case "button":
                    if (msg.Button != null && msg.Down is { } down) input.MouseButton(msg.Button, down);
                    break;
                case "click":
                    if (msg.Button != null) input.MouseClick(msg.Button);
                    break;
                case "scroll":
                    if (msg.Delta is { } delta) input.MouseWheel(delta);
                    break;
                case "key":
                    if (msg.Vk is { } vk && msg.Down is { } kd) input.KeyEvent(vk, kd);
                    break;
                case "text":
                    if (msg.Text != null) input.TypeText(msg.Text);
                    break;
                case "combo":
                    if (msg.Keys is { Length: > 0 } keys) input.KeyCombo(keys);
                    break;
                case "cad":
                    input.TrySendCtrlAltDel();
                    break;
            }
        }
        catch
        {
            // Mot thao tac loi khong duoc lam sap ca ket noi WebSocket
        }
    }

    // ------------------------------------------------------------ Power / volume / gamepad

    private static void MapPower(WebApplication app)
    {
        app.MapPost("/api/power/shutdown", IResult (HttpContext ctx, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            System.Diagnostics.Process.Start("shutdown", "/s /t 0");
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/power/restart", IResult (HttpContext ctx, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            System.Diagnostics.Process.Start("shutdown", "/r /t 0");
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/power/lock", IResult (HttpContext ctx, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            NhmRemote.Native.Win32.LockWorkStation();
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/power/sleep", IResult (HttpContext ctx, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend, true, false);
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/power/schedule", IResult (ScheduleRequest req, HttpContext ctx, AuthService auth, PowerScheduleService schedule) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            schedule.ScheduleShutdown(req.Minutes);
            return Results.Ok(new { ok = true, scheduledAt = schedule.ScheduledAt });
        });

        app.MapPost("/api/power/cancel-schedule", IResult (HttpContext ctx, AuthService auth, PowerScheduleService schedule) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            schedule.Cancel();
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/volume/{action}", IResult (string action, HttpContext ctx, AuthService auth, InputService input) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            switch (action)
            {
                case "up": input.VolumeUp(); break;
                case "down": input.VolumeDown(); break;
                case "mute": input.VolumeMute(); break;
                default: return Results.BadRequest();
            }
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/gamepad/{action}", IResult (string action, HttpContext ctx, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            bool ok = action switch
            {
                "disable" => GamepadControlService.RequestDisable(),
                "enable" => GamepadControlService.RequestEnable(),
                _ => false
            };
            return ok ? Results.Ok(new { ok = true }) : Results.BadRequest(new { ok = false });
        });
    }

    // ------------------------------------------------------------ Shortcuts

    private static void MapShortcuts(WebApplication app)
    {
        app.MapGet("/api/shortcuts", IResult (HttpContext ctx, AuthService auth, ConfigService config) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            return Results.Json(config.Config.Shortcuts);
        });

        app.MapPost("/api/shortcuts", IResult (AddShortcutRequest req, HttpContext ctx, AuthService auth, ConfigService config) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Path))
                return Results.BadRequest(new { error = "Thieu ten hoac duong dan" });

            var item = new ShortcutItem { Name = req.Name.Trim(), Path = req.Path.Trim() };
            config.Config.Shortcuts.Add(item);
            config.Save();
            return Results.Ok(item);
        });

        app.MapDelete("/api/shortcuts/{id}", IResult (string id, HttpContext ctx, AuthService auth, ConfigService config) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            config.Config.Shortcuts.RemoveAll(s => s.Id == id);
            config.Save();
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/shortcuts/{id}/launch", IResult (string id, HttpContext ctx, AuthService auth, ConfigService config) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            var item = config.Config.Shortcuts.FirstOrDefault(s => s.Id == id);
            if (item == null) return Results.NotFound();

            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = item.Path,
                    UseShellExecute = true
                });
                return Results.Ok(new { ok = true });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });
    }

    // ------------------------------------------------------------ Clipboard & type text

    private static void MapClipboardAndType(WebApplication app)
    {
        app.MapGet("/api/clipboard", IResult (HttpContext ctx, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            return Results.Json(new { text = ClipboardService.GetText() });
        });

        app.MapPost("/api/clipboard", IResult (TextRequest req, HttpContext ctx, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            ClipboardService.SetText(req.Text ?? "");
            return Results.Ok(new { ok = true });
        });

        app.MapPost("/api/type", IResult (TextRequest req, HttpContext ctx, AuthService auth, InputService input) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            input.TypeText(req.Text ?? "");
            return Results.Ok(new { ok = true });
        });
    }

    // ------------------------------------------------------------ Screenshot

    private static void MapScreenshot(WebApplication app)
    {
        app.MapGet("/api/screenshot.png", IResult (HttpContext ctx, AuthService auth, ScreenCaptureService capture) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            int screenIndex = int.TryParse(ctx.Request.Query["screen"], out var s) ? s : 0;
            byte[] png = capture.CapturePng(screenIndex);
            string name = $"nhm-remote-{DateTime.Now:yyyyMMdd-HHmmss}.png";
            return Results.File(png, "image/png", name);
        });
    }

    // ------------------------------------------------------------ Privacy mode

    private static void MapPrivacy(WebApplication app)
    {
        app.MapGet("/api/privacy", IResult (HttpContext ctx, AuthService auth, PrivacyService privacy) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            return Results.Json(new { enabled = privacy.IsEnabled });
        });

        app.MapPost("/api/privacy/{state}", IResult (string state, HttpContext ctx, AuthService auth, PrivacyService privacy) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            privacy.SetEnabled(state == "on");
            return Results.Ok(new { ok = true, enabled = privacy.IsEnabled });
        });
    }

    // ------------------------------------------------------------ Watchdog

    private static void MapWatchdog(WebApplication app)
    {
        app.MapGet("/api/watchdog/status", IResult (HttpContext ctx, AuthService auth, ConfigService config) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            return Results.Json(new { installed = config.Config.WatchdogInstalled || WatchdogInstaller.IsServiceInstalled() });
        });

        app.MapPost("/api/watchdog/install", IResult (HttpContext ctx, AuthService auth) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
            bool started = WatchdogInstaller.RelaunchElevatedToInstall();
            return Results.Ok(new { ok = started, note = "Hay xac nhan hop thoai UAC tren man hinh may, sau do app se tu khoi dong lai." });
        });

        app.MapPost("/api/watchdog/uninstall", IResult (HttpContext ctx, AuthService auth, ConfigService config) =>
        {
            if (!RequireAuth(ctx, auth)) return Results.Unauthorized();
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
                config.Config.WatchdogInstalled = false;
                config.Save();
                return Results.Ok(new { ok = true });
            }
            catch
            {
                return Results.BadRequest(new { ok = false });
            }
        });
    }
}
