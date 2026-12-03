using System.Drawing.Drawing2D;

namespace ComedorSantaAna;

/// <summary>Elemento para ComboBox / CheckedListBox: guarda un id y muestra un texto.</summary>
public class Item
{
    public object Id;
    public string Texto;
    public Item(object id, string texto) { Id = id; Texto = texto; }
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
    public virtual void Cargar() { }
}

/// <summary>Ayudas para armar las pantallas en código con estética oscura moderna.</summary>
public static class Ui
{
    public static readonly Color Verde = Color.FromArgb(15, 90, 80);
    public static readonly Color FondoOscuro = Color.FromArgb(26, 46, 43);
    public static readonly Color TarjetaFondo = Color.FromArgb(35, 62, 58);
    public static readonly Color TarjetaBorde = Color.FromArgb(58, 96, 90);
    public static readonly Color TextoSuave = Color.FromArgb(182, 204, 200);
    public static readonly Color NaranjaAlerta = Color.FromArgb(217, 130, 43);
    public static readonly Color RojoAlerta = Color.FromArgb(196, 69, 54);

    public static void Info(string m) =>
        MessageBox.Show(m, "Comedor Santa Ana", MessageBoxButtons.OK, MessageBoxIcon.Information);
    public static void Error(string m) =>
        MessageBox.Show(m, "Comedor Santa Ana", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    public static bool Confirmar(string m) =>
        MessageBox.Show(m, "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public static void Seguro(Action accion)
    {
        try { accion(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    public static Label Titulo(string texto) => new Label
    {
        Text = texto,
        Dock = DockStyle.Top,
        Height = 52,
        Font = new Font("Segoe UI", 18, FontStyle.Bold),
        ForeColor = Color.White,
        Padding = new Padding(24, 10, 0, 4)
    };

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

    public static ComboBox Combo() => new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        BackColor = TarjetaFondo,
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat
    };

    public static DateTimePicker Fecha(bool soloPasado = true)
    {
        var d = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 125 };
        if (soloPasado) d.MaxDate = DateTime.Today.AddDays(1).AddSeconds(-1);
        return d;
    }

    public static DataGridView Grid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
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

        return g;
    }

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
        c.Margin = new Padding(0);
        p.Controls.Add(c);
        return p;
    }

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
        return f.ShowDialog() == DialogResult.OK;
    }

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