namespace ComedorSantaAna;

public class UcReportes : UcBase
{
    readonly DateTimePicker dtpDesde = Ui.Fecha();
    readonly DateTimePicker dtpHasta = Ui.Fecha();
    readonly Label lblKpi = new Label
    {
        Dock = DockStyle.Top, AutoSize = true, Font = new Font("Segoe UI", 11), Padding = new Padding(10, 4, 0, 10)
    };
    readonly DataGridView grid = Ui.Grid();

    public UcReportes()
    {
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

    public override void Cargar() => Ui.Seguro(() =>
    {
        DateTime d = dtpDesde.Value.Date, h = dtpHasta.Value.Date;

        long inscritos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM nino WHERE activo = 1"));
        long asistencias = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM asistencia WHERE fecha BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long pagos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM pago WHERE fecha_pago BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        decimal monto = Convert.ToDecimal(Db.Escalar("SELECT IFNULL(SUM(monto), 0) FROM pago WHERE fecha_pago BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long donaciones = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM donacion WHERE fecha_ingreso BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long vencidos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM salida_inventario WHERE motivo = 'vencido' AND fecha_salida BETWEEN @d AND @h", ("@d", d), ("@h", h)));

        lblKpi.Text =
            $"Niños inscritos: {inscritos}      Asistencias en el período: {asistencias}\n" +
            $"Pagos registrados: {pagos}      Monto cobrado: Bs {monto:0.00}\n" +
            $"Donaciones recibidas: {donaciones}      Salidas por vencimiento: {vencidos}";

        grid.DataSource = Db.Tabla(
            @"SELECT DATE_FORMAT(fecha, '%d/%m/%Y') AS Fecha, COUNT(*) AS Presentes,
                     ROUND(COUNT(*) * 100 / @ins, 1) AS Porcentaje
              FROM asistencia WHERE fecha BETWEEN @d AND @h
              GROUP BY fecha ORDER BY fecha",
            ("@ins", inscritos), ("@d", d), ("@h", h));
    });
}
