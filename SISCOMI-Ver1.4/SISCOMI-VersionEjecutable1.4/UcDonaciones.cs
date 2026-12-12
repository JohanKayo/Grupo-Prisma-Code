// ARCHIVO: UcDonaciones.cs
// La pestaña «Donaciones»: se elige quién dona, se arma una lista con los productos que llegan (cantidad y
// vencimiento) y se guarda todo junto.
// También permite crear donantes y productos nuevos, y muestra las últimas donaciones recibidas.
using System.ComponentModel;
using System.Data;
using MySql.Data.MySqlClient;

namespace ComedorSantaAna;

// Representa una línea de la donación: un producto, su cantidad y, si tiene, su fecha de vencimiento.
public class Linea
{
    // Los datos de cada línea: número interno del producto, su nombre, la cantidad y su fecha de vencimiento (puede
    // no tener: el signo «?» indica «opcional»).
    public int IdProducto { get; set; }
    public string Producto { get; set; }
    public decimal Cantidad { get; set; }
    public DateTime? Vence { get; set; }
}

// Pantalla para registrar los productos que llegan como donación: se arma una lista y luego se guarda todo junto.
public class UcDonaciones : UcBase
{
    readonly ComboBox cmbDonante = Ui.Combo();
    readonly ComboBox cmbProducto = Ui.Combo();
    readonly DateTimePicker dtpIngreso = Ui.Fecha();
    // Selector de fecha con una casilla: la fecha solo vale si la casilla está marcada.
    readonly DateTimePicker dtpVence = new DateTimePicker { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Width = 120 };
    readonly TextBox txtObs = new TextBox();
    readonly NumericUpDown nudCantidad = new NumericUpDown { DecimalPlaces = 2, Minimum = 0, Maximum = 100000 };
    // «lineas» es la lista provisional de productos de la donación actual, antes de guardarla.
    readonly BindingList<Linea> lineas = new BindingList<Linea>();
    readonly DataGridView gridLineas = Ui.Grid();
    readonly DataGridView gridHistorial = Ui.Grid();
    // Recuerda qué productos son perecederos, es decir, los que exigen fecha de vencimiento.
    readonly Dictionary<int, bool> perecedero = new Dictionary<int, bool>();

    // Esta parte arma la pantalla: datos del donante arriba, producto y cantidad en el medio, la lista provisional y
    // el historial.
    public UcDonaciones()
    {
        dtpIngreso.Value = DateTime.Today;
        dtpVence.Checked = false;
        txtObs.MaxLength = 150;

        gridLineas.Dock = DockStyle.Top;
        gridLineas.Height = 150;
        gridLineas.DataSource = lineas;
        gridLineas.DataBindingComplete += (s, e) =>
        {
            if (gridLineas.Columns.Contains("IdProducto")) gridLineas.Columns["IdProducto"].Visible = false;
            if (gridLineas.Columns.Contains("Vence")) gridLineas.Columns["Vence"].DefaultCellStyle.Format = "dd/MM/yyyy";
        };

        Controls.Add(gridHistorial);
        Controls.Add(new Label
        {
            Text = "Últimas donaciones", Dock = DockStyle.Top, Height = 28,
            Font = new Font("Segoe UI", 11, FontStyle.Bold), Padding = new Padding(10, 4, 0, 0)
        });
        Controls.Add(Ui.Fila(Ui.Campo("", Ui.Btn("Guardar donación", GuardarDonacion))));
        Controls.Add(gridLineas);
        Controls.Add(Ui.Fila(
            Ui.Campo("Producto", cmbProducto, 260),
            Ui.Campo("", Ui.Btn("+ Nuevo producto", NuevoProducto)),
            Ui.Campo("Cantidad", nudCantidad, 90),
            Ui.Campo("Vencimiento (marca la casilla)", dtpVence, 160),
            Ui.Campo("", Ui.Btn("Agregar a la donación", AgregarLinea)),
            Ui.Campo("", Ui.Btn("Quitar línea", QuitarLinea))));
        Controls.Add(Ui.Fila(
            Ui.Campo("Donante", cmbDonante, 260),
            Ui.Campo("", Ui.Btn("+ Nuevo donante", NuevoDonante)),
            Ui.Campo("Fecha de ingreso", dtpIngreso, 120),
            Ui.Campo("Observación", txtObs, 260)));
        Controls.Add(Ui.Titulo("Donaciones"));
    }

    // Llena las listas de donantes y productos desde la base y muestra las últimas 100 donaciones.
    public override void Cargar() => Ui.Seguro(() =>
    {
        cmbDonante.Items.Clear();
        foreach (DataRow r in Db.Tabla("SELECT id_donante, nombre FROM donante ORDER BY nombre").Rows)
            cmbDonante.Items.Add(new Item(Convert.ToInt32(r["id_donante"]), r["nombre"].ToString()));
        if (cmbDonante.Items.Count > 0) cmbDonante.SelectedIndex = 0;

        cmbProducto.Items.Clear();
        perecedero.Clear();
        foreach (DataRow r in Db.Tabla(
            @"SELECT p.id_producto, p.nombre, p.perecedero, u.abreviatura
              FROM producto p JOIN unidad_medida u ON u.id_unidad = p.id_unidad ORDER BY p.nombre").Rows)
        {
            int id = Convert.ToInt32(r["id_producto"]);
            perecedero[id] = Convert.ToBoolean(r["perecedero"]);
            cmbProducto.Items.Add(new Item(id, r["nombre"] + " (" + r["abreviatura"] + ")"));
        }
        if (cmbProducto.Items.Count > 0) cmbProducto.SelectedIndex = 0;

        gridHistorial.DataSource = Db.Tabla(
            @"SELECT DATE_FORMAT(d.fecha_ingreso, '%d/%m/%Y') AS Fecha, dn.nombre AS Donante, p.nombre AS Producto,
                     dd.cantidad AS Cantidad, u.abreviatura AS Unidad,
                     DATE_FORMAT(dd.fecha_vencimiento, '%d/%m/%Y') AS Vence,
                     CONCAT(us.nombres, ' ', us.apellidos) AS Recibio
              FROM donacion d
              JOIN donante dn ON dn.id_donante = d.id_donante
              JOIN usuario us ON us.id_usuario = d.id_usuario
              JOIN detalle_donacion dd ON dd.id_donacion = d.id_donacion
              JOIN producto p ON p.id_producto = dd.id_producto
              JOIN unidad_medida u ON u.id_unidad = p.id_unidad
              ORDER BY d.fecha_ingreso DESC, d.id_donacion DESC, dd.id_detalle LIMIT 100");
    });

    // Botón «Agregar a la donación»: revisa producto y cantidad, exige fecha de vencimiento si el producto es
    // perecedero y lo suma a la lista provisional.
    void AgregarLinea()
    {
        if (cmbProducto.SelectedItem is not Item producto) { Ui.Error("Elige un producto."); return; }
        if (nudCantidad.Value <= 0) { Ui.Error("La cantidad debe ser mayor a 0."); return; }
        if (perecedero[(int)producto.Id] && !dtpVence.Checked)
        {
            Ui.Error("Es un producto perecedero: marca la casilla y elige la fecha de vencimiento (RN6).");
            return;
        }
        if (dtpVence.Checked && dtpVence.Value.Date < dtpIngreso.Value.Date &&
            !Ui.Confirmar("La fecha de vencimiento es anterior a la fecha de ingreso (el producto llegaría vencido). ¿Agregarlo de todos modos?"))
            return;

        lineas.Add(new Linea
        {
            IdProducto = (int)producto.Id,
            Producto = producto.Texto,
            Cantidad = nudCantidad.Value,
            Vence = dtpVence.Checked ? dtpVence.Value.Date : (DateTime?)null
        });
        nudCantidad.Value = 0;
        dtpVence.Checked = false;
    }

    // Quita de la lista provisional la línea seleccionada.
    void QuitarLinea()
    {
        if (gridLineas.CurrentRow != null) lineas.RemoveAt(gridLineas.CurrentRow.Index);
    }

    // Botón «Guardar donación»: guarda la donación con todos sus productos a la vez. Si algo falla, no queda nada a
    // medias.
    void GuardarDonacion()
    {
        if (cmbDonante.SelectedItem is not Item donante) { Ui.Error("Elige el donante."); return; }
        if (lineas.Count == 0) { Ui.Error("Agrega al menos un producto a la donación."); return; }

        using var cn = Db.Abrir();
        using var tx = cn.BeginTransaction();
        try
        {
            long idDonacion = Db.Ejecutar(cn, tx,
                "INSERT INTO donacion (id_donante, id_usuario, fecha_ingreso, observacion) VALUES (@d, @u, @f, @o)",
                ("@d", donante.Id), ("@u", Sesion.Id), ("@f", dtpIngreso.Value.Date),
                ("@o", txtObs.Text.Trim() == "" ? null : txtObs.Text.Trim()));

            foreach (var l in lineas)
                Db.Ejecutar(cn, tx,
                    "INSERT INTO detalle_donacion (id_donacion, id_producto, cantidad, fecha_vencimiento) VALUES (@i, @p, @c, @v)",
                    ("@i", idDonacion), ("@p", l.IdProducto), ("@c", l.Cantidad), ("@v", l.Vence));

            tx.Commit();
        }
        catch
        {
            try { tx.Rollback(); } catch { }
            throw;
        }

        lineas.Clear();
        txtObs.Clear();
        Ui.Info("Donación registrada. Los productos ya están en el inventario.");
        Cargar();
    }

    // Botón «+ Nuevo donante»: abre una ventanita para agregar un donante nuevo a la lista.
    void NuevoDonante()
    {
        var nombre = new TextBox { MaxLength = 80 };
        var tipo = Ui.Combo();
        tipo.Items.AddRange(new object[] { "empresa", "comercio", "parroquia", "asociacion", "persona" });
        tipo.SelectedIndex = 0;
        var telefono = new TextBox { MaxLength = 15 };

        if (!Ui.Formulario("Nuevo donante",
                () =>
                {
                    if (nombre.Text.Trim().Length < 2) return "El nombre del donante es obligatorio (mínimo 2 caracteres).";
                    if (telefono.Text.Trim() != "" && !System.Text.RegularExpressions.Regex.IsMatch(telefono.Text.Trim(), @"^[0-9+() -]{6,15}$"))
                        return "El teléfono solo admite números, espacios y los signos + ( ) - (entre 6 y 15 caracteres).";
                    return null;
                },
                ("Nombre", nombre), ("Tipo", tipo), ("Teléfono", telefono))) return;

        long idNuevo;
        try
        {
            idNuevo = Db.Ejecutar("INSERT INTO donante (nombre, tipo, telefono) VALUES (@n, @t, @tel)",
                ("@n", nombre.Text.Trim()), ("@t", tipo.Text), ("@tel", telefono.Text.Trim() == "" ? null : telefono.Text.Trim()));
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            Ui.Error("Ya existe un donante con ese nombre.");
            return;
        }
        Cargar();
        Ui.Seleccionar(cmbDonante, idNuevo);
    }

    // Botón «+ Nuevo producto»: abre una ventanita para agregar un producto nuevo; avisa si ya existe uno con ese
    // nombre.
    void NuevoProducto()
    {
        var nombre = new TextBox { MaxLength = 80 };
        var categoria = Ui.Combo();
        foreach (DataRow r in Db.Tabla("SELECT id_categoria, nombre FROM categoria ORDER BY nombre").Rows)
            categoria.Items.Add(new Item(Convert.ToInt32(r["id_categoria"]), r["nombre"].ToString()));
        var unidad = Ui.Combo();
        foreach (DataRow r in Db.Tabla("SELECT id_unidad, nombre, abreviatura FROM unidad_medida ORDER BY nombre").Rows)
            unidad.Items.Add(new Item(Convert.ToInt32(r["id_unidad"]), r["nombre"] + " (" + r["abreviatura"] + ")"));
        if (categoria.Items.Count > 0) categoria.SelectedIndex = 0;
        if (unidad.Items.Count > 0) unidad.SelectedIndex = 0;
        var esPerecedero = new CheckBox { Text = "Es perecedero" };

        if (!Ui.Formulario("Nuevo producto",
                () =>
                {
                    if (nombre.Text.Trim().Length < 2) return "El nombre del producto es obligatorio (mínimo 2 caracteres).";
                    if (categoria.SelectedItem == null) return "No hay categorías en la base de datos.";
                    if (unidad.SelectedItem == null) return "No hay unidades de medida en la base de datos.";
                    return null;
                },
                ("Nombre", nombre), ("Categoría", categoria), ("Unidad", unidad), ("", esPerecedero))) return;

        long idNuevo;
        try
        {
            idNuevo = Db.Ejecutar("INSERT INTO producto (id_categoria, id_unidad, nombre, perecedero) VALUES (@c, @u, @n, @p)",
                ("@c", ((Item)categoria.SelectedItem).Id), ("@u", ((Item)unidad.SelectedItem).Id),
                ("@n", nombre.Text.Trim()), ("@p", esPerecedero.Checked ? 1 : 0));
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            Ui.Error("Ya existe un producto con ese nombre.");
            return;
        }
        Cargar();
        Ui.Seleccionar(cmbProducto, idNuevo);
    }
}
