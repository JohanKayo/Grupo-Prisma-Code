// ARCHIVO: UcReportes.cs
// La pestaña «Reportes» (solo para el administrador): resume lo ocurrido entre dos fechas. Muestra solamente
// cantidades; nunca nombres de niños.
namespace ComedorSantaAna;

// Pantalla del administrador con un resumen general entre dos fechas. No muestra nombres de niños, solo cantidades.
public class UcReportes : UcBase
{
    readonly DateTimePicker dtpDesde = Ui.Fecha();
    readonly DateTimePicker dtpHasta = Ui.Fecha();
    readonly Label lblKpi = new Label
    {
        Dock = DockStyle.Top, AutoSize = true, Font = new Font("Segoe UI", 11), Padding = new Padding(10, 4, 0, 10)
    };
    readonly DataGridView grid = Ui.Grid();

    // Esta parte arma la pantalla: fechas «Desde» y «Hasta» (por defecto, los últimos 30 días) y el botón «Generar
    // reporte».
    public UcReportes()
    {
        // Por defecto el reporte abarca los últimos 30 días.
        dtpDesde.Value = DateTime.Today.AddDays(-30);
        dtpHasta.Value = DateTime.Today;

        Controls.Add(grid);
        Controls.Add(lblKpi);
        Controls.Add(Ui.Fila(
            Ui.Campo("Desde", dtpDesde, 120),
            Ui.Campo("Hasta", dtpHasta, 120),
            Ui.Campo("", Ui.Btn("Generar reporte", Cargar))));
        Controls.Add(Ui.Titulo("Reportes (solo datos generales, sin nombres de niños)"));
    }

    // Calcula el resumen del período: niños inscritos, asistencias, pagos y monto cobrado, donaciones y productos
    // dados de baja por vencimiento.
    public override void Cargar() => Ui.Seguro(() =>
    {
        // «d» y «h» son la fecha inicial y la final elegidas.
        DateTime d = dtpDesde.Value.Date, h = dtpHasta.Value.Date;

        // Cada línea le hace una pregunta a la base y guarda el número: niños inscritos, asistencias, pagos, dinero
        // cobrado, donaciones y salidas por vencimiento.
        // «BETWEEN @d AND @h» significa «entre esas dos fechas».
        long inscritos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM nino WHERE activo = 1"));
        long asistencias = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM asistencia WHERE fecha BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long pagos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM pago WHERE fecha_pago BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        decimal monto = Convert.ToDecimal(Db.Escalar("SELECT IFNULL(SUM(monto), 0) FROM pago WHERE fecha_pago BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long donaciones = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM donacion WHERE fecha_ingreso BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long vencidos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM salida_inventario WHERE motivo = 'vencido' AND fecha_salida BETWEEN @d AND @h", ("@d", d), ("@h", h)));

        // Arma el texto del resumen que se ve arriba de la tabla.
        lblKpi.Text =
            $"Niños inscritos: {inscritos}      Asistencias en el período: {asistencias}\n" +
            $"Pagos registrados: {pagos}      Monto cobrado: Bs {monto:0.00}\n" +
            $"Donaciones recibidas: {donaciones}      Salidas por vencimiento: {vencidos}";

        // Llena la tabla con cuántos niños vinieron cada día y qué porcentaje de los inscritos representan.
        // La tabla muestra, para cada día, cuántos niños vinieron y qué porcentaje de los inscritos representan
        // (presentes ÷ inscritos × 100).
        grid.DataSource = Db.Tabla(
            @"SELECT DATE_FORMAT(fecha, '%d/%m/%Y') AS Fecha, COUNT(*) AS Presentes,
                     ROUND(COUNT(*) * 100 / @ins, 1) AS Porcentaje
              FROM asistencia WHERE fecha BETWEEN @d AND @h
              GROUP BY fecha ORDER BY fecha",
            ("@ins", inscritos), ("@d", d), ("@h", h));
    });
}
