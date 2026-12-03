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

        // Lang nghe tren moi dia chi mang (0.0.0.0) thay vi chi dia chi Tailscale phat hien
        // luc khoi dong: Tailscale co the chua kip cap IP ngay khi app vua mo (tre nhip luc
        // Windows khoi dong), neu chi bind dung dia chi do thi se bo lo va chi con localhost.
        // Mat khau + khoa IP sau nhieu lan sai van la lop bao ve chinh.
        var urls = new[] { $"http://0.0.0.0:{configService.Config.Port}" };
        builder.WebHost.UseUrls(urls);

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
