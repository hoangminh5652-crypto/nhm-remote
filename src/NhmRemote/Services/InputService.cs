using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using NhmRemote.Native;

namespace NhmRemote.Services;

[SupportedOSPlatform("windows")]
public class InputService
{
    /// <summary>
    /// Di chuyen con tro theo % trong pham vi 1 man hinh cu the (ho tro nhieu man hinh).
    /// SetCursorPos dung he toa do "virtual screen" cua Windows nen man hinh phu (co the
    /// nam ben trai/tren man hinh chinh, toa do am) van hoat dong dung.
    /// </summary>
    public void MoveMouseAbsolutePercent(double xPct, double yPct, int screenIndex = 0)
    {
        var bounds = ScreenCaptureService.GetScreenBounds(screenIndex);
        int x = bounds.X + (int)(Math.Clamp(xPct, 0, 1) * bounds.Width);
        int y = bounds.Y + (int)(Math.Clamp(yPct, 0, 1) * bounds.Height);
        Win32.SetCursorPos(x, y);
    }

    public void MouseButton(string button, bool down)
    {
        uint flag = button switch
        {
            "left" => down ? Win32.MouseEventFLeftDown : Win32.MouseEventFLeftUp,
            "right" => down ? Win32.MouseEventFRightDown : Win32.MouseEventFRightUp,
            "middle" => down ? Win32.MouseEventFMiddleDown : Win32.MouseEventFMiddleUp,
            _ => 0
        };
        if (flag == 0) return;
        SendMouseInput(flag, 0);
    }

    public void MouseClick(string button)
    {
        MouseButton(button, true);
        MouseButton(button, false);
    }

    public void MouseWheel(int delta)
    {
        SendMouseInput(Win32.MouseEventFWheel, (uint)delta);
    }

    private static void SendMouseInput(uint flags, uint data)
    {
        var input = new Win32.INPUT
        {
            type = Win32.InputMouse,
            u = new Win32.InputUnion
            {
                mi = new Win32.MOUSEINPUT
                {
                    dwFlags = flags,
                    mouseData = data
                }
            }
        };
        Win32.SendInput(1, new[] { input }, Marshal.SizeOf<Win32.INPUT>());
    }

    public void KeyEvent(ushort vk, bool down)
    {
        var input = new Win32.INPUT
        {
            type = Win32.InputKeyboard,
            u = new Win32.InputUnion
            {
                ki = new Win32.KEYBDINPUT
                {
                    wVk = vk,
                    dwFlags = down ? 0 : Win32.KeyEventFKeyUp
                }
            }
        };
        Win32.SendInput(1, new[] { input }, Marshal.SizeOf<Win32.INPUT>());
    }

    public void TypeText(string text)
    {
        foreach (char c in text)
        {
            SendUnicodeChar(c, true);
            SendUnicodeChar(c, false);
        }
    }

    private static void SendUnicodeChar(char c, bool down)
    {
        var input = new Win32.INPUT
        {
            type = Win32.InputKeyboard,
            u = new Win32.InputUnion
            {
                ki = new Win32.KEYBDINPUT
                {
                    wVk = 0,
                    wScan = c,
                    dwFlags = Win32.KeyEventFUnicode | (down ? 0 : Win32.KeyEventFKeyUp)
                }
            }
        };
        Win32.SendInput(1, new[] { input }, Marshal.SizeOf<Win32.INPUT>());
    }

    public void KeyCombo(ushort[] vkCodes)
    {
        foreach (var vk in vkCodes) KeyEvent(vk, true);
        for (int i = vkCodes.Length - 1; i >= 0; i--) KeyEvent(vkCodes[i], false);
    }

    private const ushort VkVolumeMute = 0xAD;
    private const ushort VkVolumeDown = 0xAE;
    private const ushort VkVolumeUp = 0xAF;

    public void VolumeUp() => TapKey(VkVolumeUp);
    public void VolumeDown() => TapKey(VkVolumeDown);
    public void VolumeMute() => TapKey(VkVolumeMute);

    private void TapKey(ushort vk)
    {
        KeyEvent(vk, true);
        KeyEvent(vk, false);
    }

    [DllImport("sas.dll", SetLastError = true)]
    private static extern void SendSAS(bool asUser);

    /// <summary>
    /// Gui Ctrl+Alt+Del that su (Secure Attention Sequence). Chi hoat dong neu
    /// chinh sach "EnableSoftwareSASGeneration" cua Windows da duoc bat.
    /// </summary>
    public bool TrySendCtrlAltDel()
    {
        try
        {
            SendSAS(false);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
