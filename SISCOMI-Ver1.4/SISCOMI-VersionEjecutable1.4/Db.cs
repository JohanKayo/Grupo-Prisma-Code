// ARCHIVO: Db.cs
// Aquí viven las piezas que el resto del programa necesita en todas partes:
//   · Db: la conexión con la base de datos y las formas de pedirle o guardarle datos.
//   · Roles y Sesion: los tipos de usuario y quién ingresó.
//   · Seguridad: la protección de las contraseñas.
//   · Servicios: el cobro de pagos (varios pasos que deben guardarse juntos).
//   · Validar: la revisión de lo que se escribe antes de guardarlo.
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MySql.Data.MySqlClient;

namespace ComedorSantaAna;

/// <summary>Conexión y consultas a MySQL/MariaDB (por defecto, el servidor de XAMPP).</summary>
public static class Db
{
    // >>> VALORES POR DEFECTO DE XAMPP. Cámbialos solo si tu instalación es distinta <<<
    // Servidor y Puerto indican dónde responde MySQL; BaseDatos es su nombre; Usuario y Clave, con qué credenciales entrar.
    const string Servidor  = "localhost";
    const int    Puerto    = 3306;              // En el panel de XAMPP, columna "Port(s)" de MySQL
    const string BaseDatos = "comedor_santa_ana";
    const string Usuario   = "root";
    const string Clave     = "";                // XAMPP instala root SIN contraseña

    // Junta los datos anteriores en una sola «dirección de conexión» que entiende MySQL.
    public static readonly string Cadena =
        $"Server={Servidor};Port={Puerto};Database={BaseDatos};Uid={Usuario};Pwd={Clave};" +
        "CharSet=utf8mb4;SslMode=Disabled;ConnectionTimeout=5;";

    // Abre la conexión con la base de datos. Si MySQL está apagado o falla, avisa con un mensaje claro en vez de
    // cerrar el programa.
    public static MySqlConnection Abrir()
    {
        var cn = new MySqlConnection(Cadena);
        try
        {
            cn.Open();

            using (var cmd = new MySqlCommand("SET NAMES utf8mb4 COLLATE utf8mb4_unicode_ci", cn))
                cmd.ExecuteNonQuery();

            return cn;
        }
        catch (MySqlException ex)
        {
            cn.Dispose();
            throw new Exception(Explicar(ex), ex);
        }
    }

    /// <summary>Traduce los errores típicos de conexión a mensajes que se entienden.</summary>
    static string Explicar(MySqlException ex) => ex.Number switch
    {
        0 or 1042 =>
            $"No se pudo conectar a MySQL en {Servidor}:{Puerto}.\n\n" +
            "Abre el Panel de control de XAMPP y pulsa 'Start' en MySQL. " +
            "Si el puerto que muestra no es " + Puerto + ", cámbialo en Db.cs.",
        1045 =>
            $"MySQL rechazó el usuario '{Usuario}' o su contraseña.\n\n" +
            "XAMPP trae 'root' sin contraseña. Si le pusiste una, escríbela en Db.cs.",
        1049 =>
            $"La base '{BaseDatos}' no existe en este servidor.\n\n" +
            "Importa BDProyectoIntegrador.sql en el MySQL de XAMPP (por ejemplo, con DBeaver).",
        _ => ex.Message
    };

    // Prepara una consulta y le pega los valores como «parámetros» en lugar de escribirlos dentro del texto SQL.
    static MySqlCommand Crear(MySqlConnection cn, MySqlTransaction tx, string sql, (string, object)[] p)
    {
        var cmd = new MySqlCommand(sql, cn, tx);
        foreach (var (nombre, valor) in p)
            cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
        return cmd;
    }

    /// <summary>SELECT que devuelve una tabla.</summary>
    public static DataTable Tabla(string sql, params (string, object)[] p)
    {
        using var cn = Abrir();
        using var cmd = Crear(cn, null, sql, p);
        var dt = new DataTable();
        new MySqlDataAdapter(cmd).Fill(dt);
        return dt;
    }

    /// <summary>INSERT / UPDATE / DELETE. Devuelve el último id insertado.</summary>
    public static long Ejecutar(string sql, params (string, object)[] p)
    {
        using var cn = Abrir();
        return Ejecutar(cn, null, sql, p);
    }

    // Lo mismo que la anterior, pero dentro de una «transacción»: varias operaciones que se guardan juntas o no se
    // guarda ninguna.
    public static long Ejecutar(MySqlConnection cn, MySqlTransaction tx, string sql, params (string, object)[] p)
    {
        using var cmd = Crear(cn, tx, sql, p);
        cmd.ExecuteNonQuery();
        return cmd.LastInsertedId;
    }

    /// <summary>SELECT que devuelve un solo valor (por ejemplo un COUNT).</summary>
    public static object Escalar(string sql, params (string, object)[] p)
    {
        using var cn = Abrir();
        return Escalar(cn, null, sql, p);
    }

    // Lo mismo que la anterior, pero dentro de una transacción.
    public static object Escalar(MySqlConnection cn, MySqlTransaction tx, string sql, params (string, object)[] p)
    {
        using var cmd = Crear(cn, tx, sql, p);
        return cmd.ExecuteScalar();
    }
}

// Los tres tipos de personas que pueden usar el sistema. Cada una verá solo las pestañas que le corresponden.
public static class Roles
{
    // Cada texto es idéntico al guardado en la columna «rol» de la tabla «usuario».
    public const string Admin = "administrador";
    public const string Asis  = "encargado_asistencia";
    public const string Inv   = "encargado_inventario";
}

/// <summary>Datos del usuario que inició sesión.</summary>
public static class Sesion
{
    // Se llenan al ingresar (FrmLogin): Id anota quién registra, Nombre se muestra arriba y Rol decide las pestañas.
    public static int Id;
    public static string Nombre;
    public static string Rol;

    // Convierte el nombre interno del rol en un texto legible para mostrar en pantalla.
    public static string RolTexto => Rol switch
    {
        Roles.Admin => "Administrador",
        Roles.Asis  => "Encargado de asistencia",
        Roles.Inv   => "Encargado de inventario",
        _ => Rol
    };
}

// Protección de las contraseñas: nunca se guardan tal cual, sino como un código que no se puede deshacer.
public static class Seguridad
{
    // SOLUCIÓN MATEMÁTICA · Contraseña:  h = SHA-256(clave)  →  256 bits = 64 símbolos hexadecimales (256 ÷ 4 = 64).
    // Determinista (misma clave, mismo h), de un solo sentido (de h no se recupera la clave) y con efecto avalancha.
    // Mismo cálculo que SHA2(clave, 256) de MySQL (hex en minúsculas); al ingresar se compara con el código guardado.
    public static string Sha256(string texto) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto))).ToLowerInvariant();

    /// <summary>Política de contraseñas para cuentas nuevas. Devuelve null si es válida, o el motivo del rechazo.</summary>
    public static string ValidarClave(string clave)
    {
        if (clave.Length < 8) return "La contraseña debe tener al menos 8 caracteres.";
        if (!clave.Any(char.IsUpper)) return "La contraseña debe incluir al menos una letra mayúscula.";
        if (!clave.Any(char.IsLower)) return "La contraseña debe incluir al menos una letra minúscula.";
        if (!clave.Any(char.IsDigit)) return "La contraseña debe incluir al menos un número.";
        if (!clave.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c)))
            return "La contraseña debe incluir al menos un carácter especial (por ejemplo ! # $ % & * @ _ -).";
        return null;
    }
}

// Operaciones del negocio que combinan varios pasos en la base de datos.
public static class Servicios
{
    // La cuota (precio de cada comida) vive solo aquí: si cambia, se corrige en este lugar.
    public const decimal Cuota = 2m; // Bs por comida (RN3)

    /// <summary>Registra un pago y lo vincula con las asistencias indicadas (todo o nada).</summary>
    public static void Cobrar(int idNino, List<int> idsAsistencia, string modalidad)
    {
        // Paso 1: revisa que se haya elegido al menos un día de asistencia para cobrar.
        if (idsAsistencia.Count == 0) throw new Exception("Selecciona al menos una asistencia.");
        string lista = string.Join(",", idsAsistencia); // son enteros: no hay riesgo de inyección

        using var cn = Db.Abrir();
        using var tx = cn.BeginTransaction();
        try
        {
            // Paso 2: comprueba que esas asistencias sean del niño indicado y que nadie las haya cobrado antes (evita
            // cobrar dos veces el mismo día).
            long validas = Convert.ToInt64(Db.Escalar(cn, tx,
                $@"SELECT COUNT(*) FROM asistencia a
                   WHERE a.id_nino = @n AND a.id_asistencia IN ({lista})
                     AND NOT EXISTS (SELECT 1 FROM pago_asistencia pa WHERE pa.id_asistencia = a.id_asistencia)",
                ("@n", idNino)));
            if (validas != idsAsistencia.Count)
                throw new Exception("Alguna asistencia ya fue cobrada o no pertenece a ese niño.");

            // SOLUCIÓN MATEMÁTICA · Cobro:  monto del pago = n × Q   (n = asistencias elegidas, Q = Cuota = Bs 2).
            // Cada asistencia aporta monto_aplicado = Q;  sin doble cobro porque validas = n.
            // Ejemplo: 5 asistencias → 5 × 2 = Bs 10.

            // Paso 3: guarda el pago. El monto es la cantidad de días multiplicada por la cuota de Bs 2.
            long idPago = Db.Ejecutar(cn, tx,
                "INSERT INTO pago (id_nino, id_usuario, fecha_pago, monto, modalidad) VALUES (@n, @u, CURDATE(), @m, @mod)",
                ("@n", idNino), ("@u", Sesion.Id), ("@m", idsAsistencia.Count * Cuota), ("@mod", modalidad));

            // Paso 4: anota qué días quedaron pagados con este pago.
            foreach (int ida in idsAsistencia)
                Db.Ejecutar(cn, tx,
                    "INSERT INTO pago_asistencia (id_pago, id_asistencia, monto_aplicado) VALUES (@p, @a, @m)",
                    ("@p", idPago), ("@a", ida), ("@m", Cuota));

            tx.Commit();
        }
        catch
        {
            try { tx.Rollback(); } catch { }
            throw;
        }
    }
}

/// <summary>Validaciones de datos antes de guardar (devuelven el mensaje de error, o null si todo está bien).</summary>
public static class Validar
{
    // Reglas de escritura permitida: nombres con letras y tildes; usuario con letras, números, punto y guiones.
    static readonly Regex ReNombre  = new Regex(@"^\p{L}[\p{L} .'’-]*$");
    static readonly Regex ReUsuario = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._-]*$");

    /// <summary>Nombres y apellidos: solo letras (con tildes y ñ), espacios, punto, apóstrofo y guion.</summary>
    public static string Nombre(string etiqueta, string valor, int max, bool obligatorio = true)
    {
        valor = (valor ?? "").Trim();
        if (valor == "") return obligatorio ? $"Falta completar «{etiqueta}»." : null;
        if (valor.Length < 2) return $"«{etiqueta}» debe tener al menos 2 letras.";
        if (valor.Length > max) return $"«{etiqueta}» no puede tener más de {max} caracteres.";
        if (!ReNombre.IsMatch(valor)) return $"«{etiqueta}» solo admite letras, espacios, punto, apóstrofo y guion (sin números ni símbolos).";
        return null;
    }

    /// <summary>Nombre de usuario: 4 a 30 caracteres, solo letras, números, punto, guion y guion bajo.</summary>
    public static string Usuario(string valor)
    {
        valor = (valor ?? "").Trim();
        if (valor == "") return "Falta completar «Usuario».";
        if (valor.Length < 4) return "«Usuario» debe tener al menos 4 caracteres.";
        if (valor.Length > 30) return "«Usuario» no puede tener más de 30 caracteres.";
        if (!ReUsuario.IsMatch(valor)) return "«Usuario» solo admite letras, números, punto, guion y guion bajo (sin espacios ni símbolos).";
        return null;
    }
}
