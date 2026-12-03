using System.Runtime.Versioning;
using System.Windows.Forms;

namespace NhmRemote.UI;

/// <summary>
/// Lop phu mau den toan man hinh that cua may, de nguoi dung ngoi canh khong thay
/// noi dung, trong khi nguoi dieu khien tu xa van xem binh thuong qua stream.
/// KHONG tat man hinh phan cung, chi la 1 cua so phu len tren.
/// </summary>
[SupportedOSPlatform("windows")]
public class PrivacyOverlayForm : Form
{
    public PrivacyOverlayForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Maximized;
        Bounds = SystemInformation.VirtualScreen;
        BackColor = Color.Black;
        TopMost = true;
        ShowInTaskbar = false;
        Cursor = Cursors.No;

        var label = new Label
        {
            Text = "NHM Remote - Che do rieng tu dang bat",
            ForeColor = Color.DimGray,
            Font = new Font("Segoe UI", 12),
            AutoSize = true,
            Anchor = AnchorStyles.None
        };
        Controls.Add(label);
        Load += (_, _) =>
        {
            label.Location = new Point((ClientSize.Width - label.Width) / 2, (ClientSize.Height - label.Height) / 2);
        };
    }

    protected override bool ShowWithoutActivation => true;
}
