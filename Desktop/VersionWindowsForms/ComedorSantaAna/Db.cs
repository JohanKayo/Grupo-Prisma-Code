using System.Data;
using System.Security.Cryptography;
using System.Text;
using MySql.Data.MySqlClient;

namespace ComedorSantaAna;

/// <summary>Conexión y consultas a MySQL (la misma base que creaste en Workbench).</summary>
public static class Db
{
    // >>> CAMBIA AQUÍ si tu puerto, usuario o contraseña son distintos <<<
    public const string Cadena =
        "Server=localhost;Port=3306;Database=comedor_santa_ana;Uid=root;Pwd=JonasVillca#7412;CharSet=utf8mb4;";

    public static MySqlConnection Abrir()
    {
        var cn = new MySqlConnection(Cadena);
        cn.Open();
        return cn;
    }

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

    public static object Escalar(MySqlConnection cn, MySqlTransaction tx, string sql, params (string, object)[] p)
    {
        using var cmd = Crear(cn, tx, sql, p);
        return cmd.ExecuteScalar();
    }
}

public static class Roles
{
    public const string Admin = "administrador";
    public const string Asis  = "encargado_asistencia";
    public const string Inv   = "encargado_inventario";
}

/// <summary>Datos del usuario que inició sesión.</summary>
public static class Sesion
{
    public static int Id;
    public static string Nombre;
    public static string Rol;

    public static string RolTexto => Rol switch
    {
        Roles.Admin => "Administrador",
        Roles.Asis  => "Encargado de asistencia",
        Roles.Inv   => "Encargado de inventario",
        _ => Rol
    };
}

public static class Seguridad
{
    // Mismo cálculo que SHA2(clave, 256) de MySQL (hex en minúsculas)
    public static string Sha256(string texto) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto))).ToLowerInvariant();
}

public static class Servicios
{
    public const decimal Cuota = 2m; // Bs por comida (RN3)

    /// <summary>Registra un pago y lo vincula con las asistencias indicadas (todo o nada).</summary>
    public static void Cobrar(int idNino, List<int> idsAsistencia, string modalidad)
    {
        if (idsAsistencia.Count == 0) throw new Exception("Selecciona al menos una asistencia.");
        string lista = string.Join(",", idsAsistencia); // son enteros: no hay riesgo de inyección

        using var cn = Db.Abrir();
        using var tx = cn.BeginTransaction();
        try
        {
            long validas = Convert.ToInt64(Db.Escalar(cn, tx,
                $@"SELECT COUNT(*) FROM asistencia a
                   WHERE a.id_nino = @n AND a.id_asistencia IN ({lista})
                     AND NOT EXISTS (SELECT 1 FROM pago_asistencia pa WHERE pa.id_asistencia = a.id_asistencia)",
                ("@n", idNino)));
            if (validas != idsAsistencia.Count)
                throw new Exception("Alguna asistencia ya fue cobrada o no pertenece a ese niño.");

            long idPago = Db.Ejecutar(cn, tx,
                "INSERT INTO pago (id_nino, id_usuario, fecha_pago, monto, modalidad) VALUES (@n, @u, CURDATE(), @m, @mod)",
                ("@n", idNino), ("@u", Sesion.Id), ("@m", idsAsistencia.Count * Cuota), ("@mod", modalidad));

            foreach (int ida in idsAsistencia)
                Db.Ejecutar(cn, tx,
                    "INSERT INTO pago_asistencia (id_pago, id_asistencia, monto_aplicado) VALUES (@p, @a, @m)",
                    ("@p", idPago), ("@a", ida), ("@m", Cuota));

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}
