using System.Data;

namespace ComedorSantaAna;

public class UcAsistencia : UcBase
{
    readonly DateTimePicker dtpFecha = Ui.Fecha();
    readonly Label lblResumen = new Label { AutoSize = true, Padding = new Padding(0, 6, 0, 0), Font = new Font("Segoe UI", 10, FontStyle.Bold) };
    readonly DataGridView grid = Ui.Grid();

    public UcAsistencia()
    {
        dtpFecha.Value = DateTime.Today;
        dtpFecha.ValueChanged += (s, e) => Cargar();

        grid.DataBindingComplete += (s, e) =>
        {
            if (grid.Columns.Contains("IdNino")) grid.Columns["IdNino"].Visible = false;
            if (grid.Columns.Contains("IdAsistencia")) grid.Columns["IdAsistencia"].Visible = false;
            foreach (DataGridViewRow fila in grid.Rows)
            {
                string cuota = fila.Cells["Cuota"].Value?.ToString();
                if (cuota == "Pendiente") fila.DefaultCellStyle.BackColor = Color.FromArgb(253, 236, 200);
                else if (cuota == "Pagado") fila.DefaultCellStyle.BackColor = Color.FromArgb(223, 243, 231);
            }
        };

        Controls.Add(grid);
        Controls.Add(Ui.Fila(
            Ui.Campo("Fecha", dtpFecha, 120),
            Ui.Campo("", Ui.Btn("Marcar / quitar presente", Alternar)),
            Ui.Campo("", Ui.Btn("Cobrar Bs 2 (diario)", Cobrar)),
            Ui.Campo("", lblResumen)));
        Controls.Add(Ui.Titulo("Asistencia y cobro diario"));
    }

    public override void Cargar() => Ui.Seguro(() =>
    {
        var dt = Db.Tabla(
            @"SELECT n.id_nino AS IdNino,
                     a.id_asistencia AS IdAsistencia,
                     CONCAT(n.nombres, ' ', n.apellido_paterno, ' ', IFNULL(n.apellido_materno, '')) AS Nino,
                     CASE WHEN a.id_asistencia IS NULL THEN 'No' ELSE 'Si' END AS Presente,
                     CASE WHEN a.id_asistencia IS NULL THEN '-'
                          WHEN EXISTS (SELECT 1 FROM pago_asistencia pa WHERE pa.id_asistencia = a.id_asistencia) THEN 'Pagado'
                          ELSE 'Pendiente' END AS Cuota
              FROM nino n
              LEFT JOIN asistencia a ON a.id_nino = n.id_nino AND a.fecha = @f
              WHERE n.activo = 1
              ORDER BY n.apellido_paterno, n.nombres",
            ("@f", dtpFecha.Value.Date));
        grid.DataSource = dt;

        int presentes = dt.Select("Presente = 'Si'").Length;
        int pendientes = dt.Select("Cuota = 'Pendiente'").Length;
        lblResumen.Text = $"{presentes} de {dt.Rows.Count} presentes · por cobrar: Bs {pendientes * Servicios.Cuota:0.00}";
    });

    DataRowView FilaElegida()
    {
        if (grid.CurrentRow?.DataBoundItem is DataRowView r) return r;
        Ui.Error("Selecciona un niño de la lista.");
        return null;
    }

    void Alternar()
    {
        var r = FilaElegida();
        if (r == null) return;

        if (r["IdAsistencia"] == DBNull.Value)
        {
            Db.Ejecutar("INSERT INTO asistencia (id_nino, id_usuario, fecha) VALUES (@n, @u, @f)",
                ("@n", r["IdNino"]), ("@u", Sesion.Id), ("@f", dtpFecha.Value.Date));
        }
        else
        {
            if (r["Cuota"].ToString() == "Pagado")
            {
                Ui.Error("Esa asistencia ya tiene un pago asociado y no se puede quitar.");
                return;
            }
            Db.Ejecutar("DELETE FROM asistencia WHERE id_asistencia = @a", ("@a", r["IdAsistencia"]));
        }
        Cargar();
    }

    void Cobrar()
    {
        var r = FilaElegida();
        if (r == null) return;
        if (r["Cuota"].ToString() != "Pendiente")
        {
            Ui.Error("Ese niño no tiene una cuota pendiente en esta fecha.");
            return;
        }
        Servicios.Cobrar(Convert.ToInt32(r["IdNino"]), new List<int> { Convert.ToInt32(r["IdAsistencia"]) }, "diario");
        Cargar();
    }
}
