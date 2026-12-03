namespace ComedorSantaAna;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Ciclo: login -> sistema -> (si cierra sesión) vuelve al login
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
