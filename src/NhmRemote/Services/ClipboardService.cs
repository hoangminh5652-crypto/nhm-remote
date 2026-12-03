using System.Runtime.Versioning;
using System.Windows.Forms;

namespace NhmRemote.Services;

[SupportedOSPlatform("windows")]
public static class ClipboardService
{
    public static string GetText()
    {
        return UiDispatcher.Invoke(() =>
        {
            try { return Clipboard.ContainsText() ? Clipboard.GetText() : ""; }
            catch { return ""; }
        });
    }

    public static void SetText(string text)
    {
        UiDispatcher.Invoke(() =>
        {
            try { Clipboard.SetText(text ?? ""); }
            catch { /* clipboard dang bi ung dung khac khoa, bo qua */ }
        });
    }
}
