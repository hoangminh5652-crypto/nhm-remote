using System.Runtime.Versioning;
using NhmRemote.UI;

namespace NhmRemote.Services;

[SupportedOSPlatform("windows")]
public class PrivacyService
{
    private PrivacyOverlayForm? _overlay;
    public bool IsEnabled => _overlay != null;

    public void SetEnabled(bool enabled)
    {
        UiDispatcher.Invoke(() =>
        {
            if (enabled && _overlay == null)
            {
                _overlay = new PrivacyOverlayForm();
                _overlay.Show();
            }
            else if (!enabled && _overlay != null)
            {
                _overlay.Close();
                _overlay.Dispose();
                _overlay = null;
            }
        });
    }
}
