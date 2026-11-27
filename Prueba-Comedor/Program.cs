using MySqlConnector;

Console.OutputEncoding = System.Text.Encoding.UTF8;

// 1 = admin_prueba (viene en los datos de prueba de comedor_santa_ana.sql)
const int ID_USUARIO_PRUEBA = 1;

var conexion = ConexionBD.Xampp();
var repo = new RepositorioNinos(conexion);

int opcion;
do
{
    Console.WriteLine();
    Console.WriteLine("=== Comedor Santa Ana (prueba) ===");
    Console.WriteLine("1. Registrar niño");
    Console.WriteLine("2. Ver niños registrados");
    Console.WriteLine("3. Menú semanal de costo mínimo (modelo del repositorio)");
    Console.WriteLine("4. Raciones a preparar (demanda = niños registrados)");
    Console.WriteLine("5. Fila de ingreso M/M/1 (modelo del repositorio)");
    Console.WriteLine("0. Salir");
    Console.Write("Opción: ");

    if (!int.TryParse(Console.ReadLine(), out opcion))
    {
        opcion = -1;
    }

    try
    {
        switch (opcion)
        {
            case 1:
                Console.Write("Nombre: ");
                string nombre = (Console.ReadLine() ?? "").Trim();
                Console.Write("Apellido: ");
                string apellido = (Console.ReadLine() ?? "").Trim();

                if (nombre == "" || apellido == "")
                {
                    Console.WriteLine("El nombre y el apellido no pueden estar vacíos.");
                    break;
                }

                var nuevo = new Nino(0, nombre, apellido, ID_USUARIO_PRUEBA);
                int id = repo.Registrar(nuevo);
                Console.WriteLine($"Registrado con id {id}.");
                break;

            case 2:
                var ninos = repo.Listar();
                Console.WriteLine();
                Console.WriteLine(" ID | Niño");
                Console.WriteLine("----+-----------------------");
                foreach (var n in ninos)
                {
                    Console.WriteLine(n);
                }
                Console.WriteLine($"Total: {ninos.Count}");
                break;

            case 3:
                Pantallas.Modelo1MenuSemanal();
                break;

            case 4:
                CalculosComedor.Raciones(repo.Listar().Count);
                break;

            case 5:
                Pantallas.Modelo3Cola();
                break;

            case 0:
                Console.WriteLine("Hasta luego.");
                break;

            default:
                Console.WriteLine("Opción no válida.");
                break;
        }
    }
    catch (MySqlException ex)
    {
        Console.WriteLine("Error de base de datos: " + ex.Message);
        Console.WriteLine("Revisa que MySQL esté iniciado en XAMPP y que la base comedor_santa_ana exista.");
    }
} while (opcion != 0);
