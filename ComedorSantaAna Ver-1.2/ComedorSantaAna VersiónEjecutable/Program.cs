// ARCHIVO: Program.cs
// Es lo primero que se ejecuta cuando alguien abre el programa. Su trabajo es decidir qué ventana mostrar y en qué
// orden:
// primero la de ingreso (usuario y contraseña) y, si todo sale bien, el sistema con sus pestañas.
namespace ComedorSantaAna;

// Esta es la puerta de entrada del programa: lo primero que se ejecuta al abrir la aplicación.
static class Program
{
    // «Main» es la función con la que arranca toda aplicación en C#: al hacer doble clic en el programa, Windows
    // empieza leyendo desde aquí.
    [STAThread]
    static void Main()
    {
        // Prepara el aspecto de las ventanas de Windows antes de mostrar nada.
        ApplicationConfiguration.Initialize();

        // Ciclo: login -> sistema -> (si cierra sesión) vuelve al login
        // «while (true)» significa «repetir sin fin». Gracias a esto, cada vez que alguien cierra sesión el programa
        // vuelve a mostrar el ingreso.
        // El ciclo solo termina con la palabra «break», que aparece más abajo.
        while (true)
        {
            // Muestra la ventana de ingreso; si la persona la cierra sin entrar, el programa termina.
            using (var login = new FrmLogin())
            {
                // «ShowDialog» muestra la ventana y espera a que la persona termine con ella.
                // Si la cerró sin ingresar (no hay «OK»), «break» sale del ciclo y el programa se cierra.
                if (login.ShowDialog() != DialogResult.OK) break;
            }

            // Esta variable guardará una respuesta de sí o no: ¿la persona pulsó «Salir» (quiere volver a ingresar) o
            // cerró la ventana (quiere terminar)?
            bool volverAlLogin;
            // Abre la ventana principal. Al cerrarla se revisa si fue con el botón «Salir» (vuelve a pedir usuario y
            // contraseña) o cerrando la ventana (termina el programa).
            using (var principal = new FrmPrincipal())
            {
                principal.ShowDialog();
                // Se lee la respuesta que dejó la ventana principal al cerrarse.
                volverAlLogin = principal.CerroSesion;
            }
            // Si no pidió volver al ingreso, se termina el programa. Si sí lo pidió, el ciclo da otra vuelta y muestra
            // de nuevo el ingreso.
            if (!volverAlLogin) break;
        }
    }
}
