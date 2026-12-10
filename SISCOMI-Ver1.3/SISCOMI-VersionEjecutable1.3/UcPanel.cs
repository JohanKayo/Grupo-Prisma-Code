// ARCHIVO: UcPanel.cs
// La pestaña «Panel», que es la pantalla de inicio: muestra seis tarjetas con números clave (niños, presentes hoy,
// dinero por cobrar y cobrado,
// lotes en existencia y lotes en alerta) y una tabla con los productos vencidos o por vencer.
using System.Drawing.Drawing2D;

namespace ComedorSantaAna;

// Pantalla de inicio: resume el estado del comedor con tarjetas de números y una lista de productos vencidos o por
// vencer.
public class UcPanel : UcBase
{
    // Cada «val...» es el número grande de una tarjeta; se llenan al cargar la pantalla.
    readonly Label valNinos = CrearValor();
    readonly Label valHoy = CrearValor();
    readonly Label valPorCobrar = CrearValor();
    readonly Label valCobrado = CrearValor();
    readonly Label valLotes = CrearValor();
    readonly Label valAlertas = CrearValor();

    readonly FlowLayoutPanel panelCards = new FlowLayoutPanel
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Padding = new Padding(24, 6, 24, 14),
        WrapContents = true
    };

    readonly Label lblAlertas = new Label
    {
        Text = "Alertas de vencimiento",
        Dock = DockStyle.Top,
        Height = 40,
        Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
        ForeColor = Color.White,
        Padding = new Padding(24, 8, 0, 4)
    };

    readonly Panel contenedorTabla = new Panel
    {
        Dock = DockStyle.Fill,
        Padding = new Padding(24, 4, 24, 24)
    };

    readonly DataGridView grid = Ui.Grid();

    // Esta parte arma la pantalla: las seis tarjetas, la tabla de alertas y el título.
    public UcPanel()
    {
        // Cada línea agrega una tarjeta, indicando qué número muestra y cuál es su título.
        panelCards.Controls.Add(CrearTarjeta(valNinos, "Niños registrados"));
        panelCards.Controls.Add(CrearTarjeta(valHoy, "Presentes hoy"));
        panelCards.Controls.Add(CrearTarjeta(valPorCobrar, "Por cobrar"));
        panelCards.Controls.Add(CrearTarjeta(valCobrado, "Total cobrado"));
        panelCards.Controls.Add(CrearTarjeta(valLotes, "Lotes con existencias"));
        panelCards.Controls.Add(CrearTarjeta(valAlertas, "Lotes en alerta"));

        // Le avisa a la tabla que, al dibujar sus celdas, use la función especial «PintarEstadoInsignia» (la de las
        // etiquetas de colores).
        grid.CellPainting += PintarEstadoInsignia;

        var marcoTabla = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Ui.TarjetaFondo,
            Padding = new Padding(1)
        };
        marcoTabla.Controls.Add(grid);
        contenedorTabla.Controls.Add(marcoTabla);

        // Se acomodan los bloques en la pantalla. El orden en que se agregan define su posición: lo último que se
        // agrega (el título) queda arriba de todo.
        Controls.Add(contenedorTabla);
        Controls.Add(lblAlertas);
        Controls.Add(panelCards);
        Controls.Add(Ui.Titulo("Panel"));
    }

    // Crea el número grande que va dentro de cada tarjeta.
    static Label CrearValor() => new Label
    {
        Text = "0",
        Font = new Font("Segoe UI", 22, FontStyle.Bold),
        ForeColor = Color.White,
        AutoSize = false,
        Location = new Point(16, 14),
        Size = new Size(165, 58)
    };

    // Crea una tarjeta: un recuadro con esquinas redondeadas, el número y su descripción.
    static Panel CrearTarjeta(Label lblValor, string titulo)
    {
        var card = new Panel
        {
            Size = new Size(195, 112),
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 14, 12)
        };

        // Dibuja el fondo de la tarjeta: un rectángulo de esquinas redondeadas con relleno y borde.
        card.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
            using var path = Ui.RutaRedondeada(rect, 12);
            using var brush = new SolidBrush(Ui.TarjetaFondo);
            using var pen = new Pen(Ui.TarjetaBorde, 1.3f);
            e.Graphics.FillPath(brush, path);
            e.Graphics.DrawPath(pen, path);
        };

        // La descripción de la tarjeta, en letra pequeña, debajo del número.
        var lblTitulo = new Label
        {
            Text = titulo,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Ui.TextoSuave,
            Location = new Point(16, 76),
            AutoSize = true
        };

        card.Controls.Add(lblValor);
        card.Controls.Add(lblTitulo);
        return card;
    }

    // Dibuja la columna ESTADO como una etiqueta de color: roja si el producto ya venció, naranja si está por vencer.
    void PintarEstadoInsignia(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        // Ignora el encabezado de la tabla y las celdas que no existen.
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        // Solo actúa en la columna ESTADO; las demás columnas se dibujan normalmente.
        if (grid.Columns[e.ColumnIndex].HeaderText != "ESTADO") return;

        // Primero se dibuja el fondo normal de la celda.
        e.PaintBackground(e.CellBounds, true);
        string texto = e.Value?.ToString() ?? "";
        if (!string.IsNullOrWhiteSpace(texto))
        {
            e.Graphics!.SmoothingMode = SmoothingMode.AntiAlias;
            // Elige el color de la etiqueta: rojo si el estado dice «Vencido»; naranja en los demás casos (por
            // vencer).
            Color colorBadge = texto.Contains("Vencido", StringComparison.OrdinalIgnoreCase)
                ? Ui.RojoAlerta
                : Ui.NaranjaAlerta;

            // Se calcula el rectángulo redondeado de la etiqueta, dentro de la celda...
            var badgeRect = new Rectangle(e.CellBounds.X + 10, e.CellBounds.Y + 9, 138, 24);
            using var path = Ui.RutaRedondeada(badgeRect, 11);
            using var brush = new SolidBrush(colorBadge);
            e.Graphics.FillPath(brush, path);

            // ...y se escribe encima el texto del estado, en blanco.
            TextRenderer.DrawText(
                e.Graphics,
                texto,
                new Font("Segoe UI", 8.5f, FontStyle.Bold),
                badgeRect,
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            );
        }
        // Avisa que la celda ya fue dibujada a mano, para que Windows no la dibuje otra vez encima.
        e.Handled = true;
    }

    // Consulta la base y actualiza números y tabla. Muestra solo lo que corresponde al rol:
    // quien lleva asistencia no ve inventario, y quien lleva inventario no ve cobros.
    //
    // ── SOLUCIÓN MATEMÁTICA DEL PANEL ───────────────────────────────────────────────────────────────────────────────
    // Todas las tarjetas son conteos (COUNT) o sumas (SUM) hechas por la base de datos:
    //   Niños registrados     = |{niños con activo = 1}|
    //   Presentes hoy         = |{asistencias con fecha = hoy}|
    //   Por cobrar            = S × Q        con S = asistencias sin pago asociado y Q = Bs 2
    //   Total cobrado         = Σ monto de todos los pagos
    //   Lotes con existencias = |{lotes con disponible > 0}|
    //   Lotes en alerta       = |{lotes con disponible > 0 y estado distinto de «Óptimo» y «Sin vencimiento»}|
    // Ejemplo: S = 7 asistencias sin pagar → Por cobrar = 7 × 2 = Bs 14,00.
    // Relación útil (en pagos hechos con este sistema): Total cobrado + Por cobrar = Q × (todas las asistencias), porque
    // cada asistencia está pagada (suma a «cobrado») o está pendiente (suma a «por cobrar»), nunca ambas.
    // ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────
    public override void Cargar() => Ui.Seguro(() =>
    {
        // Dos «interruptores» según el rol: quien lleva inventario no ve asistencia ni cobros; quien lleva asistencia
        // no ve inventario (el administrador ve ambos).
        bool verAsistencia = Sesion.Rol != Roles.Inv;
        bool verInventario = Sesion.Rol != Roles.Asis;

        if (verAsistencia)
        {
            // Cuenta los niños activos y las asistencias de hoy.
            long ninos = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM nino WHERE activo = 1"));
            long hoy = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM asistencia WHERE fecha = CURDATE()"));
            // Cuenta los días de asistencia aún sin cobrar; multiplicados por la cuota dan lo «por cobrar».
            long sinPago = Convert.ToInt64(Db.Escalar(
                @"SELECT COUNT(*) FROM asistencia a
                  WHERE NOT EXISTS (SELECT 1 FROM pago_asistencia pa WHERE pa.id_asistencia = a.id_asistencia)"));
            // Suma todo el dinero ya cobrado.
            decimal cobrado = Convert.ToDecimal(Db.Escalar("SELECT IFNULL(SUM(monto), 0) FROM pago"));

            valNinos.Text = ninos.ToString();
            valHoy.Text = hoy.ToString();
            // Los números se muestran con formato: «0.00» significa dos decimales (por ejemplo, Bs 12.00).
            valPorCobrar.Text = $"Bs {sinPago * Servicios.Cuota:0.00}";
            valCobrado.Text = $"Bs {cobrado:0.00}";
        }

        if (verInventario)
        {
            // Cuenta los lotes con existencias y cuántos están vencidos o por vencer.
            long lotes = Convert.ToInt64(Db.Escalar("SELECT COUNT(*) FROM vista_existencias WHERE cantidad_disponible > 0"));
            // Alertas = lotes con producto disponible cuyo estado no es «Óptimo» ni «Sin vencimiento»; es decir, los
            // vencidos, los que vencen hoy y los que vencen en 7 días o menos.
            long enAlerta = Convert.ToInt64(Db.Escalar(
                @"SELECT COUNT(*) FROM vista_existencias
                  WHERE cantidad_disponible > 0 AND estado NOT IN ('Optimo', 'Sin vencimiento')"));

            valLotes.Text = lotes.ToString();
            valAlertas.Text = enAlerta.ToString();
        }

        // Se oculta el título y la tabla de alertas a quienes no ven inventario.
        lblAlertas.Visible = verInventario;
        contenedorTabla.Visible = verInventario;

        if (verInventario)
        {
            // Llena la tabla con los productos vencidos o próximos a vencer, ordenados por fecha.
            grid.DataSource = Db.Tabla(
                @"SELECT producto AS PRODUCTO,
                         CONCAT(TRIM(TRAILING '.00' FROM CAST(cantidad_disponible AS CHAR)), ' ', unidad) AS DISPONIBLE,
                         DATE_FORMAT(fecha_vencimiento, '%d/%m/%Y') AS VENCE,
                         estado AS ESTADO
                  FROM vista_existencias
                  WHERE cantidad_disponible > 0 AND estado NOT IN ('Optimo', 'Sin vencimiento')
                  ORDER BY fecha_vencimiento");
        }
    });
}