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

// Esta clase es el puente con la base de datos: todas las pantallas le piden aquí los datos, y gracias a ella el resto
// del programa no necesita saber cómo se conecta.
/// <summary>Conexión y consultas a MySQL/MariaDB (por defecto, el servidor de XAMPP).</summary>
public static class Db
{
    // >>> VALORES POR DEFECTO DE XAMPP. Cámbialos solo si tu instalación es distinta <<<
    // Estos cinco datos le dicen al programa a qué base de datos conectarse:
    // Servidor = en qué computadora está («localhost» significa esta misma), Puerto = por qué «puerta» responde,
    // BaseDatos = cómo se llama, y Usuario / Clave = con qué credenciales entrar. Se escriben una sola vez aquí.
    const string Servidor  = "localhost";
    const int    Puerto    = 3306;              // En el panel de XAMPP, columna "Port(s)" de MySQL
    const string BaseDatos = "comedor_santa_ana";
    const string Usuario   = "root";
    const string Clave     = "";                // XAMPP instala root SIN contraseña

    // Junta los datos anteriores en una sola «dirección de conexión» que entiende MySQL.
    public static readonly string Cadena =
        $"Server={Servidor};Port={Puerto};Database={BaseDatos};Uid={Usuario};Pwd={Clave};" +
        // Opciones extra de la conexión:
        //   CharSet=utf8mb4 permite guardar tildes y «ñ» sin que se deformen.
        //   SslMode=Disabled evita cifrar una conexión que ocurre dentro de la misma computadora.
        //   ConnectionTimeout=5 hace que, si MySQL no responde, el programa se rinda a los 5 segundos en lugar de
        // quedarse colgado.
        "CharSet=utf8mb4;SslMode=Disabled;ConnectionTimeout=5;";

    // Abre la conexión con la base de datos. Si MySQL está apagado o falla, avisa con un mensaje claro en vez de
    // cerrar el programa.
    public static MySqlConnection Abrir()
    {
        // Se crea la conexión (todavía cerrada) con los datos de arriba.
        var cn = new MySqlConnection(Cadena);
        try
        {
            // Aquí se abre de verdad la conexión. Si MySQL está apagado, falla justo en esta línea y el programa salta
            // al bloque «catch» de más abajo.
            cn.Open();

            // La base se creó con utf8mb4_unicode_ci, pero el conector usa utf8mb4_general_ci por defecto.
            // Alinear la sesión evita el error "Illegal mix of collations".
            using (var cmd = new MySqlCommand("SET NAMES utf8mb4 COLLATE utf8mb4_unicode_ci", cn))
                cmd.ExecuteNonQuery();

            // Si todo salió bien, se entrega la conexión lista para usar.
            return cn;
        }
        // Si algo falló al conectar, se cae aquí: se cierra la conexión a medias y se lanza un error con un mensaje
        // explicado en palabras claras (ver «Explicar»).
        catch (MySqlException ex)
        {
            cn.Dispose();
            throw new Exception(Explicar(ex), ex);
        }
    }

    // Cada número es el código con que MySQL identifica un problema:
    //   1042 (o 0) = no se pudo llegar al servidor, casi siempre porque MySQL está apagado.
    //   1045 = usuario o contraseña de la base incorrectos.
    //   1049 = la base de datos no existe.
    // Para cualquier otro código se muestra el texto original del error.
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
    // Gracias a esto nadie puede colar órdenes maliciosas (inyección SQL).
    static MySqlCommand Crear(MySqlConnection cn, MySqlTransaction tx, string sql, (string, object)[] p)
    {
        // Se crea la «orden» que se enviará a la base: el texto SQL, la conexión y (si la hay) la transacción.
        var cmd = new MySqlCommand(sql, cn, tx);
        // Por cada valor recibido se agrega un parámetro. Por ejemplo, «@u» dentro del SQL se reemplaza por lo que
        // escribió la persona.
        // «valor ?? DBNull.Value» quiere decir: si el valor está vacío (null), se guarda «vacío» en la base.
        foreach (var (nombre, valor) in p)
            cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
        return cmd;
    }

    /// <summary>SELECT que devuelve una tabla.</summary>
    public static DataTable Tabla(string sql, params (string, object)[] p)
    {
        // «using» asegura que la conexión se cierre sola al terminar, incluso si hubo un error; así no quedan
        // conexiones abiertas gastando recursos.
        using var cn = Abrir();
        using var cmd = Crear(cn, null, sql, p);
        var dt = new DataTable();
        // El «adaptador» ejecuta la consulta y llena una tabla en memoria (DataTable) con todas las filas encontradas,
        // lista para mostrarse en pantalla.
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
        // Devuelve el número (id) que la base asignó al registro recién creado. Sirve, por ejemplo, para saber a qué
        // pago pertenecen unas asistencias.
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
        // «ExecuteScalar» devuelve solo la primera celda del resultado, por ejemplo el número que entrega un COUNT(*)
        // (una cuenta).
        return cmd.ExecuteScalar();
    }
}

// Los tres tipos de personas que pueden usar el sistema. Cada una verá solo las pestañas que le corresponden.
public static class Roles
{
    // Cada texto es idéntico al que está guardado en la base de datos (columna «rol» de la tabla «usuario»). Se
    // definen aquí para no escribirlos a mano en cada pantalla y evitar errores de tipeo.
    public const string Admin = "administrador";
    public const string Asis  = "encargado_asistencia";
    public const string Inv   = "encargado_inventario";
}

/// <summary>Datos del usuario que inició sesión.</summary>
public static class Sesion
{
    // Estos tres datos se llenan al ingresar (en FrmLogin) y se leen desde todo el programa:
    // Id para anotar quién registra cada cosa, Nombre para mostrarlo arriba a la derecha y Rol para decidir qué
    // pestañas puede ver.
    public static int Id;
    public static string Nombre;
    public static string Rol;

    // Convierte el nombre interno del rol en un texto legible para mostrar en pantalla.
    public static string RolTexto => Rol switch
    {
        // «switch» elige el texto según el rol, como una tabla de equivalencias entre el nombre interno y el nombre en
        // español.
        Roles.Admin => "Administrador",
        Roles.Asis  => "Encargado de asistencia",
        Roles.Inv   => "Encargado de inventario",
        _ => Rol
    };
}

// Aquí se protegen las contraseñas: nunca se guardan tal cual, sino convertidas en un código que no se puede deshacer.
public static class Seguridad
{
    // ── SOLUCIÓN MATEMÁTICA DE LA CONTRASEÑA ─────────────────────────────────────────────────────────────────────────
    // Se aplica una función «hash»: h = SHA-256(clave). Entra un texto de cualquier largo y sale SIEMPRE un número de
    // 256 bits, que se escribe con 64 símbolos hexadecimales (256 bits ÷ 4 bits por símbolo = 64).
    //   · Es determinista: la misma clave siempre da el mismo h, por eso se puede comparar h(escrita) = h(guardada).
    //   · Es de un solo sentido: de h no se puede recuperar la clave; solo se puede probar claves y comparar.
    //   · Efecto avalancha: cambiar una sola letra de la clave cambia el h por completo.
    // ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────
    // Mismo cálculo que SHA2(clave, 256) de MySQL (hex en minúsculas)
    // SHA-256 convierte cualquier texto en un código de 64 letras y números. Es de un solo sentido: del código no se
    // puede recuperar la contraseña.
    // Al ingresar, lo que la persona escribe se convierte igual y se compara con el código guardado en la base.
    // «ToLowerInvariant» deja las letras en minúscula para que coincida exactamente con el cálculo de MySQL.
    public static string Sha256(string texto) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto))).ToLowerInvariant();

    /// <summary>Política de contraseñas para cuentas nuevas. Devuelve null si es válida, o el motivo del rechazo.</summary>
    public static string ValidarClave(string clave)
    {
        // Esta función revisa si una contraseña es segura. Cada línea comprueba una regla: al menos 8 caracteres, una
        // mayúscula, una minúscula, un número y un símbolo.
        // Si una regla falla, devuelve el motivo; si todas se cumplen, «return null» significa «no hay ningún
        // problema».
        // (Esta regla estricta está preparada, pero hoy la pantalla de Usuarios solo exige 6 caracteres.)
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
    // La cuota es el precio de cada comida. Está en un solo lugar: si el precio cambia, se corrige aquí y todo el
    // programa se actualiza.
    public const decimal Cuota = 2m; // Bs por comida (RN3)

    // Recibe: el niño (idNino), la lista de asistencias que se van a cobrar (idsAsistencia) y la modalidad (diario,
    // semanal o mensual).
    /// <summary>Registra un pago y lo vincula con las asistencias indicadas (todo o nada).</summary>
    public static void Cobrar(int idNino, List<int> idsAsistencia, string modalidad)
    {
        // Paso 1: revisa que se haya elegido al menos un día de asistencia para cobrar.
        if (idsAsistencia.Count == 0) throw new Exception("Selecciona al menos una asistencia.");
        // Convierte la lista de números en un texto como «4,5,6» para usarlo dentro de la consulta. Es seguro porque
        // solo contiene números.
        string lista = string.Join(",", idsAsistencia); // son enteros: no hay riesgo de inyección

        // Se abre la conexión con la base (y se cerrará sola al terminar).
        using var cn = Db.Abrir();
        // Inicia una «transacción»: o se guarda el cobro completo o no se guarda nada, así nunca queda un pago a
        // medias.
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
            // Si la cantidad encontrada no coincide con la cantidad elegida, significa que alguna asistencia ya fue
            // cobrada o es de otro niño: se detiene todo con un aviso.
            if (validas != idsAsistencia.Count)
                throw new Exception("Alguna asistencia ya fue cobrada o no pertenece a ese niño.");

            // ── SOLUCIÓN MATEMÁTICA DEL COBRO ───────────────────────────────────────────────────────────────────────
            // Datos:  n = cantidad de asistencias elegidas (idsAsistencia.Count)      Q = Cuota = Bs 2 por comida
            // Fórmula:  monto del pago = n × Q          y cada asistencia pagada aporta  monto_aplicado = Q
            // Comprobación (debe cumplirse siempre):  Q + Q + … + Q   (n veces)  =  n × Q  =  monto del pago
            // Ejemplos:  una semana con 5 asistencias → 5 × 2 = Bs 10      un mes con 18 asistencias → 18 × 2 = Bs 36
            // Sin doble cobro: el paso 2 exige validas = n, es decir, cada asistencia puede pertenecer a UN solo pago.
            // «decimal» (y no «double») guarda el dinero en base 10, así que Bs 0,10 + Bs 0,20 da exactamente Bs 0,30.
            // ────────────────────────────────────────────────────────────────────────────────────────────────────────
            // Paso 3: guarda el pago. El monto es la cantidad de días multiplicada por la cuota de Bs 2.
            // «CURDATE()» es la fecha de hoy según la base de datos. Al guardar el pago, la base devuelve su número
            // (idPago), que se usa en el paso siguiente.
            long idPago = Db.Ejecutar(cn, tx,
                "INSERT INTO pago (id_nino, id_usuario, fecha_pago, monto, modalidad) VALUES (@n, @u, CURDATE(), @m, @mod)",
                ("@n", idNino), ("@u", Sesion.Id), ("@m", idsAsistencia.Count * Cuota), ("@mod", modalidad));

            // Paso 4: anota qué días quedaron pagados con este pago.
            foreach (int ida in idsAsistencia)
                Db.Ejecutar(cn, tx,
                    "INSERT INTO pago_asistencia (id_pago, id_asistencia, monto_aplicado) VALUES (@p, @a, @m)",
                    ("@p", idPago), ("@a", ida), ("@m", Cuota));

            // Todo salió bien: se confirma y queda guardado definitivamente.
            tx.Commit();
        }
        catch
        {
            // Algo falló: se deshace todo lo hecho y se vuelve a mostrar el error.
            tx.Rollback();
            // «throw;» vuelve a lanzar el mismo error para que la pantalla lo muestre en un aviso.
            throw;
        }
    }
}

// Revisa lo que escribe la persona antes de guardarlo y rechaza símbolos raros, para evitar datos incorrectos o
// peligrosos.
/// <summary>Validaciones de datos antes de guardar (devuelven el mensaje de error, o null si todo está bien).</summary>
public static class Validar
{
    // Reglas de escritura permitida: nombres con letras y tildes; usuario con letras, números, punto y guiones.
    // «\p{L}» significa «cualquier letra» (con tilde o ñ); lo que va entre corchetes es el conjunto permitido; «*»
    // significa «cualquier cantidad de veces»; «^» y «$» marcan el inicio y el final del texto, así toda la palabra
    // debe cumplir la regla.
    static readonly Regex ReNombre  = new Regex(@"^\p{L}[\p{L} .'’-]*$");
    static readonly Regex ReUsuario = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._-]*$");

    /// <summary>Nombres y apellidos: solo letras (con tildes y ñ), espacios, punto, apóstrofo y guion.</summary>
    public static string Nombre(string etiqueta, string valor, int max, bool obligatorio = true)
    {
        // Se quitan los espacios sobrantes al inicio y al final; si no se escribió nada (null), se trata como texto
        // vacío.
        valor = (valor ?? "").Trim();
        // Si está vacío: es un error cuando el dato es obligatorio; si es opcional (como el apellido materno) no hay
        // problema y se devuelve null.
        if (valor == "") return obligatorio ? $"Falta completar «{etiqueta}»." : null;
        // Revisa el largo mínimo: al menos 2 letras.
        if (valor.Length < 2) return $"«{etiqueta}» debe tener al menos 2 letras.";
        // Revisa el largo máximo, que depende de cuánto admite cada columna de la base de datos.
        if (valor.Length > max) return $"«{etiqueta}» no puede tener más de {max} caracteres.";
        // «IsMatch» compara lo escrito con la regla definida arriba. Si hay números o símbolos raros, se rechaza.
        if (!ReNombre.IsMatch(valor)) return $"«{etiqueta}» solo admite letras, espacios, punto, apóstrofo y guion (sin números ni símbolos).";
        return null;
    }

    /// <summary>Nombre de usuario: 4 a 30 caracteres, solo letras, números, punto, guion y guion bajo.</summary>
    public static string Usuario(string valor)
    {
        valor = (valor ?? "").Trim();
        // Mismas ideas que en «Nombre», pero con las reglas del usuario: de 4 a 30 caracteres, solo letras, números,
        // punto, guion y guion bajo.
        if (valor == "") return "Falta completar «Usuario».";
        if (valor.Length < 4) return "«Usuario» debe tener al menos 4 caracteres.";
        if (valor.Length > 30) return "«Usuario» no puede tener más de 30 caracteres.";
        if (!ReUsuario.IsMatch(valor)) return "«Usuario» solo admite letras, números, punto, guion y guion bajo (sin espacios ni símbolos).";
        return null;
    }
}
