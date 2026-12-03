using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.Versioning;
using NhmRemote.Native;

namespace NhmRemote.Services;

[SupportedOSPlatform("windows")]
public class ScreenCaptureService
{
    private static readonly ImageCodecInfo JpegCodec = ImageCodecInfo.GetImageEncoders()
        .First(c => c.FormatID == ImageFormat.Jpeg.Guid);

    public (int Width, int Height) GetScreenSize()
    {
        int w = Win32.GetSystemMetrics(Win32.SM_CXSCREEN);
        int h = Win32.GetSystemMetrics(Win32.SM_CYSCREEN);
        return (w, h);
    }

    public byte[] CaptureJpeg(int quality)
    {
        var (w, h) = GetScreenSize();
        using var bitmap = new Bitmap(w, h, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(0, 0, 0, 0, new Size(w, h), CopyPixelOperation.SourceCopy);
        }

        using var ms = new MemoryStream();
        var encParams = new EncoderParameters(1);
        encParams.Param[0] = new EncoderParameter(Encoder.Quality, (long)Math.Clamp(quality, 10, 100));
        bitmap.Save(ms, JpegCodec, encParams);
        return ms.ToArray();
    }

    public byte[] CapturePng()
    {
        var (w, h) = GetScreenSize();
        using var bitmap = new Bitmap(w, h, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(0, 0, 0, 0, new Size(w, h), CopyPixelOperation.SourceCopy);
        }
        using var ms = new MemoryStream();
        bitmap.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }
}
