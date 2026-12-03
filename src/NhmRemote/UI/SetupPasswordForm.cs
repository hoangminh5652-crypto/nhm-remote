using System.Runtime.Versioning;
using NhmRemote.Services;

namespace NhmRemote.UI;

[SupportedOSPlatform("windows")]
public class SetupPasswordForm : Form
{
    private readonly AuthService _auth;
    private readonly TextBox _txtPassword;
    private readonly TextBox _txtConfirm;
    private readonly Label _lblError;

    public SetupPasswordForm(AuthService auth)
    {
        _auth = auth;

        Text = "NHM Remote - Dat mat khau lan dau";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(380, 240);

        var lblTitle = new Label
        {
            Text = "Chao mung den NHM Remote!",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 16)
        };

        var lblInfo = new Label
        {
            Text = "Hay dat mat khau de dieu khien may tinh nay tu xa (dien thoai, trinh duyet).",
            AutoSize = false,
            Size = new Size(340, 40),
            Location = new Point(20, 46)
        };

        var lblPass = new Label { Text = "Mat khau (it nhat 6 ky tu):", AutoSize = true, Location = new Point(20, 94) };
        _txtPassword = new TextBox { Location = new Point(20, 114), Size = new Size(340, 24), UseSystemPasswordChar = true };

        var lblConfirm = new Label { Text = "Nhap lai mat khau:", AutoSize = true, Location = new Point(20, 144) };
        _txtConfirm = new TextBox { Location = new Point(20, 164), Size = new Size(340, 24), UseSystemPasswordChar = true };

        _lblError = new Label
        {
            Text = "",
            ForeColor = Color.Firebrick,
            AutoSize = false,
            Size = new Size(340, 20),
            Location = new Point(20, 192)
        };

        var btnOk = new Button { Text = "Xac nhan", Location = new Point(185, 192 + 24), Size = new Size(90, 28) };
        var btnCancel = new Button { Text = "De sau", Location = new Point(280, 192 + 24), Size = new Size(80, 28) };

        btnOk.Click += (_, _) => TrySubmit();
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        AcceptButton = btnOk;

        ClientSize = new Size(380, 192 + 24 + 40);

        Controls.AddRange(new Control[] { lblTitle, lblInfo, lblPass, _txtPassword, lblConfirm, _txtConfirm, _lblError, btnOk, btnCancel });
    }

    private void TrySubmit()
    {
        string pass = _txtPassword.Text;
        string confirm = _txtConfirm.Text;

        if (pass.Length < 6)
        {
            _lblError.Text = "Mat khau can it nhat 6 ky tu.";
            return;
        }
        if (pass != confirm)
        {
            _lblError.Text = "Hai mat khau khong khop.";
            return;
        }

        _auth.SetPassword(pass);
        DialogResult = DialogResult.OK;
        Close();
    }
}
