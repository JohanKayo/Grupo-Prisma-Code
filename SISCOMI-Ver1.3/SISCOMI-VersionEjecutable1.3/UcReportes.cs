// ARCHIVO: UcReportes.cs
// La pestaña «Reportes» (solo para el administrador): resume lo ocurrido entre dos fechas. Muestra solamente
// cantidades; nunca nombres de niños.
// NOVEDAD (versión web 1.2): ahora también calcula el «Promedio por día», trae los botones «Últimos 7 días» y
// «Últimos 30 días» y avisa si la fecha «Desde» es posterior a «Hasta».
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
        // Por defecto el reporte abarca los últimos 30 días: desde (hoy − 30 días) hasta hoy.
        dtpDesde.Value = DateTime.Today.AddDays(-30);
        dtpHasta.Value = DateTime.Today;

        // Se agregan a la pantalla, de abajo hacia arriba: la tabla, el resumen, la fila de controles y el título.
        Controls.Add(grid);
        Controls.Add(lblKpi);
        Controls.Add(Ui.Fila(
            Ui.Campo("Desde", dtpDesde, 120),
            Ui.Campo("Hasta", dtpHasta, 120),
            // Los dos botones nuevos: cada uno llama a «Rango» con la cantidad de días hacia atrás que se quiere ver.
            Ui.Campo("", Ui.Btn("Últimos 7 días", () => Rango(7))),
            Ui.Campo("", Ui.Btn("Últimos 30 días", () => Rango(30))),
            Ui.Campo("", Ui.Btn("Generar reporte", Cargar))));
        Controls.Add(Ui.Titulo("Reportes (solo datos generales, sin nombres de niños)"));
    }

    // Acceso rápido: pone el período en «los últimos N días» y genera el reporte en seguida.
    void Rango(int dias)
    {
        // El período termina hoy y empieza N días antes: Desde = hoy − N.
        dtpDesde.Value = DateTime.Today.AddDays(-dias);
        dtpHasta.Value = DateTime.Today;
        // Se vuelve a calcular el reporte con las fechas nuevas.
        Cargar();
    }

    // Calcula el resumen del período: niños inscritos, asistencias, promedio por día, pagos y monto cobrado,
    // donaciones y productos dados de baja por vencimiento.
    //
    // ── SOLUCIÓN MATEMÁTICA DE ESTE REPORTE ─────────────────────────────────────────────────────────────────────────
    // Datos:  I = niños inscritos (activos)             D = días del período en que hubo al menos una asistencia
    //         p(d) = niños presentes el día d           Q = cuota por comida (Bs 2)
    // Fórmulas (todas son sumas, productos y divisiones):
    //   1) Asistencias del período:   A = p(1) + p(2) + … + p(D)                  (suma de los presentes de cada día)
    //   2) Promedio por día:          P = A ÷ D                                   (si D = 0 se muestra 0: no se divide)
    //   3) Porcentaje de un día:      %(d) = p(d) ÷ I × 100                       (si I = 0 se muestra 0)
    //   4) Monto cobrado:             M = suma de los montos de los pagos del período; cada pago vale n × Q
    // Ejemplo con I = 20 y tres días con asistencia (12, 15 y 18 niños):
    //   A = 12 + 15 + 18 = 45        D = 3        P = 45 ÷ 3 = 15 niños por día
    //   %(1) = 12 ÷ 20 × 100 = 60 %      %(2) = 75 %      %(3) = 90 %
    // OJO: «D» cuenta solo los días con asistencia. Los días sin atención (domingos, feriados) no bajan el promedio.
    // ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────
    public override void Cargar() => Ui.Seguro(() =>
    {
        // «d» y «h» son la fecha inicial y la final elegidas.
        DateTime d = dtpDesde.Value.Date, h = dtpHasta.Value.Date;

        // Revisión: si «Desde» queda después de «Hasta» el período no existe; se avisa y se detiene.
        if (d > h) { Ui.Error("La fecha «Desde» no puede ser posterior a «Hasta»."); return; }

        // Cada línea le hace una pregunta a la base y guarda el número: niños inscritos, asistencias, pagos, dinero
        // cobrado, donaciones y salidas por vencimiento.
        // «BETWEEN @d AND @h» significa «entre esas dos fechas».
        long inscritos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM nino WHERE activo = 1"));
        long asistencias = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM asistencia WHERE fecha BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long pagos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM pago WHERE fecha_pago BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        // IFNULL(SUM(...), 0): si no hubo pagos, la suma de «nada» es NULL; se cambia por 0 para poder mostrarla.
        decimal monto = Convert.ToDecimal(Db.Escalar("SELECT IFNULL(SUM(monto), 0) FROM pago WHERE fecha_pago BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long donaciones = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM donacion WHERE fecha_ingreso BETWEEN @d AND @h", ("@d", d), ("@h", h)));
        long vencidos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM salida_inventario WHERE motivo = 'vencido' AND fecha_salida BETWEEN @d AND @h", ("@d", d), ("@h", h)));

        // Tabla de asistencia por día: una fila por cada día con asistencia, con cuántos niños vinieron y qué
        // porcentaje de los inscritos representan.
        //   COUNT(*)  = p(d), los presentes de ese día.
        //   COUNT(*) * 100 / @ins  = p(d) ÷ I × 100  (fórmula 3).
        //   NULLIF(@ins, 0) cambia un 0 por «vacío»: así, si no hay inscritos, la división no falla y IFNULL deja 0.
        //   ROUND(..., 1) deja un solo decimal (por ejemplo 66,7 %).
        var dias = Db.Tabla(
            @"SELECT DATE_FORMAT(fecha, '%d/%m/%Y') AS Fecha, COUNT(*) AS Presentes,
                     IFNULL(ROUND(COUNT(*) * 100 / NULLIF(@ins, 0), 1), 0) AS Porcentaje
              FROM asistencia WHERE fecha BETWEEN @d AND @h
              GROUP BY fecha ORDER BY fecha",
            ("@ins", inscritos), ("@d", d), ("@h", h));
        // La tabla se muestra en pantalla.
        grid.DataSource = dias;

        // PROMEDIO POR DÍA (fórmula 2): P = A ÷ D.
        // «D» es el número de filas de la tabla de arriba (una fila = un día con asistencia).
        int diasConAsistencia = dias.Rows.Count;
        // Si D = 0 no se divide (daría error): el promedio se define como 0. «(decimal)» convierte el número a decimal
        // para que la división conserve los decimales (45 ÷ 4 = 11,25 y no 11).
        decimal promedio = diasConAsistencia > 0 ? (decimal)asistencias / diasConAsistencia : 0m;

        // Arma el texto del resumen que se ve arriba de la tabla. «0.##» muestra hasta 2 decimales sin ceros
        // sobrantes (15 se ve «15» y 11,25 se ve «11,25»); «0.00» siempre muestra 2 decimales (dinero).
        lblKpi.Text =
            $"Niños inscritos: {inscritos}      Asistencias en el período: {asistencias}      Promedio por día: {promedio:0.##}\n" +
            $"Pagos registrados: {pagos}      Monto cobrado: Bs {monto:0.00}\n" +
            $"Donaciones recibidas: {donaciones}      Salidas por vencimiento: {vencidos}";
    });
}
