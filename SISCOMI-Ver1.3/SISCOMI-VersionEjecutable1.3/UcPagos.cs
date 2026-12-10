// ARCHIVO: UcPagos.cs
// La pestaña «Pagos»: sirve para cobrar de una vez varias asistencias de un mismo niño (por ejemplo, toda una semana)
// y para ver el historial de los últimos pagos. Cada asistencia cuesta Bs 2.
using System.Data;

namespace ComedorSantaAna;

// Pantalla para cobrar varias asistencias de un niño a la vez (diario, semanal o mensual) y ver el historial de pagos.
public class UcPagos : UcBase
{
    readonly ComboBox cmbNino = Ui.Combo();
    readonly ComboBox cmbModalidad = Ui.Combo();
    // Lista con casillas: cada línea es una fecha pendiente y se marca la que se desea cobrar.
    readonly CheckedListBox clbFechas = new CheckedListBox { Height = 110, CheckOnClick = true };
    readonly Label lblTotal = new Label { AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), Padding = new Padding(0, 6, 0, 0) };
    readonly DataGridView grid = Ui.Grid();
    // Guarda las asistencias que aún no se han cobrado; «pintando» evita recalcular mientras se llena la lista.
    DataTable pendientes = new DataTable();
    bool pintando;

    // Esta parte arma la pantalla: elegir niño y modalidad, marcar las asistencias, ver el total y registrar el pago.
    public UcPagos()
    {
        // Las tres modalidades de pago. Solo cambia la etiqueta que se guarda; el monto siempre es Bs 2 por
        // asistencia.
        cmbModalidad.Items.AddRange(new object[] { "diario", "semanal", "mensual" });
        cmbModalidad.SelectedIndex = 0;
        // Al elegir otro niño en la lista, se muestran sus fechas pendientes.
        cmbNino.SelectedIndexChanged += (s, e) => PintarFechas();
        // Al marcar o desmarcar una fecha se recalcula el total. «BeginInvoke» espera a que Windows termine de marcar
        // la casilla antes de contar.
        clbFechas.ItemCheck += (s, e) => { if (!pintando) BeginInvoke(new Action(Total)); };

        Controls.Add(grid);
        Controls.Add(new Label
        {
            Text = "Historial de pagos", Dock = DockStyle.Top, Height = 28,
            Font = new Font("Segoe UI", 11, FontStyle.Bold), Padding = new Padding(10, 4, 0, 0)
        });
        Controls.Add(Ui.Fila(
            Ui.Campo("Niño (asistencias pendientes)", cmbNino, 280),
            Ui.Campo("Modalidad", cmbModalidad, 110),
            Ui.Campo("Asistencias a cobrar", clbFechas, 160),
            Ui.Campo("Total", lblTotal, 220),
            Ui.Campo("", Ui.Btn("Registrar pago", Registrar))));
        Controls.Add(Ui.Titulo("Pagos"));
    }

    // Busca los niños con asistencias sin cobrar (con cuántas tienen) y muestra abajo el historial de los últimos 100
    // pagos.
    public override void Cargar() => Ui.Seguro(() =>
    {
        // Trae todas las asistencias que todavía no tienen un pago, junto con el nombre del niño y la fecha.
        pendientes = Db.Tabla(
            @"SELECT n.id_nino AS IdNino,
                     CONCAT(n.nombres, ' ', n.apellido_paterno, ' ', IFNULL(n.apellido_materno, '')) AS Nino,
                     a.id_asistencia AS IdAsistencia,
                     DATE_FORMAT(a.fecha, '%d/%m/%Y') AS Fecha
              FROM asistencia a JOIN nino n ON n.id_nino = a.id_nino
              WHERE NOT EXISTS (SELECT 1 FROM pago_asistencia pa WHERE pa.id_asistencia = a.id_asistencia)
              ORDER BY n.apellido_paterno, n.nombres, a.fecha");

        cmbNino.Items.Clear();
        // Agrupa esas asistencias por niño para llenar la lista desplegable con el formato «Nombre (cantidad
        // pendiente)».
        foreach (var g in pendientes.AsEnumerable().GroupBy(r => Convert.ToInt32(r["IdNino"])))
            cmbNino.Items.Add(new Item(g.Key, g.First()["Nino"] + " (" + g.Count() + ")"));
        // Se elige automáticamente al primer niño de la lista, si hay alguno.
        if (cmbNino.Items.Count > 0) cmbNino.SelectedIndex = 0;
        PintarFechas();

        // Historial: los últimos 100 pagos, con fecha, niño, modalidad, monto, cantidad de asistencias cubiertas y
        // quién cobró.
        grid.DataSource = Db.Tabla(
            @"SELECT DATE_FORMAT(p.fecha_pago, '%d/%m/%Y') AS Fecha,
                     CONCAT(n.nombres, ' ', n.apellido_paterno) AS Nino,
                     p.modalidad AS Modalidad, p.monto AS Monto,
                     (SELECT COUNT(*) FROM pago_asistencia pa WHERE pa.id_pago = p.id_pago) AS Asistencias,
                     CONCAT(u.nombres, ' ', u.apellidos) AS Cobro
              FROM pago p JOIN nino n ON n.id_nino = p.id_nino JOIN usuario u ON u.id_usuario = p.id_usuario
              ORDER BY p.fecha_pago DESC, p.id_pago DESC LIMIT 100");
    });

    // Al elegir un niño, muestra sus fechas pendientes, todas marcadas por defecto.
    void PintarFechas()
    {
        // Se activa un aviso interno para que, mientras se llena la lista, no se recalcule el total a cada paso.
        pintando = true;
        clbFechas.Items.Clear();
        if (cmbNino.SelectedItem is Item elegido)
        {
            // Recorre las asistencias pendientes y toma solo las del niño elegido.
            foreach (DataRow r in pendientes.Rows)
                if (Convert.ToInt32(r["IdNino"]) == (int)elegido.Id)
                    // El «true» del final deja la casilla marcada desde el principio.
                    clbFechas.Items.Add(new Item(Convert.ToInt32(r["IdAsistencia"]), r["Fecha"].ToString()), true);
        }
        pintando = false;
        Total();
    }

    // Calcula el total a cobrar: asistencias marcadas por la cuota de Bs 2.
    // ── SOLUCIÓN MATEMÁTICA ─────────────────────────────────────────────────────────────────────────────────────────
    // Total = n × Q, con n = asistencias marcadas y Q = cuota (Bs 2). Es una función lineal: cada casilla marcada suma
    // exactamente Q, y desmarcarla resta Q. Ejemplo: se marcan 3 de 5 fechas pendientes → 3 × 2 = Bs 6,00.
    // Las modalidades (diario, semanal, mensual) NO cambian el monto: solo son una etiqueta; paga lo que se marca.
    // ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────
    void Total()
    {
        // Se cuentan las fechas marcadas.
        int n = clbFechas.CheckedItems.Count;
        // Escribe la cuenta, por ejemplo: «3 asistencia(s) x Bs 2 = Bs 6.00».
        lblTotal.Text = $"{n} asistencia(s) x Bs {Servicios.Cuota:0} = Bs {n * Servicios.Cuota:0.00}";
    }

    // Botón «Registrar pago»: revisa que haya algo marcado y guarda el pago; si todo sale bien, informa el monto
    // cobrado.
    void Registrar()
    {
        // Si no hay ningún niño elegido (nadie tiene pendientes), se avisa y se detiene.
        if (cmbNino.SelectedItem is not Item nino) { Ui.Error("No hay asistencias pendientes de cobro."); return; }
        // Se toman los números de las asistencias que están marcadas.
        var ids = clbFechas.CheckedItems.Cast<Item>().Select(i => (int)i.Id).ToList();
        if (ids.Count == 0) { Ui.Error("Marca al menos una asistencia."); return; }

        // Se guarda el pago (en Db.cs, todo o nada).
        Servicios.Cobrar((int)nino.Id, ids, cmbModalidad.Text);
        // Se avisa el monto registrado y se actualizan las listas.
        Ui.Info($"Pago de Bs {ids.Count * Servicios.Cuota:0.00} registrado.");
        Cargar();
    }
}
