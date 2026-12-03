using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.Versioning;
using System.Windows.Forms;

namespace NhmRemote.Services;

[SupportedOSPlatform("windows")]
public class ScreenCaptureService
{
    private static readonly ImageCodecInfo JpegCodec = ImageCodecInfo.GetImageEncoders()
        .First(c => c.FormatID == ImageFormat.Jpeg.Guid);

    public static List<ScreenInfo> GetScreens()
    {
        var screens = Screen.AllScreens;
        var list = new List<ScreenInfo>();
        for (int i = 0; i < screens.Length; i++)
        {
            list.Add(new ScreenInfo
            {
                Index = i,
                Width = screens[i].Bounds.Width,
                Height = screens[i].Bounds.Height,
                Primary = screens[i].Primary
            });
        }
        return list;
    }

    public static Rectangle GetScreenBounds(int screenIndex)
    {
        var screens = Screen.AllScreens;
        if (screenIndex >= 0 && screenIndex < screens.Length) return screens[screenIndex].Bounds;
        return Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
    }

    public byte[] CaptureJpeg(int quality, int screenIndex)
    {
        var bounds = GetScreenBounds(screenIndex);
        using var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
        }

        using var ms = new MemoryStream();
        var encParams = new EncoderParameters(1);
        encParams.Param[0] = new EncoderParameter(Encoder.Quality, (long)Math.Clamp(quality, 10, 100));
        bitmap.Save(ms, JpegCodec, encParams);
        return ms.ToArray();
    }

    public byte[] CapturePng(int screenIndex)
    {
        var bounds = GetScreenBounds(screenIndex);
        using var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
        }
        using var ms = new MemoryStream();
        bitmap.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }
}

public class ScreenInfo
{
    public int Index { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool Primary { get; set; }
}
