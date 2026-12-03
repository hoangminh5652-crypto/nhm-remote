using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.Versioning;
using System.Windows.Forms;
using NhmRemote.Native;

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
            DrawCursor(g, bounds);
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
            DrawCursor(g, bounds);
        }
        using var ms = new MemoryStream();
        bitmap.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }

    /// <summary>
    /// CopyFromScreen (GDI BitBlt) khong bao gom con tro chuot trong anh chup - Windows
    /// ve con tro bang 1 co che rieng. Phai tu lay icon con tro hien tai (GetCursorInfo)
    /// va ve len tren anh, dung dung diem "hotspot" (vd dau mui ten) de khop voi vi tri that.
    ///
    /// Man hinh may tinh (vd 1920x1080) bi thu nho rat nhieu de vua man hinh dien thoai,
    /// nen icon con tro co kich thuoc binh thuong (~32px) gan nhu khong the thay duoc giua
    /// 1 anh phuc tap. Vi vay phong to con tro len nhieu lan VA them 1 vong tron mau vang
    /// sang lam diem nhan phia sau, de luon tim thay duoc du zoom nho hay nen anh nao.
    /// </summary>
    private static void DrawCursor(Graphics g, Rectangle bounds)
    {
        try
        {
            if (!Win32.GetCursorInfo(out var cursorInfo)) return;
            if (cursorInfo.flags != Win32.CursorShowing || cursorInfo.hCursor == IntPtr.Zero) return;

            int x = cursorInfo.ptScreenPos.x - bounds.X;
            int y = cursorInfo.ptScreenPos.y - bounds.Y;

            int hotspotX = 0;
            int hotspotY = 0;
            if (Win32.GetIconInfo(cursorInfo.hCursor, out var iconInfo))
            {
                if (iconInfo.hbmMask != IntPtr.Zero) Win32.DeleteObject(iconInfo.hbmMask);
                if (iconInfo.hbmColor != IntPtr.Zero) Win32.DeleteObject(iconInfo.hbmColor);
                hotspotX = iconInfo.xHotspot;
                hotspotY = iconInfo.yHotspot;
            }

            using var icon = Icon.FromHandle(cursorInfo.hCursor);
            using var cursorBitmap = icon.ToBitmap();

            const float scale = 3.0f;
            int scaledW = Math.Max(1, (int)(cursorBitmap.Width * scale));
            int scaledH = Math.Max(1, (int)(cursorBitmap.Height * scale));
            int drawX = x - (int)(hotspotX * scale);
            int drawY = y - (int)(hotspotY * scale);

            int haloSize = (int)(Math.Max(scaledW, scaledH) * 0.85);
            using (var haloBrush = new SolidBrush(Color.FromArgb(110, 255, 214, 0)))
            {
                g.FillEllipse(haloBrush, x - haloSize / 2, y - haloSize / 2, haloSize, haloSize);
            }
            using (var haloPen = new Pen(Color.FromArgb(200, 255, 171, 0), 2))
            {
                g.DrawEllipse(haloPen, x - haloSize / 2, y - haloSize / 2, haloSize, haloSize);
            }

            g.DrawImage(cursorBitmap, drawX, drawY, scaledW, scaledH);
        }
        catch
        {
            // Khong ve duoc con tro (hiem khi xay ra) -> van tra ve anh man hinh binh thuong
        }
    }
}

public class ScreenInfo
{
    public int Index { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool Primary { get; set; }
}
