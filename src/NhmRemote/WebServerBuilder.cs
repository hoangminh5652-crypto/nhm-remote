using NhmRemote.Api;
using NhmRemote.Services;

namespace NhmRemote;

public static class WebServerBuilder
{
    public static (WebApplication App, string[] Urls) Build(
        ConfigService configService,
        AuthService authService,
        ScreenCaptureService screenCapture,
        InputService inputService,
        SystemInfoService systemInfo)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = AppContext.BaseDirectory,
            WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot")
        });

        builder.Logging.ClearProviders();

        var urls = new List<string> { $"http://127.0.0.1:{configService.Config.Port}" };
        var tailscaleIp = TailscaleService.FindTailscaleIPv4();
        if (tailscaleIp != null)
        {
            urls.Add($"http://{tailscaleIp}:{configService.Config.Port}");
        }
        builder.WebHost.UseUrls(urls.ToArray());

        builder.Services.AddSingleton(configService);
        builder.Services.AddSingleton(authService);
        builder.Services.AddSingleton(screenCapture);
        builder.Services.AddSingleton(inputService);
        builder.Services.AddSingleton(systemInfo);
        builder.Services.AddSingleton<PrivacyService>();
        builder.Services.AddSingleton<PowerScheduleService>();

        var app = builder.Build();

        app.UseWebSockets();
        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapNhmApi();

        return (app, urls.ToArray());
    }
}
