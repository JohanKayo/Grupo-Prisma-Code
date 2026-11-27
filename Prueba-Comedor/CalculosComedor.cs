// Struct que conecta la base de datos con el modelo de raciones del repositorio.
// Aquí la demanda media de raciones se toma de la cantidad de niños registrados.
public struct CalculosComedor
{
    public static void Raciones(int ninosRegistrados)
    {
        Console.WriteLine();
        Console.WriteLine("=== Raciones a preparar (modelo del repositorio) ===");

        if (ninosRegistrados == 0)
        {
            Console.WriteLine("Todavía no hay niños registrados. Registra al menos uno (opción 1).");
            return;
        }

        Console.WriteLine($"Demanda media = niños registrados = {ninosRegistrados}");
        double desv = Entrada.LeerDouble("Ingrese desviacion estandar (ej. 25): ", min: 0.01);
        double cSob = Entrada.LeerDouble("Ingrese costo por sobrante en Bs (ej. 9): ", min: 0.01);
        double cFal = Entrada.LeerDouble("Ingrese costo por faltante en Bs (ej. 15): ", min: 0.01);

        var r = ModeloRaciones.Calcular(ninosRegistrados, desv, cSob, cFal);
        Console.WriteLine($"\nProporcion critica: {r.ProporcionCritica:F3}");
        Console.WriteLine($"z = {r.Z:F2} -> Q* = {r.RacionesOptimas:F1} -> preparar {r.RacionesRedondeadas} raciones");
    }
}
