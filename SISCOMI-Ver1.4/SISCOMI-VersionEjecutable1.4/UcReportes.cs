// ARCHIVO: UcReportes.cs
// La pestaña «Reportes» (solo para el administrador): resume lo ocurrido entre dos fechas. Muestra solamente
// cantidades; nunca nombres de niños.
// NOVEDAD (v1.2): calcula el «Promedio por día», trae los botones «Últimos 7 días» y «Últimos 30 días» y avisa si
// «Desde» es posterior a «Hasta».
namespace ComedorSantaAna;

// Pantalla del administrador con un resumen general entre dos fechas. No muestra nombres de niños, solo cantidades.
public class UcReportes : UcBase
{
    // Los dos selectores de fecha: «Desde» (inicio del período) y «Hasta» (final del período).
    readonly DateTimePicker dtpDesde = Ui.Fecha();
    readonly DateTimePicker dtpHasta = Ui.Fecha();
    // Texto de resumen que se ve arriba de la tabla (los «indicadores»).
    readonly Label lblKpi = new Label
    {
        Dock = DockStyle.Top, AutoSize = true, Font = new Font("Segoe UI", 11), Padding = new Padding(10, 4, 0, 10)
    };
    // Tabla con la asistencia de cada día del período.
    readonly DataGridView grid = Ui.Grid();

    // Esta parte arma la pantalla: fechas «Desde» y «Hasta» (por defecto, los últimos 30 días), dos botones de acceso
    // rápido y el botón «Generar reporte».
    public UcReportes()
    {
        dtpDesde.Value = DateTime.Today.AddDays(-30);
        dtpHasta.Value = DateTime.Today;

        Controls.Add(grid);
        Controls.Add(lblKpi);
        Controls.Add(Ui.Fila(
            Ui.Campo("Desde", dtpDesde, 120),
            Ui.Campo("Hasta", dtpHasta, 120),
            Ui.Campo("", Ui.Btn("Últimos 7 días", () => Rango(7))),
            Ui.Campo("", Ui.Btn("Últimos 30 días", () => Rango(30))),
            Ui.Campo("", Ui.Btn("Generar reporte", Cargar))));
        Controls.Add(Ui.Titulo("Reportes (solo datos generales, sin nombres de niños)"));
    }

    // Acceso rápido: pone el período en «los últimos N días» y genera el reporte en seguida.
    void Rango(int dias)
    {
        dtpDesde.Value = DateTime.Today.AddDays(-dias);
        dtpHasta.Value = DateTime.Today;
        Cargar();
    }

    // Calcula el resumen del período: niños inscritos, asistencias, promedio por día, pagos y monto cobrado,
    // donaciones y productos dados de baja por vencimiento.
    // SOLUCIÓN MATEMÁTICA · Reporte:  A = p(1) + … + p(D);  P = A ÷ D;  % del día = p(d) ÷ I × 100;  Monto = Σ (n × Q).
    // I = niños inscritos, D = días con al menos una asistencia, p(d) = presentes del día d, Q = Bs 2.
    // Si D = 0 o I = 0 se muestra 0.  Los días sin atención (domingos, feriados) no entran en D y no bajan el promedio.
    // Ejemplo: I = 20 y presentes 12, 15, 18 → A = 45, D = 3, P = 15 por día;  % del día 1 = 12 ÷ 20 × 100 = 60 %.
    public override void Cargar() => Ui.Seguro(() =>
    {
        DateTime d = dtpDesde.Value.Date, h = dtpHasta.Value.Date;

        if (d > h) { Ui.Error("La fecha «Desde» no puede ser posterior a «Hasta»."); return; }

        long inscritos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM nino WHERE activo = 1"));
        long asistencias = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM asistencia WHERE fecha BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long pagos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM pago WHERE fecha_pago BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        decimal monto = Convert.ToDecimal(Db.Escalar("SELECT IFNULL(SUM(monto), 0) FROM pago WHERE fecha_pago BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long donaciones = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM donacion WHERE fecha_ingreso BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long vencidos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM salida_inventario WHERE motivo = 'vencido' AND fecha_salida BETWEEN @d AND @h", ("@d", d), ("@h", h)));

        var dias = Db.Tabla(
            @"SELECT DATE_FORMAT(fecha, '%d/%m/%Y') AS Fecha, COUNT(*) AS Presentes,
                     IFNULL(ROUND(COUNT(*) * 100 / NULLIF(@ins, 0), 1), 0) AS Porcentaje
              FROM asistencia WHERE fecha BETWEEN @d AND @h
              GROUP BY fecha ORDER BY fecha",
            ("@ins", inscritos), ("@d", d), ("@h", h));
        grid.DataSource = dias;

        int diasConAsistencia = dias.Rows.Count;
        decimal promedio = diasConAsistencia > 0 ? (decimal)asistencias / diasConAsistencia : 0m;

        lblKpi.Text =
            $"Niños inscritos: {inscritos}      Asistencias en el período: {asistencias}      Promedio por día: {promedio:0.##}\n" +
            $"Pagos registrados: {pagos}      Monto cobrado: Bs {monto:0.00}\n" +
            $"Donaciones recibidas: {donaciones}      Salidas por vencimiento: {vencidos}";
    });
}
