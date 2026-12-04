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
        // Título de la ventana y su forma: aparece centrada en la pantalla, de tamaño fijo y sin botones de maximizar
        // ni minimizar.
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
        // «Paint» se ejecuta cada vez que Windows dibuja el logo: aquí se pinta un círculo claro con las letras «SA»
        // en el centro.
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
            // Título grande con el nombre del comedor.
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
            // Subtítulo que aclara que es solo para personal autorizado.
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
            // Etiqueta y caja donde se escribe el nombre de usuario.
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
            // Etiqueta y caja de la contraseña (se muestra como puntitos).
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

        // Botón verde «Ingresar al sistema».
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
        // Al pulsar el botón (o la tecla Enter) se llama a Ingresar, que revisa los datos.
        ok.Click += (s, e) => Ui.Seguro(Ingresar);
        Controls.Add(ok);
        // Pulsar la tecla Enter equivale a hacer clic en «Ingresar».
        AcceptButton = ok;
    }

    // Revisa que el usuario exista y esté activo y que la contraseña coincida.
    // Si todo está bien, guarda quién entró y deja abrir el sistema; si no, avisa sin decir cuál de los dos datos
    // falló.
    void Ingresar()
    {
        // Se pide a la base el usuario que tenga ese nombre y esté activo (activo = 1). «@u» se reemplaza por lo
        // escrito, de forma segura.
        // «Trim» quita los espacios sobrantes.
        var dt = Db.Tabla(
            "SELECT id_usuario, nombres, apellidos, rol, contrasena_hash FROM usuario WHERE nombre_usuario = @u AND activo = 1",
            ("@u", txtUser.Text.Trim()));

        // Rows.Count == 0 significa «no se encontró a nadie». Si el usuario no existe, o la contraseña (convertida a
        // código) no coincide con la guardada,
        // se avisa y se detiene el ingreso con «return». El mensaje no dice cuál de los dos datos falló, para no dar
        // pistas a un intruso.
        if (dt.Rows.Count == 0 || dt.Rows[0]["contrasena_hash"].ToString() != Seguridad.Sha256(txtPass.Text))
        {
            Ui.Error("Usuario o contraseña incorrectos.");
            return;
        }

        // Se toma la fila encontrada, que ya se sabe que es la correcta.
        var r = dt.Rows[0];
        // Recuerda quién ingresó para usarlo en el resto del programa.
        Sesion.Id = Convert.ToInt32(r["id_usuario"]);
        // Se une nombres y apellidos en un solo texto para mostrarlo arriba a la derecha.
        Sesion.Nombre = r["nombres"] + " " + r["apellidos"];
        Sesion.Rol = r["rol"].ToString();
        // Se marca la ventana como «aceptada»: se cierra y Program.cs abre el sistema.
        DialogResult = DialogResult.OK;
    }
}