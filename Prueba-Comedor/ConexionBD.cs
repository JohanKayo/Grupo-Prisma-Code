// Struct con los datos de conexión. Los valores por defecto son los de XAMPP:
// servidor localhost, puerto 3306, usuario root y sin contraseña.
public struct ConexionBD
{
    public string Servidor;
    public int Puerto;
    public string BaseDatos;
    public string Usuario;
    public string Contrasena;

    public ConexionBD(string servidor, int puerto, string baseDatos, string usuario, string contrasena)
    {
        Servidor = servidor;
        Puerto = puerto;
        BaseDatos = baseDatos;
        Usuario = usuario;
        Contrasena = contrasena;
    }

    // Configuración típica de XAMPP.
    public static ConexionBD Xampp()
    {
        return new ConexionBD("localhost", 3306, "comedor_santa_ana", "root", "");
    }

    public string CadenaConexion()
    {
        return $"Server={Servidor};Port={Puerto};Database={BaseDatos};" +
               $"User ID={Usuario};Password={Contrasena};CharSet=utf8mb4";
    }
}
