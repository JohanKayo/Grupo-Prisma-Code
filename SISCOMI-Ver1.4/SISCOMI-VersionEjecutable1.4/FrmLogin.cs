// ARCHIVO: FrmLogin.cs
// La ventana donde se escribe el usuario y la contraseña. Solo deja pasar a personas registradas y activas;
// si los datos no coinciden, muestra un aviso y no abre el sistema.
using System.Data;
using System.Drawing.Drawing2D;

namespace ComedorSantaAna;

// Ventana de ingreso: pide usuario y contraseña y deja pasar solo a personal registrado y activo.
public class FrmLogin : Form
{
    // Cajas donde se escribe el usuario y la contraseña (la contraseña se ve como puntitos).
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

    // Esta parte arma el aspecto de la ventana: logo, títulos, cajas de texto y el botón «Ingresar al sistema».
    public FrmLogin()
    {
        Text = "SISCOMI · Comedor Santa Ana · Iniciar sesión";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Ui.FondoOscuro;
        ForeColor = Color.White;
        ClientSize = new Size(380, 408);

        Icon = Logo.IconoVentana ?? Icon;

        var logo = new LogoTarjeta { Imagen = Logo.Completo, Size = new Size(280, 86), Location = new Point(50, 18), Radio = 16, Margen = 10 };
        Controls.Add(logo);

        Controls.Add(new Label
        {
            Text = "Comedor Infantil Santa Ana",
            Left = 20,
            Top = 114,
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
            Top = 146,
            Width = 340,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Ui.TextoSuave
        });

        Controls.Add(new Label
        {
            Text = "Usuario",
            Left = 36,
            Top = 186,
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Ui.TextoSuave
        });
        txtUser.Left = 36;
        txtUser.Top = 208;
        txtUser.Width = 308;
        Controls.Add(txtUser);

        Controls.Add(new Label
        {
            Text = "Contraseña",
            Left = 36,
            Top = 250,
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Ui.TextoSuave
        });
        txtPass.Left = 36;
        txtPass.Top = 272;
        txtPass.Width = 308;
        Controls.Add(txtPass);

        var ok = new Button
        {
            Text = "Ingresar al sistema",
            Left = 36,
            Top = 326,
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
        ActiveControl = txtUser;
    }

    // Revisa que el usuario exista y esté activo y que la contraseña coincida.
    void Ingresar()
    {
        string usuario = txtUser.Text.Trim();
        if (usuario == "" || txtPass.Text == "")
        {
            Ui.Error("Escribe tu usuario y tu contraseña.");
            (usuario == "" ? txtUser : txtPass).Focus();
            return;
        }
        var dt = Db.Tabla(
            "SELECT id_usuario, nombres, apellidos, rol, contrasena_hash FROM usuario WHERE nombre_usuario = @u AND activo = 1",
            ("@u", usuario));

        if (dt.Rows.Count == 0 || dt.Rows[0]["contrasena_hash"].ToString() != Seguridad.Sha256(txtPass.Text))
        {
            Ui.Error("Usuario o contraseña incorrectos.");
            txtPass.Clear();
            txtPass.Focus();
            return;
        }

        var r = dt.Rows[0];
        Sesion.Id = Convert.ToInt32(r["id_usuario"]);
        Sesion.Nombre = r["nombres"] + " " + r["apellidos"];
        Sesion.Rol = r["rol"].ToString();
        DialogResult = DialogResult.OK;
    }
}