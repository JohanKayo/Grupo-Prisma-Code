// ARCHIVO: UcAsistencia.cs
// La pestaña «Asistencia»: para una fecha elegida muestra a todos los niños y permite marcar quiénes vinieron y cobrar
// la cuota diaria de Bs 2.
// Colores: amarillo = cuota pendiente de cobro, verde = cuota ya pagada.
using System.Data;

namespace ComedorSantaAna;

// Pantalla para anotar quién vino al comedor cada día y cobrar la cuota diaria.
public class UcAsistencia : UcBase
{
    // Elementos de la pantalla: el selector de fecha, el resumen del día y la tabla de niños.
    readonly DateTimePicker dtpFecha = Ui.Fecha();
    readonly Label lblResumen = new Label { AutoSize = true, Padding = new Padding(0, 6, 0, 0), Font = new Font("Segoe UI", 10, FontStyle.Bold) };
    readonly DataGridView grid = Ui.Grid();

    // Esta parte arma la pantalla y define que, al cambiar la fecha, la lista se actualice sola.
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
                if (cuota == "Pendiente") fila.DefaultCellStyle.BackColor = Ui.FilaPendiente;
                else if (cuota == "Pagado") fila.DefaultCellStyle.BackColor = Ui.FilaPagado;
            }
        };

        Controls.Add(grid);
        Controls.Add(Ui.Fila(
            Ui.Campo("Fecha", dtpFecha, 120),
            Ui.Campo("", Ui.Btn("Marcar / quitar presente", Alternar)),
            Ui.Campo("", Ui.Btn($"Cobrar Bs {Servicios.Cuota:0} (diario)", Cobrar)),
            Ui.Campo("", lblResumen)));
        Controls.Add(Ui.Titulo("Asistencia y cobro diario"));
    }

    // Trae la lista de niños con su estado para la fecha elegida (vino o no, y si su cuota está pagada) y calcula el
    // resumen del día.
    public override void Cargar() => Ui.Seguro(() =>
    {
        var dt = Db.Tabla(
            @"SELECT n.id_nino AS IdNino,
                     a.id_asistencia AS IdAsistencia,
                     CONCAT(n.nombres, ' ', n.apellido_paterno, ' ', IFNULL(n.apellido_materno, '')) AS Nino,
                     CASE WHEN a.id_asistencia IS NULL THEN 'No' ELSE 'Sí' END AS Presente,
                     CASE WHEN a.id_asistencia IS NULL THEN '-'
                          WHEN EXISTS (SELECT 1 FROM pago_asistencia pa WHERE pa.id_asistencia = a.id_asistencia) THEN 'Pagado'
                          ELSE 'Pendiente' END AS Cuota
              FROM nino n
              LEFT JOIN asistencia a ON a.id_nino = n.id_nino AND a.fecha = @f
              WHERE n.activo = 1
              ORDER BY n.apellido_paterno, n.nombres",
            ("@f", dtpFecha.Value.Date));
        int idElegido = (grid.CurrentRow?.DataBoundItem is DataRowView previa) ? Convert.ToInt32(previa["IdNino"]) : -1;
        int primeraVisible = grid.RowCount > 0 ? grid.FirstDisplayedScrollingRowIndex : -1;
        grid.DataSource = dt;
        Ui.Reseleccionar(grid, "IdNino", idElegido, "Nino", primeraVisible);

        // SOLUCIÓN MATEMÁTICA · Resumen del día:  por cobrar = c × Q   y   asistencia = p ÷ I × 100   (c ≤ p ≤ I).
        // I = niños activos, p = presentes, c = presentes con cuota pendiente, Q = Bs 2.
        // Ejemplo: 3 × 2 = Bs 6,00   y   3 ÷ 20 × 100 = 15 %.
        int presentes = dt.Select("Presente = 'Sí'").Length;
        int pendientes = dt.Select("Cuota = 'Pendiente'").Length;
        lblResumen.Text = $"{presentes} de {dt.Rows.Count} presentes · por cobrar: Bs {pendientes * Servicios.Cuota:0.00}";
    });

    // Devuelve el niño seleccionado en la tabla; si no se eligió ninguno, avisa.
    DataRowView FilaElegida()
    {
        if (grid.CurrentRow?.DataBoundItem is DataRowView r) return r;
        Ui.Error("Selecciona un niño de la lista.");
        return null;
    }

    // Botón «Marcar / quitar presente»: si el niño no tenía asistencia ese día la registra; si ya la tenía la quita,
    // salvo que ya esté pagada (no se puede borrar algo cobrado).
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

    // Botón «Cobrar Bs 2»: cobra el día solo si el niño estuvo presente y su cuota está pendiente.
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
