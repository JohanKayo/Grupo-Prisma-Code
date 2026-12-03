using System.Data;
using System.Drawing.Drawing2D;

namespace ComedorSantaAna;

public class FrmLogin : Form
{
    readonly TextBox txtUser = new TextBox
    {
        BackColor = Ui.TarjetaFondo,
        ForeColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 11f)
    };
    readonly TextBox txtPass = new TextBox
    {
        UseSystemPasswordChar = true,
        BackColor = Ui.TarjetaFondo,
        ForeColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 11f)
    };

    public FrmLogin()
    {
        Text = "Comedor Santa Ana · Iniciar sesión";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Ui.FondoOscuro;
        ForeColor = Color.White;
        ClientSize = new Size(380, 380);

        // Logo circular "SA" centrado
        var logo = new Panel { Size = new Size(52, 52), Location = new Point(164, 24), BackColor = Color.Transparent };
        logo.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(Color.FromArgb(198, 224, 219));
            e.Graphics.FillEllipse(brush, 0, 0, 51, 51);
            TextRenderer.DrawText(e.Graphics, "SA", new Font("Segoe UI", 13f, FontStyle.Bold),
                new Rectangle(0, 0, 52, 52), Ui.FondoOscuro, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        Controls.Add(logo);

        Controls.Add(new Label
        {
            Text = "Comedor Infantil Santa Ana",
            Left = 20,
            Top = 86,
            Width = 340,
            Height = 32,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 15f, FontStyle.Bold),
            ForeColor = Color.White
        });

        Controls.Add(new Label
        {
            Text = "Cala Cala · Acceso solo para personal autorizado",
            Left = 20,
            Top = 118,
            Width = 340,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Ui.TextoSuave
        });

        Controls.Add(new Label
        {
            Text = "Usuario",
            Left = 36,
            Top = 158,
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Ui.TextoSuave
        });
        txtUser.Left = 36;
        txtUser.Top = 180;
        txtUser.Width = 308;
        Controls.Add(txtUser);

        Controls.Add(new Label
        {
            Text = "Contraseña",
            Left = 36,
            Top = 222,
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Ui.TextoSuave
        });
        txtPass.Left = 36;
        txtPass.Top = 244;
        txtPass.Width = 308;
        Controls.Add(txtPass);

        var ok = new Button
        {
            Text = "Ingresar al sistema",
            Left = 36,
            Top = 298,
            Width = 308,
            Height = 42,
            BackColor = Color.FromArgb(22, 122, 108),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        ok.FlatAppearance.BorderColor = Ui.TarjetaBorde;
        ok.Click += (s, e) => Ui.Seguro(Ingresar);
        Controls.Add(ok);
        AcceptButton = ok;
    }

    void Ingresar()
    {
        var dt = Db.Tabla(
            "SELECT id_usuario, nombres, apellidos, rol, contrasena_hash FROM usuario WHERE nombre_usuario = @u AND activo = 1",
            ("@u", txtUser.Text.Trim()));

        if (dt.Rows.Count == 0 || dt.Rows[0]["contrasena_hash"].ToString() != Seguridad.Sha256(txtPass.Text))
        {
            Ui.Error("Usuario o contraseña incorrectos.");
            return;
        }

        var r = dt.Rows[0];
        Sesion.Id = Convert.ToInt32(r["id_usuario"]);
        Sesion.Nombre = r["nombres"] + " " + r["apellidos"];
        Sesion.Rol = r["rol"].ToString();
        DialogResult = DialogResult.OK;
    }
}