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
        // La fecha empieza en hoy.
        dtpFecha.Value = DateTime.Today;
        dtpFecha.ValueChanged += (s, e) => Cargar();

        // Oculta las columnas internas y pinta cada fila: amarillo si la cuota está pendiente, verde si ya se pagó.
        grid.DataBindingComplete += (s, e) =>
        {
            // IdNino e IdAsistencia son números internos: se ocultan porque a la persona no le sirven.
            if (grid.Columns.Contains("IdNino")) grid.Columns["IdNino"].Visible = false;
            if (grid.Columns.Contains("IdAsistencia")) grid.Columns["IdAsistencia"].Visible = false;
            // Recorre cada fila y la pinta según el estado de su cuota.
            foreach (DataGridViewRow fila in grid.Rows)
            {
                string cuota = fila.Cells["Cuota"].Value?.ToString();
                if (cuota == "Pendiente") fila.DefaultCellStyle.BackColor = Color.FromArgb(253, 236, 200);
                else if (cuota == "Pagado") fila.DefaultCellStyle.BackColor = Color.FromArgb(223, 243, 231);
            }
        };

        Controls.Add(grid);
        // Fila superior con los controles: la fecha, los dos botones y el resumen del día.
        Controls.Add(Ui.Fila(
            Ui.Campo("Fecha", dtpFecha, 120),
            Ui.Campo("", Ui.Btn("Marcar / quitar presente", Alternar)),
            Ui.Campo("", Ui.Btn("Cobrar Bs 2 (diario)", Cobrar)),
            Ui.Campo("", lblResumen)));
        Controls.Add(Ui.Titulo("Asistencia y cobro diario"));
    }

    // Trae la lista de niños con su estado para la fecha elegida (vino o no, y si su cuota está pagada) y calcula el
    // resumen del día.
    public override void Cargar() => Ui.Seguro(() =>
    {
        // La consulta devuelve una fila por cada niño activo con: su nombre completo, si estuvo presente ese día (Sí /
        // No)
        // y el estado de su cuota («-» si no vino, «Pagado» o «Pendiente»).
        // «LEFT JOIN» significa que aparecen todos los niños, hayan venido o no.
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

        // ── SOLUCIÓN MATEMÁTICA DEL RESUMEN DEL DÍA ───────────────────────────────────────────────────────────────
        // Datos:  I = niños activos (filas de la tabla)    p = presentes ese día    c = presentes con cuota pendiente
        //         Q = cuota (Bs 2)
        // Por cobrar del día = c × Q          Porcentaje de asistencia del día = p ÷ I × 100
        // Siempre se cumple:  c ≤ p ≤ I  (no puede haber más pendientes que presentes, ni más presentes que niños).
        // Ejemplo: I = 20, p = 3, c = 3 → por cobrar = 3 × 2 = Bs 6,00 ; asistencia = 3 ÷ 20 × 100 = 15 %.
        // ─────────────────────────────────────────────────────────────────────────────────────────────────────────────
        // Se cuentan presentes y pendientes para armar el resumen, por ejemplo: «3 de 20 presentes · por cobrar: Bs
        // 6.00».
        int presentes = dt.Select("Presente = 'Si'").Length;
        int pendientes = dt.Select("Cuota = 'Pendiente'").Length;
        lblResumen.Text = $"{presentes} de {dt.Rows.Count} presentes · por cobrar: Bs {pendientes * Servicios.Cuota:0.00}";
    });

    // Devuelve el niño seleccionado en la tabla; si no se eligió ninguno, avisa.
    DataRowView FilaElegida()
    {
        // Si hay una fila seleccionada, se devuelve.
        if (grid.CurrentRow?.DataBoundItem is DataRowView r) return r;
        Ui.Error("Selecciona un niño de la lista.");
        // Si no hay ninguna, ya se avisó y se devuelve «nada» (null) para que quien llamó sepa que debe detenerse.
        return null;
    }

    // Botón «Marcar / quitar presente»: si el niño no tenía asistencia ese día la registra; si ya la tenía la quita,
    // salvo que ya esté pagada (no se puede borrar algo cobrado).
    void Alternar()
    {
        var r = FilaElegida();
        // Si no se eligió ningún niño, no se hace nada.
        if (r == null) return;

        // Si el niño no tiene número de asistencia ese día, significa que todavía no estaba marcado como presente.
        if (r["IdAsistencia"] == DBNull.Value)
        {
            // Se registra la asistencia: el niño, quién la anotó y la fecha elegida.
            Db.Ejecutar("INSERT INTO asistencia (id_nino, id_usuario, fecha) VALUES (@n, @u, @f)",
                ("@n", r["IdNino"]), ("@u", Sesion.Id), ("@f", dtpFecha.Value.Date));
        }
        else
        {
            // Si ya está pagada, no se permite quitarla, para no perder el respaldo de un cobro.
            if (r["Cuota"].ToString() == "Pagado")
            {
                Ui.Error("Esa asistencia ya tiene un pago asociado y no se puede quitar.");
                return;
            }
            // Se borra la asistencia: el niño vuelve a quedar como «no presente».
            Db.Ejecutar("DELETE FROM asistencia WHERE id_asistencia = @a", ("@a", r["IdAsistencia"]));
        }
        // Se vuelve a leer la lista desde la base para mostrar el cambio.
        Cargar();
    }

    // Botón «Cobrar Bs 2»: cobra el día solo si el niño estuvo presente y su cuota está pendiente.
    void Cobrar()
    {
        var r = FilaElegida();
        if (r == null) return;
        // Solo se cobra si la cuota está «Pendiente», es decir, el niño vino y todavía no ha pagado.
        if (r["Cuota"].ToString() != "Pendiente")
        {
            Ui.Error("Ese niño no tiene una cuota pendiente en esta fecha.");
            return;
        }
        // Se llama al servicio de cobro (en Db.cs) indicando: el niño, una lista con esa única asistencia y la
        // modalidad «diario».
        Servicios.Cobrar(Convert.ToInt32(r["IdNino"]), new List<int> { Convert.ToInt32(r["IdAsistencia"]) }, "diario");
        // Se vuelve a leer la lista para mostrar la cuota como pagada.
        Cargar();
    }
}
