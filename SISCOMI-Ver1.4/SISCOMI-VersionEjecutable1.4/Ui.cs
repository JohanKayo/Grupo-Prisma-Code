// ARCHIVO: Ui.cs
// Contiene lo visual que se repite en todas las pantallas: los colores, los botones, las tablas, los campos de
// formulario y los avisos.
// Al tenerlo en un solo lugar, para cambiar el aspecto del programa basta con editar este archivo.
using System.Data;
using System.Drawing.Drawing2D;

namespace ComedorSantaAna;

/// <summary>Elemento para ComboBox / CheckedListBox: guarda un id y muestra un texto.</summary>
public class Item
{
    // Un «Item» sirve para las listas desplegables: muestra un texto amigable (Texto) pero guarda por debajo el
    // número de identificación (Id).
    public object Id;
    public string Texto;
    public Item(object id, string texto) { Id = id; Texto = texto; }
    // «ToString» le dice a la lista qué texto debe mostrar.
    public override string ToString() => Texto;
}

/// <summary>Base de cada módulo (pestaña). Cargar() refresca los datos desde MySQL.</summary>
public class UcBase : UserControl
{
    public UcBase()
    {
        BackColor = Ui.FondoOscuro;
        ForeColor = Color.White;
        DoubleBuffered = true;
    }
    // «virtual» significa que cada pestaña puede reemplazar esta función por la suya. Aquí queda vacía a propósito:
    // cada pantalla define cómo traer sus propios datos de la base.
    public virtual void Cargar() { }
}

/// <summary>Ayudas para armar las pantallas en código con estética oscura moderna.</summary>
public static class Ui
{
    // Colores del programa, definidos una sola vez para que toda la aplicación luzca igual.
    public static readonly Color Verde = Color.FromArgb(15, 90, 80);
    public static readonly Color FondoOscuro = Color.FromArgb(26, 46, 43);
    public static readonly Color TarjetaFondo = Color.FromArgb(35, 62, 58);
    public static readonly Color TarjetaBorde = Color.FromArgb(58, 96, 90);
    public static readonly Color TextoSuave = Color.FromArgb(182, 204, 200);
    public static readonly Color NaranjaAlerta = Color.FromArgb(217, 130, 43);
    public static readonly Color RojoAlerta = Color.FromArgb(196, 69, 54);
    // Tonos OSCUROS para pintar filas según su estado (la letra de las tablas es blanca y debe leerse).
    public static readonly Color FilaPendiente = Color.FromArgb(104, 80, 26);  // ámbar oscuro: algo por cobrar o por vencer
    public static readonly Color FilaPagado = Color.FromArgb(31, 88, 64);      // verde oscuro: ya está pagado
    public static readonly Color FilaAlerta = Color.FromArgb(122, 48, 42);     // rojo oscuro: vencido o vence hoy

    // Tres tipos de avisos en ventanita: informar, advertir un problema y pedir confirmación (Sí / No).
    public static void Info(string m) =>
        // Muestra la ventanita con el mensaje, un botón «Aceptar» y el ícono de información.
        MessageBox.Show(m, "SISCOMI · Comedor Santa Ana", MessageBoxButtons.OK, MessageBoxIcon.Information);
    public static void Error(string m) =>
        // Igual, pero con el ícono de advertencia (triángulo amarillo): se usa para errores y avisos de datos
        // incorrectos.
        MessageBox.Show(m, "SISCOMI · Comedor Santa Ana", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    public static bool Confirmar(string m) =>
        // Muestra los botones «Sí» y «No»; el resultado es verdadero solo si la persona eligió «Sí».
        MessageBox.Show(m, "SISCOMI · Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    // Ejecuta una acción y, si algo falla (por ejemplo MySQL apagado), muestra el motivo en un aviso en lugar de
    // cerrar el programa.
    public static void Seguro(Action accion)
    {
        try { accion(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    // Crea el título grande que aparece arriba de cada pantalla.
    public static Label Titulo(string texto) => new Label
    {
        Text = texto,
        Dock = DockStyle.Top,
        Height = 52,
        Font = new Font("Segoe UI", 18, FontStyle.Bold),
        ForeColor = Color.White,
        Padding = new Padding(24, 10, 0, 4)
    };

    // Crea un botón con el estilo del programa. Al hacer clic ejecuta la acción indicada, ya protegida contra
    // errores.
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
            Cursor = Cursors.Hand,
            Padding = new Padding(12, 5, 12, 5),
            Margin = new Padding(0)
        };
        b.FlatAppearance.BorderColor = TarjetaBorde;
        b.Click += (s, e) => Seguro(alHacerClic);
        return b;
    }

    // Crea una lista desplegable donde solo se puede elegir una opción (no escribir).
    public static ComboBox Combo() => new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        BackColor = TarjetaFondo,
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat
    };

    // Crea un selector de fecha. Por defecto no deja elegir días futuros.
    public static DateTimePicker Fecha(bool soloPasado = true)
    {
        var d = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 125 };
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
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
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

        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(22, 40, 37),
            ForeColor = TextoSuave,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Padding = new Padding(12, 0, 12, 0)
        };

        g.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = TarjetaFondo,
            ForeColor = Color.White,
            SelectionBackColor = Color.FromArgb(46, 82, 77),
            SelectionForeColor = Color.White,
            Font = new Font("Segoe UI", 10.5f),
            Padding = new Padding(12, 0, 12, 0)
        };

        g.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(40, 70, 66)
        };

        return g;
    }

    // Arma un campo de formulario: una etiqueta pequeña con la caja de escritura debajo.
    public static Control Campo(string etiqueta, Control c, int ancho = 150)
    {
        var p = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(4, 0, 10, 8)
        };
        p.Controls.Add(new Label
        {
            Text = etiqueta.Length == 0 ? " " : etiqueta,
            AutoSize = true,
            ForeColor = TextoSuave,
            Font = new Font("Segoe UI", 9f)
        });
        if (ancho > 0 && c is not Button) c.Width = ancho;
        if (c is TextBox tb)
        {
            tb.BackColor = TarjetaFondo;
            tb.ForeColor = Color.White;
            tb.BorderStyle = BorderStyle.FixedSingle;
        }
        if (c is NumericUpDown nud)
        {
            nud.BackColor = TarjetaFondo;
            nud.ForeColor = Color.White;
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
            WrapContents = true,
            Padding = new Padding(20, 6, 20, 6)
        };
        f.Controls.AddRange(controles);
        return f;
    }

    // Abre una ventanita emergente con los campos pedidos y los botones Guardar / Cancelar. Devuelve «verdadero» si
    // se pulsó Guardar.
    public static bool Formulario(string titulo, params (string, Control)[] campos) =>
        Formulario(titulo, (Func<string>)null, campos);

    // Igual que la anterior, pero con una «revisión» opcional: al pulsar «Guardar» se ejecuta la función «validar».
    // Si devuelve un mensaje, se muestra y la ventanita SIGUE ABIERTA (la persona corrige sin volver a escribir
    // todo); si devuelve null, se cierra y se guarda.
    public static bool Formulario(string titulo, Func<string> validar, params (string, Control)[] campos)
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
            ClientSize = new Size(360, 56 + campos.Length * 54)
        };
        int y = 12;
        foreach (var (etiqueta, control) in campos)
        {
            f.Controls.Add(new Label { Text = etiqueta, Left = 12, Top = y, AutoSize = true, ForeColor = TextoSuave });
            control.Left = 12; control.Top = y + 20; control.Width = 336;
            if (control is TextBox tb) { tb.BackColor = TarjetaFondo; tb.ForeColor = Color.White; }
            f.Controls.Add(control);
            y += 54;
        }
        var ok = new Button { Text = "Guardar", DialogResult = DialogResult.OK, Left = 172, Top = y, Width = 84, BackColor = Color.FromArgb(22, 122, 108), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var no = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 264, Top = y, Width = 84, BackColor = TarjetaFondo, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        f.Controls.Add(ok); f.Controls.Add(no);
        f.AcceptButton = ok; f.CancelButton = no;
        if (validar != null)
            f.FormClosing += (s, e) =>
            {
                if (f.DialogResult != DialogResult.OK) return;
                string motivo = validar();
                if (motivo == null) return;
                Error(motivo);
                e.Cancel = true;
                f.DialogResult = DialogResult.None;
            };
        return f.ShowDialog() == DialogResult.OK;
    }

    // En una lista desplegable, deja elegido el elemento cuyo número (Id) coincide. Sirve, por ejemplo, para que el
    // donante recién creado quede ya seleccionado.
    public static void Seleccionar(ComboBox combo, long id)
    {
        foreach (object o in combo.Items)
            if (o is Item it && Convert.ToInt64(it.Id) == id)
            {
                combo.SelectedItem = o;
                return;
            }
    }

    // Cuando una tabla se vuelve a llenar, WinForms olvida qué fila estaba marcada y la lista salta al inicio. Esta
    // ayuda busca otra vez la fila con ese número (id), la marca y deja la lista en la misma posición de antes.
    public static void Reseleccionar(DataGridView g, string columnaId, int id, string columnaVisible, int primeraFila)
    {
        if (id < 0 || !g.Columns.Contains(columnaVisible)) return;
        for (int i = 0; i < g.Rows.Count; i++)
        {
            if (g.Rows[i].DataBoundItem is not DataRowView fila || Convert.ToInt32(fila[columnaId]) != id) continue;
            try { if (primeraFila >= 0 && primeraFila < g.Rows.Count) g.FirstDisplayedScrollingRowIndex = primeraFila; }
            catch (InvalidOperationException) { }
            g.CurrentCell = g.Rows[i].Cells[columnaVisible];
            return;
        }
    }

    // Dibuja el contorno de un rectángulo con esquinas redondeadas (se usa en las tarjetas del panel).
    public static GraphicsPath RutaRedondeada(Rectangle r, int radio)
    {
        var path = new GraphicsPath();
        int d = radio * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}