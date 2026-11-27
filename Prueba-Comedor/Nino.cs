// Struct que representa una fila de la tabla `nino`.
public struct Nino
{
    public int IdNino;
    public string Nombre;
    public string Apellido;
    public int IdUsuario;   // usuario que gestiona al niño (FK a usuario)

    public Nino(int idNino, string nombre, string apellido, int idUsuario)
    {
        IdNino = idNino;
        Nombre = nombre;
        Apellido = apellido;
        IdUsuario = idUsuario;
    }

    public override string ToString()
    {
        return $"{IdNino,3} | {Nombre} {Apellido}";
    }
}
