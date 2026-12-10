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

    // Lee una imagen incrustada en el programa. «nombre» es el nombre con el que se registró en ComedorSantaAna.csproj
    // (etiqueta EmbeddedResource con LogicalName).
    static Image Leer(string nombre)
    {
        // Se abre el «flujo» de bytes de la imagen que viaja dentro del .exe. «using» lo cierra solo al terminar.
        using Stream flujo = Assembly.GetExecutingAssembly().GetManifestResourceStream(nombre);
        // Si la imagen no está (por ejemplo, se olvidó la etiqueta en el .csproj), no se rompe el programa: se devuelve
        // «nada» y las ventanas simplemente no muestran el logo.
        if (flujo == null) return null;
        // Se decodifica la imagen y luego se COPIA a un Bitmap nuevo. La copia ya no depende del flujo, que se cierra
        // al salir; sin este paso Windows podría fallar al dibujarla más tarde.
        using var original = Image.FromStream(flujo);
        return new Bitmap(original);
    }

    // Logo completo: el ícono de la casa más la palabra SISCOMI (formato horizontal). Se usa en la ventana de ingreso.
    // «??=» significa: «si todavía está vacío, léelo ahora; si ya estaba cargado, úsalo tal cual».
    public static Image Completo => completo ??= Leer("logo-siscomi.png");

    // Solo el ícono cuadrado (casa, cubiertos y plato). Se usa en la barra superior de la ventana principal.
    public static Image Icono => icono ??= Leer("logo-icono.png");

    // Ícono pequeño que Windows muestra en la esquina de la ventana y en la barra de tareas.
    public static Icon IconoVentana
    {
        get
        {
            // Solo se lee la primera vez; después se reutiliza.
            if (iconoVentana == null)
            {
                using Stream flujo = Assembly.GetExecutingAssembly().GetManifestResourceStream("icono.ico");
                // El archivo .ico trae varios tamaños (16 a 256 px); Windows escoge el que mejor se vea.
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
        // Estas banderas hacen que el control se dibuje a sí mismo, sin parpadeos, y que pueda tener fondo
        // transparente (así las esquinas redondeadas dejan ver el color de la ventana).
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    // Windows llama a esta función cada vez que hay que dibujar el cuadro.
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        // Bordes suaves (sin dientes de sierra) y el mejor método de reducción de imágenes.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        // Se pinta el cuadro blanco de esquinas redondeadas (la función RutaRedondeada está en Ui.cs).
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var ruta = Ui.RutaRedondeada(rect, Radio);
        using var blanco = new SolidBrush(Color.White);
        g.FillPath(blanco, ruta);

        // Si no hay imagen (no se pudo cargar), se queda el cuadro blanco y no se dibuja nada más.
        if (Imagen == null) return;

        // Zona útil: el cuadro menos el margen por los cuatro lados.
        var zona = new Rectangle(Margen, Margen, Width - 2 * Margen, Height - 2 * Margen);

        // PROPORCIÓN: para no deformar el logo, se reduce con UNA sola escala para el ancho y el alto.
        //   escala = menor( ancho_zona / ancho_imagen ,  alto_zona / alto_imagen )
        // Ejemplo: zona 260×66 e imagen 977×269 → 260/977 = 0,266 y 66/269 = 0,245 → escala = 0,245 (la menor),
        // y el logo queda de 239×66 px: cabe completo y conserva su forma.
        float escala = Math.Min((float)zona.Width / Imagen.Width, (float)zona.Height / Imagen.Height);
        int ancho = (int)(Imagen.Width * escala);
        int alto = (int)(Imagen.Height * escala);

        // CENTRADO: se reparte el espacio sobrante por igual a ambos lados: x = x_zona + (ancho_zona − ancho)/2.
        int x = zona.X + (zona.Width - ancho) / 2;
        int y = zona.Y + (zona.Height - alto) / 2;

        // «TileFlipXY» evita una finísima línea clara que a veces aparece en los bordes al reducir imágenes.
        using var atributos = new ImageAttributes();
        atributos.SetWrapMode(WrapMode.TileFlipXY);
        g.DrawImage(Imagen, new Rectangle(x, y, ancho, alto), 0, 0, Imagen.Width, Imagen.Height, GraphicsUnit.Pixel, atributos);
    }
}
