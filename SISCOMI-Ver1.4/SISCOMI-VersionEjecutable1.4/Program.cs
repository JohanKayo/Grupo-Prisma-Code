// ARCHIVO: Program.cs
// Lo primero que se ejecuta al abrir el programa: muestra la ventana de ingreso y, si todo sale bien, el sistema.
namespace ComedorSantaAna;

// Esta es la puerta de entrada del programa: lo primero que se ejecuta al abrir la aplicación.
static class Program
{
    // «Main» es la función con la que arranca toda aplicación en C#: al hacer doble clic en el programa, Windows
    // empieza leyendo desde aquí.
    [STAThread]
    static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (s, e) => Ui.Error("Ocurrió un problema inesperado:\n\n" + e.Exception.Message);

        ApplicationConfiguration.Initialize();

        while (true)
        {
            using (var login = new FrmLogin())
            {
                if (login.ShowDialog() != DialogResult.OK) break;
            }

            bool volverAlLogin;
            using (var principal = new FrmPrincipal())
            {
                principal.ShowDialog();
                volverAlLogin = principal.CerroSesion;
            }
            if (!volverAlLogin) break;
        }
    }
}
