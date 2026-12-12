// ARCHIVO: FrmPrincipal.cs
// La ventana principal tras ingresar: barra superior con logo, menú de pestañas, nombre de quien ingresó y botón «Salir»;
// debajo, la pantalla de la pestaña elegida.
using System.Drawing.Drawing2D;

namespace ComedorSantaAna;

// Ventana principal del sistema: una barra superior con el menú y, debajo, la pantalla de la opción elegida.
public class FrmPrincipal : Form
{
    // Recuerda si se cerró con el botón «Salir», para que el programa vuelva a pedir usuario y contraseña.
    public bool CerroSesion;
    readonly Panel contenedorModulo = new Panel { Dock = DockStyle.Fill, BackColor = Ui.FondoOscuro };
    readonly FlowLayoutPanel navMenu = new FlowLayoutPanel
    {
        AutoSize = true,
        WrapContents = false,
        BackColor = Color.Transparent,
        Margin = new Padding(20, 12, 0, 0)
    };
    // Lista de pestañas del menú: cada una une un botón con su pantalla.
    readonly List<(Button Btn, UcBase Modulo)> modulos = new();

    // Esta parte arma la ventana: barra superior con logo, menú, nombre de quien ingresó y botón «Salir».
    public FrmPrincipal()
    {
        Text = "SISCOMI · Comedor Infantil Santa Ana · Cala Cala";
        Icon = Logo.IconoVentana ?? Icon;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1050, 680);
        BackColor = Ui.FondoOscuro;

        var barra = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = Color.FromArgb(20, 38, 35)
        };
        barra.Paint += (s, e) =>
        {
            using var pen = new Pen(Ui.TarjetaBorde, 1);
            e.Graphics.DrawLine(pen, 0, barra.Height - 1, barra.Width, barra.Height - 1);
        };

        var logo = new LogoTarjeta { Imagen = Logo.Icono, Size = new Size(44, 44), Location = new Point(18, 9), Radio = 10, Margen = 3 };

        var lblMarca = new Label
        {
            Text = "SISCOMI",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(70, 9)
        };
        var lblSubmarca = new Label
        {
            Text = "Comedor Infantil Santa Ana · Cala Cala",
            ForeColor = Ui.TextoSuave,
            Font = new Font("Segoe UI", 8.5f),
            AutoSize = true,
            Location = new Point(71, 33)
        };

        navMenu.Location = new Point(355, 13);

        var btnSalir = new Button
        {
            Text = "Salir",
            Dock = DockStyle.Right,
            Width = 75,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(35, 62, 58),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(10)
        };
        btnSalir.FlatAppearance.BorderColor = Ui.TarjetaBorde;
        btnSalir.Click += (s, e) =>
        {
            if (!Ui.Confirmar("¿Cerrar la sesión de " + Sesion.Nombre + "?")) return;
            CerroSesion = true;
            Close();
        };

        var lblUsuario = new Label
        {
            Text = Sesion.Nombre + " (" + Sesion.RolTexto + ")",
            ForeColor = Ui.TextoSuave,
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 22, 14, 0),
            Font = new Font("Segoe UI", 9.5f)
        };

        barra.Controls.Add(navMenu);
        barra.Controls.Add(lblMarca);
        barra.Controls.Add(lblSubmarca);
        barra.Controls.Add(logo);
        barra.Controls.Add(lblUsuario);
        barra.Controls.Add(btnSalir);

        Agregar("Panel", new UcPanel(), Roles.Admin, Roles.Asis, Roles.Inv);
        Agregar("Niños", new UcNinos(), Roles.Asis);
        Agregar("Asistencia", new UcAsistencia(), Roles.Asis);
        Agregar("Pagos", new UcPagos(), Roles.Asis);
        Agregar("Donaciones", new UcDonaciones(), Roles.Inv);
        Agregar("Inventario", new UcInventario(), Roles.Inv);
        Agregar("Reportes", new UcReportes());
        Agregar("Usuarios", new UcUsuarios());

        Controls.Add(contenedorModulo);
        Controls.Add(barra);

        Shown += (s, e) => { if (modulos.Count > 0) ActivarModulo(0); };
    }

    // Agrega una pestaña al menú solo si la persona que ingresó tiene permiso; así cada quien ve únicamente lo que le
    // corresponde (el administrador ve todo).
    void Agregar(string titulo, UcBase modulo, params string[] roles)
    {
        if (Sesion.Rol != Roles.Admin && !roles.Contains(Sesion.Rol)) return;

        int indice = modulos.Count;
        var btn = new Button
        {
            Text = titulo,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Ui.TextoSuave,
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand,
            Padding = new Padding(10, 4, 10, 4),
            Margin = new Padding(2, 0, 2, 0)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += (s, e) => ActivarModulo(indice);

        navMenu.Controls.Add(btn);
        modulos.Add((btn, modulo));
    }

    // Cambia de pestaña: resalta el botón elegido, muestra su pantalla y le pide que actualice sus datos desde la
    // base.
    void ActivarModulo(int indice)
    {
        for (int i = 0; i < modulos.Count; i++)
        {
            bool activo = i == indice;
            modulos[i].Btn.BackColor = activo ? Color.FromArgb(216, 232, 229) : Color.Transparent;
            modulos[i].Btn.ForeColor = activo ? Ui.FondoOscuro : Ui.TextoSuave;
        }

        var seleccionado = modulos[indice].Modulo;
        seleccionado.Dock = DockStyle.Fill;
        contenedorModulo.Controls.Clear();
        contenedorModulo.Controls.Add(seleccionado);
        seleccionado.Cargar();
    }
}