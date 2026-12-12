// ARCHIVO: Logo.cs
// Aquí vive el logo de SISCOMI. Las imágenes viajan DENTRO del programa (como «recursos incrustados»), de modo que el
// .exe funciona en cualquier computadora sin necesidad de copiar carpetas de imágenes aparte.
// Contiene dos piezas:
//   · Logo: carga las imágenes una sola vez y las entrega a quien las pida.
//   · LogoTarjeta: un cuadro blanco de esquinas redondeadas que dibuja el logo bien centrado y sin deformarlo.
using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

namespace ComedorSantaAna;

// Entrega las imágenes del logo. Cada imagen se lee del programa la primera vez que se pide y se guarda para no
// volver a leerla.
public static class Logo
{
    // Aquí se guardan las imágenes ya cargadas. Al principio están vacías (null).
    static Image completo, icono;
    static Icon iconoVentana;

    // Lee una imagen incrustada en el programa. «nombre» es el nombre con el que se registró en
    // ComedorSantaAna.csproj (etiqueta EmbeddedResource con LogicalName).
    static Image Leer(string nombre)
    {
        using Stream flujo = Assembly.GetExecutingAssembly().GetManifestResourceStream(nombre);
        if (flujo == null) return null;
        using var original = Image.FromStream(flujo);
        return new Bitmap(original);
    }

    // Logo completo: el ícono de la casa más la palabra SISCOMI (formato horizontal). Se usa en la ventana de
    // ingreso.
    public static Image Completo => completo ??= Leer("logo-siscomi.png");

    // Solo el ícono cuadrado (casa, cubiertos y plato). Se usa en la barra superior de la ventana principal.
    public static Image Icono => icono ??= Leer("logo-icono.png");

    // Ícono pequeño que Windows muestra en la esquina de la ventana y en la barra de tareas.
    public static Icon IconoVentana
    {
        get
        {
            if (iconoVentana == null)
            {
                using Stream flujo = Assembly.GetExecutingAssembly().GetManifestResourceStream("icono.ico");
                if (flujo != null) iconoVentana = new Icon(flujo);
            }
            return iconoVentana;
        }
    }
}

// Cuadro blanco de esquinas redondeadas con una imagen en el centro. Se blanquea el fondo porque el ícono es verde
// oscuro y, sobre el fondo oscuro del programa, casi no se vería.
public class LogoTarjeta : Control
{
    // Imagen que se dibujará dentro del cuadro. [Browsable(false)] y lo siguiente evitan que el diseñador de Visual
    // Studio intente guardar la imagen dentro de un archivo .resx.
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image Imagen { get; set; }

    // Qué tan redondeadas son las esquinas (en píxeles) y cuánto espacio blanco queda entre el borde y la imagen.
    public int Radio { get; set; } = 14;
    public int Margen { get; set; } = 8;

    public LogoTarjeta()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    // Windows llama a esta función cada vez que hay que dibujar el cuadro.
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var ruta = Ui.RutaRedondeada(rect, Radio);
        using var blanco = new SolidBrush(Color.White);
        g.FillPath(blanco, ruta);

        if (Imagen == null) return;

        var zona = new Rectangle(Margen, Margen, Width - 2 * Margen, Height - 2 * Margen);

        float escala = Math.Min((float)zona.Width / Imagen.Width, (float)zona.Height / Imagen.Height);
        int ancho = (int)(Imagen.Width * escala);
        int alto = (int)(Imagen.Height * escala);

        int x = zona.X + (zona.Width - ancho) / 2;
        int y = zona.Y + (zona.Height - alto) / 2;

        using var atributos = new ImageAttributes();
        atributos.SetWrapMode(WrapMode.TileFlipXY);
        g.DrawImage(Imagen, new Rectangle(x, y, ancho, alto), 0, 0, Imagen.Width, Imagen.Height, GraphicsUnit.Pixel, atributos);
    }
}
