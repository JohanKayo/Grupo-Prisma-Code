// ARCHIVO: Ui.cs
// Contiene lo visual que se repite en todas las pantallas: los colores, los botones, las tablas, los campos de
// formulario y los avisos.
// Al tenerlo en un solo lugar, para cambiar el aspecto del programa basta con editar este archivo.
using System.Drawing.Drawing2D;

namespace ComedorSantaAna;

/// <summary>Elemento para ComboBox / CheckedListBox: guarda un id y muestra un texto.</summary>
public class Item
{
    // Un «Item» sirve para las listas desplegables: muestra un texto amigable (Texto) pero guarda por debajo el número
    // de identificación (Id).
    // Así la persona ve «Panadería San José» y el programa trabaja con su número.
    public object Id;
    public string Texto;
    public Item(object id, string texto) { Id = id; Texto = texto; }
    // «ToString» le dice a la lista qué texto debe mostrar.
    public override string ToString() => Texto;
}

// Todas las pestañas del programa (Niños, Pagos, etc.) parten de esta base, para tener el mismo fondo y la misma forma
// de actualizarse.
/// <summary>Base de cada módulo (pestaña). Cargar() refresca los datos desde MySQL.</summary>
public class UcBase : UserControl
{
    public UcBase()
    {
        // Fondo oscuro con letras blancas, igual en todas las pestañas.
        BackColor = Ui.FondoOscuro;
        ForeColor = Color.White;
        // Evita parpadeos cuando Windows redibuja la pantalla.
        DoubleBuffered = true;
    }
    // «virtual» significa que cada pestaña puede reemplazar esta función por la suya. Aquí queda vacía a propósito:
    // cada pantalla define cómo traer sus propios datos de la base.
    public virtual void Cargar() { }
}

// Caja de herramientas visual: crea botones, tablas y campos con el mismo aspecto en todas las pantallas, para no
// repetir el diseño en cada una.
/// <summary>Ayudas para armar las pantallas en código con estética oscura moderna.</summary>
public static class Ui
{
    // Colores del programa, definidos una sola vez para que toda la aplicación luzca igual.
    // Cada color se define con tres números: cuánto rojo, verde y azul lleva (de 0 a 255).
    public static readonly Color Verde = Color.FromArgb(15, 90, 80);
    public static readonly Color FondoOscuro = Color.FromArgb(26, 46, 43);
    public static readonly Color TarjetaFondo = Color.FromArgb(35, 62, 58);
    public static readonly Color TarjetaBorde = Color.FromArgb(58, 96, 90);
    public static readonly Color TextoSuave = Color.FromArgb(182, 204, 200);
    public static readonly Color NaranjaAlerta = Color.FromArgb(217, 130, 43);
    public static readonly Color RojoAlerta = Color.FromArgb(196, 69, 54);

    // Tres tipos de avisos en ventanita: informar, advertir un problema y pedir confirmación (Sí / No).
    public static void Info(string m) =>
        // Muestra la ventanita con el mensaje, un botón «Aceptar» y el ícono de información.
        MessageBox.Show(m, "Comedor Santa Ana", MessageBoxButtons.OK, MessageBoxIcon.Information);
    public static void Error(string m) =>
        // Igual, pero con el ícono de advertencia (triángulo amarillo): se usa para errores y avisos de datos
        // incorrectos.
        MessageBox.Show(m, "Comedor Santa Ana", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    public static bool Confirmar(string m) =>
        // Muestra los botones «Sí» y «No»; el resultado es verdadero solo si la persona eligió «Sí».
        MessageBox.Show(m, "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    // Ejecuta una acción y, si algo falla (por ejemplo MySQL apagado), muestra el motivo en un aviso en lugar de
    // cerrar el programa.
    public static void Seguro(Action accion)
    {
        // Intenta hacer lo que se pidió.
        try { accion(); }
        // Si falla (por ejemplo, porque MySQL está apagado), en lugar de cerrarse el programa se muestra el motivo en
        // un aviso.
        catch (Exception ex) { Error(ex.Message); }
    }

    // Crea el título grande que aparece arriba de cada pantalla.
    public static Label Titulo(string texto) => new Label
    {
        Text = texto,
        // Se pega a la parte superior de la pantalla y ocupa todo el ancho.
        Dock = DockStyle.Top,
        Height = 52,
        Font = new Font("Segoe UI", 18, FontStyle.Bold),
        ForeColor = Color.White,
        Padding = new Padding(24, 10, 0, 4)
    };

    // Crea un botón con el estilo del programa. Al hacer clic ejecuta la acción indicada, ya protegida contra errores.
    public static Button Btn(string texto, Action alHacerClic)
    {
        var b = new Button
        {
            Text = texto,
            AutoSize = true,
            BackColor = Color.FromArgb(22, 122, 108),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            // El cursor se convierte en una manita al pasar sobre el botón.
            Cursor = Cursors.Hand,
            Padding = new Padding(12, 5, 12, 5),
            Margin = new Padding(0)
        };
        b.FlatAppearance.BorderColor = TarjetaBorde;
        // Al hacer clic se ejecuta la acción dentro de «Seguro»: cualquier error aparece como aviso y no cierra el
        // programa.
        b.Click += (s, e) => Seguro(alHacerClic);
        return b;
    }

    // Crea una lista desplegable donde solo se puede elegir una opción (no escribir).
    public static ComboBox Combo() => new ComboBox
    {
        // Solo se puede elegir una opción de la lista, no escribir otra.
        DropDownStyle = ComboBoxStyle.DropDownList,
        BackColor = TarjetaFondo,
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat
    };

    // Crea un selector de fecha. Por defecto no deja elegir días futuros.
    public static DateTimePicker Fecha(bool soloPasado = true)
    {
        var d = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 125 };
        // Impide elegir fechas futuras: el tope es el último segundo de hoy.
        if (soloPasado) d.MaxDate = DateTime.Today.AddDays(1).AddSeconds(-1);
        return d;
    }

    // Crea la tabla donde se muestran las listas: solo de lectura, se elige una fila completa y lleva los colores del
    // programa.
    public static DataGridView Grid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            // Solo lectura: la persona no puede escribir dentro de la tabla.
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            // Al hacer clic se selecciona la fila completa, y solo una a la vez.
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            // Las columnas se reparten solas todo el ancho disponible.
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            BackgroundColor = TarjetaFondo,
            BorderStyle = BorderStyle.None,
            GridColor = Color.FromArgb(48, 82, 77),
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            EnableHeadersVisualStyles = false,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeight = 42,
            RowTemplate = { Height = 42 }
        };

        // Aspecto de los encabezados de la tabla (colores y letra).
        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(22, 40, 37),
            ForeColor = TextoSuave,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Padding = new Padding(12, 0, 12, 0)
        };

        // Aspecto de las celdas normales (colores, letra y color de la fila seleccionada).
        g.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = TarjetaFondo,
            ForeColor = Color.White,
            SelectionBackColor = Color.FromArgb(46, 82, 77),
            SelectionForeColor = Color.White,
            Font = new Font("Segoe UI", 10.5f),
            Padding = new Padding(12, 0, 12, 0)
        };

        return g;
    }

    // Arma un campo de formulario: una etiqueta pequeña con la caja de escritura debajo.
    public static Control Campo(string etiqueta, Control c, int ancho = 150)
    {
        var p = new FlowLayoutPanel
        {
            // Los elementos se apilan hacia abajo: primero la etiqueta y luego la caja.
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(4, 0, 10, 8)
        };
        p.Controls.Add(new Label
        {
            // Si no hay etiqueta (como en los botones) se deja un espacio, para que todo quede alineado con los demás
            // campos.
            Text = etiqueta.Length == 0 ? " " : etiqueta,
            AutoSize = true,
            ForeColor = TextoSuave,
            Font = new Font("Segoe UI", 9f)
        });
        // Se ajusta el ancho de la caja, salvo que sea un botón (los botones se ajustan solos a su texto).
        if (ancho > 0 && c is not Button) c.Width = ancho;
        // Si el control es una caja de texto, se le aplican los colores oscuros del programa.
        if (c is TextBox tb)
        {
            tb.BackColor = TarjetaFondo;
            tb.ForeColor = Color.White;
            tb.BorderStyle = BorderStyle.FixedSingle;
        }
        c.Margin = new Padding(0);
        p.Controls.Add(c);
        return p;
    }

    // Agrupa varios campos o botones en una fila; si no caben, pasan a la línea de abajo.
    public static FlowLayoutPanel Fila(params Control[] controles)
    {
        var f = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            // Si los elementos no caben en una línea, los que sobran bajan a la siguiente.
            WrapContents = true,
            Padding = new Padding(20, 6, 20, 6)
        };
        f.Controls.AddRange(controles);
        return f;
    }

    // Abre una ventanita emergente con los campos pedidos y los botones Guardar / Cancelar. Devuelve «verdadero» si se
    // pulsó Guardar.
    public static bool Formulario(string titulo, params (string, Control)[] campos)
    {
        var f = new Form
        {
            Text = titulo,
            StartPosition = FormStartPosition.CenterScreen,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = FondoOscuro,
            ForeColor = Color.White,
            // La altura de la ventanita crece según la cantidad de campos que tenga.
            ClientSize = new Size(360, 56 + campos.Length * 54)
        };
        int y = 12;
        // Por cada campo se coloca su etiqueta y, debajo, su caja; cada campo ocupa 54 puntos de alto.
        foreach (var (etiqueta, control) in campos)
        {
            f.Controls.Add(new Label { Text = etiqueta, Left = 12, Top = y, AutoSize = true, ForeColor = TextoSuave });
            control.Left = 12; control.Top = y + 20; control.Width = 336;
            if (control is TextBox tb) { tb.BackColor = TarjetaFondo; tb.ForeColor = Color.White; }
            f.Controls.Add(control);
            y += 54;
        }
        // Se crean los botones «Guardar» y «Cancelar».
        var ok = new Button { Text = "Guardar", DialogResult = DialogResult.OK, Left = 172, Top = y, Width = 84, BackColor = Color.FromArgb(22, 122, 108), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var no = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 264, Top = y, Width = 84, BackColor = TarjetaFondo, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        f.Controls.Add(ok); f.Controls.Add(no);
        // La tecla Enter equivale a «Guardar» y la tecla Esc, a «Cancelar».
        f.AcceptButton = ok; f.CancelButton = no;
        // Se muestra la ventanita y se espera; devuelve verdadero si se pulsó «Guardar».
        return f.ShowDialog() == DialogResult.OK;
    }

    // Dibuja el contorno de un rectángulo con esquinas redondeadas (se usa en las tarjetas del panel).
    public static GraphicsPath RutaRedondeada(Rectangle r, int radio)
    {
        var path = new GraphicsPath();
        int d = radio * 2;
        // Cada «arco» dibuja una esquina redondeada. Son cuatro, una por esquina, y se unen con líneas rectas.
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        // Cierra la figura uniendo el final del trazo con el inicio.
        path.CloseFigure();
        return path;
    }
}