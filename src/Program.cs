namespace LisMoi;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "LisMoi.Instance", out bool first);
        if (!first)
        {
            MessageBox.Show("Lis-moi est déjà lancé (icône près de l'horloge).", "Lis-moi");
            return;
        }

        ApplicationConfiguration.Initialize();
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        Log.Write("Démarrage");
        var app = new TrayApp();
        if (app.Started)
            Application.Run(app);
        else
            app.ExitThread();

        Log.Write("Arrêt");
    }
}
