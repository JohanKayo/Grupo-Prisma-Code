// ARCHIVO: FrmPrincipal.cs
// La ventana principal que se ve después de ingresar: arriba una barra con el logo, el menú de pestañas, el nombre de
// quien ingresó y el botón «Salir»;
// debajo, el espacio donde se muestra la pantalla de la pestaña elegida.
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
        // Ícono de la ventana (esquina superior izquierda y barra de tareas).
        Icon = Logo.IconoVentana ?? Icon;
        // La ventana se abre ocupando toda la pantalla, con un tamaño mínimo para que no se deforme.
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1050, 680);
        BackColor = Ui.FondoOscuro;

        // La barra superior (62 puntos de alto) donde van el logo, el menú, el nombre y «Salir».
        var barra = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = Color.FromArgb(20, 38, 35)
        };
        // Dibuja una línea fina en el borde inferior de la barra, como separador.
        barra.Paint += (s, e) =>
        {
            using var pen = new Pen(Ui.TarjetaBorde, 1);
            e.Graphics.DrawLine(pen, 0, barra.Height - 1, barra.Width, barra.Height - 1);
        };

        // Logo: el ícono de SISCOMI sobre un cuadrito blanco de esquinas redondeadas (44 × 44). Va sobre blanco porque
        // el ícono es verde oscuro y se perdería contra el fondo oscuro de la barra.
        // Queda centrado en vertical: (62 de alto de la barra − 44) ÷ 2 = 9 puntos arriba y abajo.
        var logo = new LogoTarjeta { Imagen = Logo.Icono, Size = new Size(44, 44), Location = new Point(18, 9), Radio = 10, Margen = 3 };

        // Nombre del sistema (línea grande) y, debajo, el nombre del comedor (línea pequeña).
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

        // Posición del menú de pestañas dentro de la barra.
        navMenu.Location = new Point(355, 13);

        // Botón «Salir», pegado al lado derecho de la barra.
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
        // Al pulsarlo se anota que se cerró sesión (CerroSesion = true) y se cierra la ventana; por eso Program.cs
        // vuelve a mostrar el ingreso.
        btnSalir.Click += (s, e) => { CerroSesion = true; Close(); };

        // Texto con el nombre y el rol de quien ingresó, a la derecha de la barra.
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

        // Se colocan dentro de la barra todos sus elementos.
        barra.Controls.Add(navMenu);
        barra.Controls.Add(lblMarca);
        barra.Controls.Add(lblSubmarca);
        barra.Controls.Add(logo);
        barra.Controls.Add(lblUsuario);
        barra.Controls.Add(btnSalir);

        // Aquí se define el menú. Cada línea dice qué pantalla se agrega y qué roles pueden verla;
        // Reportes y Usuarios quedan solo para el administrador.
        Agregar("Panel", new UcPanel(), Roles.Admin, Roles.Asis, Roles.Inv);
        Agregar("Niños", new UcNinos(), Roles.Asis);
        Agregar("Asistencia", new UcAsistencia(), Roles.Asis);
        Agregar("Pagos", new UcPagos(), Roles.Asis);
        Agregar("Donaciones", new UcDonaciones(), Roles.Inv);
        Agregar("Inventario", new UcInventario(), Roles.Inv);
        Agregar("Reportes", new UcReportes());
        Agregar("Usuarios", new UcUsuarios());

        // Se agregan a la ventana el espacio central (donde se muestran las pantallas) y la barra superior.
        Controls.Add(contenedorModulo);
        Controls.Add(barra);

        // Al abrirse la ventana se muestra automáticamente la primera pestaña.
        Shown += (s, e) => { if (modulos.Count > 0) ActivarModulo(0); };
    }

    // Agrega una pestaña al menú solo si la persona que ingresó tiene permiso; así cada quien ve únicamente lo que le
    // corresponde (el administrador ve todo).
    void Agregar(string titulo, UcBase modulo, params string[] roles)
    {
        if (Sesion.Rol != Roles.Admin && !roles.Contains(Sesion.Rol)) return;

        // El número de orden de esta pestaña (0, 1, 2…), que se usará al hacer clic en su botón.
        int indice = modulos.Count;
        // Se crea el botón del menú con el nombre de la pestaña.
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
        // Al hacer clic en el botón se muestra la pantalla de esa pestaña.
        btn.Click += (s, e) => ActivarModulo(indice);

        navMenu.Controls.Add(btn);
        // Se guarda la pareja botón–pantalla en la lista, para poder activarla después.
        modulos.Add((btn, modulo));
    }

    // Cambia de pestaña: resalta el botón elegido, muestra su pantalla y le pide que actualice sus datos desde la
    // base.
    void ActivarModulo(int indice)
    {
        // Recorre todos los botones del menú: el elegido se pinta claro y los demás quedan transparentes.
        for (int i = 0; i < modulos.Count; i++)
        {
            bool activo = i == indice;
            modulos[i].Btn.BackColor = activo ? Color.FromArgb(216, 232, 229) : Color.Transparent;
            modulos[i].Btn.ForeColor = activo ? Ui.FondoOscuro : Ui.TextoSuave;
        }

        // Se toma la pantalla de la pestaña elegida.
        var seleccionado = modulos[indice].Modulo;
        seleccionado.Dock = DockStyle.Fill;
        // Se retira la pantalla anterior del espacio central...
        contenedorModulo.Controls.Clear();
        // ...se coloca la nueva...
        contenedorModulo.Controls.Add(seleccionado);
        // ...y se le pide que traiga datos frescos de la base de datos.
        seleccionado.Cargar();
    }
}