using System.Runtime.Versioning;
using NhmRemote.Services;

namespace NhmRemote.UI;

[SupportedOSPlatform("windows")]
public class ChangePasswordForm : Form
{
    private readonly AuthService _auth;
    private readonly TextBox _txtCurrent;
    private readonly TextBox _txtNew;
    private readonly TextBox _txtConfirm;
    private readonly Label _lblError;

    public ChangePasswordForm(AuthService auth)
    {
        _auth = auth;

        Text = "Doi mat khau";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(340, 260);

        var lblCurrent = new Label { Text = "Mat khau hien tai:", AutoSize = true, Location = new Point(20, 16) };
        _txtCurrent = new TextBox { Location = new Point(20, 36), Size = new Size(300, 24), UseSystemPasswordChar = true };

        var lblNew = new Label { Text = "Mat khau moi (it nhat 6 ky tu):", AutoSize = true, Location = new Point(20, 68) };
        _txtNew = new TextBox { Location = new Point(20, 88), Size = new Size(300, 24), UseSystemPasswordChar = true };

        var lblConfirm = new Label { Text = "Nhap lai mat khau moi:", AutoSize = true, Location = new Point(20, 120) };
        _txtConfirm = new TextBox { Location = new Point(20, 140), Size = new Size(300, 24), UseSystemPasswordChar = true };

        _lblError = new Label
        {
            Text = "",
            ForeColor = Color.Firebrick,
            AutoSize = false,
            Size = new Size(300, 36),
            Location = new Point(20, 168)
        };

        var btnOk = new Button { Text = "Doi mat khau", Location = new Point(140, 210), Size = new Size(100, 28) };
        var btnCancel = new Button { Text = "Huy", Location = new Point(246, 210), Size = new Size(74, 28) };

        btnOk.Click += (_, _) => TrySubmit();
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        AcceptButton = btnOk;

        Controls.AddRange(new Control[] { lblCurrent, _txtCurrent, lblNew, _txtNew, lblConfirm, _txtConfirm, _lblError, btnOk, btnCancel });
    }

    private void TrySubmit()
    {
        if (!_auth.VerifyPassword(_txtCurrent.Text, "127.0.0.1"))
        {
            _lblError.Text = "Mat khau hien tai khong dung.";
            return;
        }
        if (_txtNew.Text.Length < 6)
        {
            _lblError.Text = "Mat khau moi can it nhat 6 ky tu.";
            return;
        }
        if (_txtNew.Text != _txtConfirm.Text)
        {
            _lblError.Text = "Hai mat khau moi khong khop.";
            return;
        }

        _auth.SetPassword(_txtNew.Text);
        MessageBox.Show(this, "Da doi mat khau thanh cong.", "NHM Remote",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
        DialogResult = DialogResult.OK;
        Close();
    }
}
