// ARCHIVO: UcPagos.cs
// La pestaña «Pagos»: sirve para cobrar de una vez varias asistencias de un mismo niño (por ejemplo, toda una semana)
// y para ver el historial de los últimos pagos. Cada asistencia cuesta Bs 2.
using System.Data;

namespace ComedorSantaAna;

// Pantalla para cobrar varias asistencias de un niño a la vez (diario, semanal o mensual) y ver el historial de
// pagos.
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
        cmbModalidad.Items.AddRange(new object[] { "diario", "semanal", "mensual" });
        cmbModalidad.SelectedIndex = 0;
        cmbNino.SelectedIndexChanged += (s, e) => PintarFechas();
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
        pendientes = Db.Tabla(
            @"SELECT n.id_nino AS IdNino,
                     CONCAT(n.nombres, ' ', n.apellido_paterno, ' ', IFNULL(n.apellido_materno, '')) AS Nino,
                     a.id_asistencia AS IdAsistencia,
                     DATE_FORMAT(a.fecha, '%d/%m/%Y') AS Fecha
              FROM asistencia a JOIN nino n ON n.id_nino = a.id_nino
              WHERE NOT EXISTS (SELECT 1 FROM pago_asistencia pa WHERE pa.id_asistencia = a.id_asistencia)
              ORDER BY n.apellido_paterno, n.nombres, a.fecha");

        cmbNino.Items.Clear();
        foreach (var g in pendientes.AsEnumerable().GroupBy(r => Convert.ToInt32(r["IdNino"])))
            cmbNino.Items.Add(new Item(g.Key, g.First()["Nino"] + " (" + g.Count() + ")"));
        if (cmbNino.Items.Count > 0) cmbNino.SelectedIndex = 0;
        PintarFechas();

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
        pintando = true;
        clbFechas.Items.Clear();
        if (cmbNino.SelectedItem is Item elegido)
        {
            foreach (DataRow r in pendientes.Rows)
                if (Convert.ToInt32(r["IdNino"]) == (int)elegido.Id)
                    clbFechas.Items.Add(new Item(Convert.ToInt32(r["IdAsistencia"]), r["Fecha"].ToString()), true);
        }
        pintando = false;
        Total();
    }

    // Calcula el total a cobrar: asistencias marcadas por la cuota de Bs 2.
    // SOLUCIÓN MATEMÁTICA · Total a cobrar:  Total = n × Q   (n = asistencias marcadas, Q = Cuota = Bs 2).
    // Cada casilla marcada suma Q. La modalidad (diario, semanal, mensual) es solo una etiqueta y no cambia el monto.
    // Ejemplo: 3 marcadas → 3 × 2 = Bs 6,00.
    void Total()
    {
        int n = clbFechas.CheckedItems.Count;
        lblTotal.Text = $"{n} asistencia(s) x Bs {Servicios.Cuota:0} = Bs {n * Servicios.Cuota:0.00}";
    }

    // Botón «Registrar pago»: revisa que haya algo marcado y guarda el pago; si todo sale bien, informa el monto
    // cobrado.
    void Registrar()
    {
        if (cmbNino.SelectedItem is not Item nino) { Ui.Error("No hay asistencias pendientes de cobro."); return; }
        var ids = clbFechas.CheckedItems.Cast<Item>().Select(i => (int)i.Id).ToList();
        if (ids.Count == 0) { Ui.Error("Marca al menos una asistencia."); return; }

        Servicios.Cobrar((int)nino.Id, ids, cmbModalidad.Text);
        Ui.Info($"Pago de Bs {ids.Count * Servicios.Cuota:0.00} registrado.");
        Cargar();
    }
}
