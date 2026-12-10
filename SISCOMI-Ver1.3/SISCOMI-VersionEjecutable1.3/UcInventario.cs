// ARCHIVO: UcInventario.cs
// La pestaña «Inventario»: arriba un formulario para registrar salidas de producto; en el medio, cuánto hay de cada
// lote de producto donado
// y abajo, las últimas salidas. Una salida puede ser por consumo (se usó), vencido (se botó) o merma (pérdida o daño).
using System.Data;

namespace ComedorSantaAna;

// Pantalla para ver cuánto hay de cada producto donado (por lote) y registrar lo que sale: consumo, vencido o merma.
public class UcInventario : UcBase
{
    // Elementos de la pantalla: lote, cantidad, motivo y fecha de la salida, más las dos tablas.
    readonly ComboBox cmbLote = Ui.Combo();
    // Caja numérica con dos decimales, de 0 a 100 000.
    readonly NumericUpDown nudCantidad = new NumericUpDown { DecimalPlaces = 2, Minimum = 0, Maximum = 100000 };
    readonly ComboBox cmbMotivo = Ui.Combo();
    readonly DateTimePicker dtpFecha = Ui.Fecha();
    readonly DataGridView gridExistencias = Ui.Grid();
    readonly DataGridView gridSalidas = Ui.Grid();

    // Esta parte arma la pantalla: arriba el formulario de salida, en el medio las existencias y abajo las últimas
    // salidas.
    public UcInventario()
    {
        // Motivos posibles: consumo (se usó en las comidas), vencido (se descartó por vencimiento) y merma (pérdida o
        // daño).
        cmbMotivo.Items.AddRange(new object[] { "consumo", "vencido", "merma" });
        cmbMotivo.SelectedIndex = 0;
        dtpFecha.Value = DateTime.Today;

        // Colores según el estado (RN7: los vencidos se ven en rojo)
        gridExistencias.DataBindingComplete += (s, e) =>
        {
            if (!gridExistencias.Columns.Contains("Estado")) return;
            foreach (DataGridViewRow fila in gridExistencias.Rows)
            {
                // Recorre cada lote y le da color: gris si ya no queda nada; rojo claro si venció o vence hoy;
                // amarillo si vence en 7 días o menos.
                string estado = fila.Cells["Estado"].Value?.ToString();
                decimal disponible = Convert.ToDecimal(fila.Cells["Disponible"].Value);
                if (disponible <= 0) fila.DefaultCellStyle.ForeColor = Color.Gray;
                else if (estado == "Vencido" || estado == "Vence hoy") fila.DefaultCellStyle.BackColor = Color.FromArgb(250, 219, 216);
                else if (estado == "Próximo a vencer") fila.DefaultCellStyle.BackColor = Color.FromArgb(253, 236, 200);
            }
        };

        // Reparte el espacio: 60 % para existencias y 40 % para las últimas salidas.
        var tabla = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1 };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tabla.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        tabla.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        tabla.Controls.Add(new Label { Text = "Existencias por lote", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10, FontStyle.Bold), Padding = new Padding(10, 4, 0, 0) }, 0, 0);
        tabla.Controls.Add(gridExistencias, 0, 1);
        tabla.Controls.Add(new Label { Text = "Últimas salidas", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10, FontStyle.Bold), Padding = new Padding(10, 4, 0, 0) }, 0, 2);
        tabla.Controls.Add(gridSalidas, 0, 3);

        // Se acomodan en la pantalla la tabla doble, el formulario de salida y el título.
        Controls.Add(tabla);
        Controls.Add(Ui.Fila(
            Ui.Campo("Lote", cmbLote, 330),
            Ui.Campo("Cantidad", nudCantidad, 90),
            Ui.Campo("Motivo", cmbMotivo, 100),
            Ui.Campo("Fecha", dtpFecha, 120),
            Ui.Campo("", Ui.Btn("Registrar salida", RegistrarSalida))));
        Controls.Add(Ui.Titulo("Inventario"));
    }

    // Trae las existencias de cada lote, llena la lista de lotes con producto disponible y muestra las últimas 100
    // salidas.
    public override void Cargar() => Ui.Seguro(() =>
    {
        // ── SOLUCIÓN MATEMÁTICA DE LAS EXISTENCIAS ────────────────────────────────────────────────────────────────
        // Para cada lote:   Disponible = Recibido − Salidas      con  Salidas = Σ cantidades de todas sus salidas
        //                   (consumo + vencido + merma), y siempre  0 ≤ Disponible ≤ Recibido.
        // Estado de vencimiento: se mide con  días = fecha_vencimiento − hoy  (la vista lo calcula en la base):
        //      sin fecha de vencimiento → «Sin vencimiento»        días < 0  → «Vencido»        días = 0 → «Vence hoy»
        //      1 ≤ días ≤ 7 → «Próximo a vencer»                    días > 7  → «Óptimo»
        // Ejemplo: se recibieron 50 kg de arroz y han salido 12 + 8 → Disponible = 50 − (12 + 8) = 30 kg.
        //          Si vence en 5 días: 1 ≤ 5 ≤ 7 → «Próximo a vencer» (fila amarilla).
        // ─────────────────────────────────────────────────────────────────────────────────────────────────────────────
        // Trae de la «vista_existencias» (una consulta guardada en la base) cada lote con lo recibido, lo que ya salió
        // y lo que queda, más su estado de vencimiento.
        // Los lotes sin fecha de vencimiento se muestran al final.
        var ex = Db.Tabla(
            @"SELECT lote AS Lote, producto AS Producto, categoria AS Categoria,
                     cantidad_recibida AS Recibido, cantidad_salida AS Salidas, cantidad_disponible AS Disponible,
                     unidad AS Unidad, DATE_FORMAT(fecha_vencimiento, '%d/%m/%Y') AS Vence,
                     CASE estado WHEN 'Optimo' THEN 'Óptimo' WHEN 'Proximo a vencer' THEN 'Próximo a vencer' ELSE estado END AS Estado
              FROM vista_existencias
              ORDER BY fecha_vencimiento IS NULL, fecha_vencimiento");
        gridExistencias.DataSource = ex;

        cmbLote.Items.Clear();
        // Llena la lista de lotes del formulario; los lotes agotados (disponible 0) se omiten.
        foreach (DataRow r in ex.Rows)
        {
            decimal disp = Convert.ToDecimal(r["Disponible"]);
            if (disp <= 0) continue;
            cmbLote.Items.Add(new Item(Convert.ToInt32(r["Lote"]),
                "#" + r["Lote"] + " · " + r["Producto"] + " (" + disp.ToString("0.##") + " " + r["Unidad"] + ")"));
        }
        if (cmbLote.Items.Count > 0) cmbLote.SelectedIndex = 0;

        // Las últimas 100 salidas, con fecha, producto, cantidad, motivo y quién las registró.
        gridSalidas.DataSource = Db.Tabla(
            @"SELECT DATE_FORMAT(s.fecha_salida, '%d/%m/%Y') AS Fecha, p.nombre AS Producto,
                     s.cantidad AS Cantidad, u.abreviatura AS Unidad, s.motivo AS Motivo,
                     CONCAT(us.nombres, ' ', us.apellidos) AS Registro
              FROM salida_inventario s
              JOIN detalle_donacion dd ON dd.id_detalle = s.id_detalle
              JOIN producto p ON p.id_producto = dd.id_producto
              JOIN unidad_medida u ON u.id_unidad = p.id_unidad
              JOIN usuario us ON us.id_usuario = s.id_usuario
              ORDER BY s.fecha_salida DESC, s.id_salida DESC LIMIT 100");
    });

    // Botón «Registrar salida»: revisa que haya lote y cantidad, y guarda la salida solo si en el lote queda
    // suficiente producto.
    void RegistrarSalida()
    {
        // Revisa que haya un lote elegido y que la cantidad sea mayor a cero.
        if (cmbLote.SelectedItem is not Item lote) { Ui.Error("No hay lotes con existencias."); return; }
        if (nudCantidad.Value <= 0) { Ui.Error("La cantidad debe ser mayor a 0."); return; }

        using var cn = Db.Abrir();
        // Se usa una «transacción» para que dos personas no saquen lo mismo a la vez y para que no quede nada a
        // medias.
        using var tx = cn.BeginTransaction();
        try
        {
            // Bloquea el lote y calcula lo que queda: recibido - salidas
            // «FOR UPDATE» bloquea ese lote unos instantes: si otra persona intenta sacar producto del mismo lote a la
            // vez, tendrá que esperar.
            // Así nunca se puede sacar más de lo que hay.
            decimal disponible = Convert.ToDecimal(Db.Escalar(cn, tx,
                @"SELECT dd.cantidad - IFNULL((SELECT SUM(s.cantidad) FROM salida_inventario s WHERE s.id_detalle = dd.id_detalle), 0)
                  FROM detalle_donacion dd WHERE dd.id_detalle = @i FOR UPDATE",
                ("@i", lote.Id)));
            // ── SOLUCIÓN MATEMÁTICA DE LA SALIDA ─────────────────────────────────────────────────────────────────────
            // Regla: se permite la salida solo si  cantidad pedida ≤ Disponible  (Disponible = Recibido − Salidas).
            // Después de guardar:  Disponible_nuevo = Disponible − cantidad pedida  y nunca queda negativo.
            // Ejemplo: Disponible = 30 kg; piden 10 → 10 ≤ 30 se permite y quedan 20.   Piden 35 → 35 > 30 se rechaza.
            // «decimal» es exacto en base 10 (2 decimales), por eso aquí no hace falta redondear como en la versión web,
            // que usa números de coma flotante y debe aplicar  redondeo(valor × 100) ÷ 100.
            // ────────────────────────────────────────────────────────────────────────────────────────────────────────
            // Si se pide más de lo que queda, se cancela con un mensaje que indica cuánto queda.
            if (nudCantidad.Value > disponible)
                throw new Exception("En ese lote solo quedan " + disponible.ToString("0.##") + " disponibles.");

            // Guarda la salida con quién la registró y en qué fecha.
            Db.Ejecutar(cn, tx,
                "INSERT INTO salida_inventario (id_detalle, id_usuario, fecha_salida, cantidad, motivo) VALUES (@i, @u, @f, @c, @m)",
                ("@i", lote.Id), ("@u", Sesion.Id), ("@f", dtpFecha.Value.Date), ("@c", nudCantidad.Value), ("@m", cmbMotivo.Text));
            tx.Commit();
        }
        catch
        {
            // Si algo falla se deshace todo y se avisa del error.
            tx.Rollback();
            throw;
        }

        // Se limpia la cantidad, se avisa y se actualizan las tablas.
        nudCantidad.Value = 0;
        Ui.Info("Salida registrada.");
        Cargar();
    }
}
