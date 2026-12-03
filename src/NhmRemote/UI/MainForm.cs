using System.Runtime.Versioning;
using NhmRemote.Services;
using QRCoder;

namespace NhmRemote.UI;

[SupportedOSPlatform("windows")]
public class MainForm : Form
{
    private readonly ConfigService _config;
    private readonly AuthService _auth;
    private readonly string[] _urls;
    private readonly PictureBox _qrBox;
    private readonly Label _lblUrl;

    public MainForm(ConfigService config, AuthService auth, string[] urls)
    {
        _config = config;
        _auth = auth;
        _urls = urls;

        Text = "NHM Remote";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(360, 440);

        var lblTitle = new Label
        {
            Text = "NHM Remote dang chay",
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 16)
        };

        var lblHint = new Label
        {
            Text = "Quet ma QR hoac mo dia chi ben duoi bang trinh duyet tren dien thoai/PC khac (cung mang Tailscale):",
            AutoSize = false,
            Size = new Size(320, 40),
            Location = new Point(20, 50)
        };

        _qrBox = new PictureBox
        {
            Location = new Point(80, 96),
            Size = new Size(200, 200),
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle
        };

        _lblUrl = new Label
        {
            Text = "",
            AutoSize = false,
            Size = new Size(320, 40),
            Location = new Point(20, 304),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Consolas", 10)
        };

        var btnCopy = new Button { Text = "Sao chep dia chi", Location = new Point(20, 350), Size = new Size(320, 30) };
        var btnPassword = new Button { Text = "Doi mat khau", Location = new Point(20, 386), Size = new Size(155, 30) };
        var btnFolder = new Button { Text = "Mo thu muc cau hinh", Location = new Point(185, 386), Size = new Size(155, 30) };

        btnCopy.Click += (_, _) =>
        {
            Clipboard.SetText(BestUrl());
            MessageBox.Show(this, "Da sao chep dia chi vao clipboard.", "NHM Remote",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        };

        btnPassword.Click += (_, _) =>
        {
            using var dlg = new ChangePasswordForm(_auth);
            dlg.ShowDialog(this);
        };

        btnFolder.Click += (_, _) =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = ConfigService.GetConfigDir(),
                    UseShellExecute = true
                });
            }
            catch { /* bo qua */ }
        };

        Controls.AddRange(new Control[] { lblTitle, lblHint, _qrBox, _lblUrl, btnCopy, btnPassword, btnFolder });

        Load += (_, _) => RefreshQr();

        FormClosing += (_, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
        };
    }

    private string BestUrl()
    {
        var tailscaleUrl = _urls.FirstOrDefault(u => !u.Contains("127.0.0.1"));
        return tailscaleUrl ?? _urls.FirstOrDefault() ?? "";
    }

    private void RefreshQr()
    {
        string url = BestUrl();
        _lblUrl.Text = string.IsNullOrEmpty(url) ? "Khong tim thay dia chi Tailscale. Hay bat Tailscale va mo lai cua so nay." : url;

        if (string.IsNullOrEmpty(url)) return;

        try
        {
            using var generator = new QRCodeGenerator();
            var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new QRCode(data);
            _qrBox.Image = qrCode.GetGraphic(8);
        }
        catch
        {
            // Khong ve duoc QR (hiem), van con dia chi dang text de nguoi dung go tay
        }
    }

    protected override void SetVisibleCore(bool value)
    {
        base.SetVisibleCore(value);
        if (value) RefreshQr();
    }
}
