using MySqlConnector;

// Struct que se encarga solo de hablar con la tabla `nino`.
public struct RepositorioNinos
{
    private readonly string _cadenaConexion;

    public RepositorioNinos(ConexionBD conexion)
    {
        _cadenaConexion = conexion.CadenaConexion();
    }

    // Inserta un niño y devuelve el id que le asignó MySQL.
    public int Registrar(Nino nino)
    {
        using var conexion = new MySqlConnection(_cadenaConexion);
        conexion.Open();

        const string sql =
            "INSERT INTO nino (nombre, apellido, id_usuario) VALUES (@nombre, @apellido, @idUsuario)";

        using var cmd = new MySqlCommand(sql, conexion);
        cmd.Parameters.AddWithValue("@nombre", nino.Nombre);
        cmd.Parameters.AddWithValue("@apellido", nino.Apellido);
        cmd.Parameters.AddWithValue("@idUsuario", nino.IdUsuario);
        cmd.ExecuteNonQuery();

        return (int)cmd.LastInsertedId;
    }

    // Devuelve todos los niños registrados.
    public List<Nino> Listar()
    {
        var lista = new List<Nino>();

        using var conexion = new MySqlConnection(_cadenaConexion);
        conexion.Open();

        const string sql =
            "SELECT id_nino, nombre, apellido, id_usuario FROM nino ORDER BY id_nino";

        using var cmd = new MySqlCommand(sql, conexion);
        using var lector = cmd.ExecuteReader();

        while (lector.Read())
        {
            lista.Add(new Nino(
                lector.GetInt32("id_nino"),
                lector.GetString("nombre"),
                lector.GetString("apellido"),
                lector.GetInt32("id_usuario")));
        }

        return lista;
    }
}
