namespace Lecto;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        int voiceArg = Array.IndexOf(args, "--voix");
        string? forcedVoice = voiceArg >= 0 && voiceArg + 1 < args.Length ? args[voiceArg + 1] : null;

        using var mutex = new Mutex(true, "Lecto.Instance", out bool first);
        if (!first)
        {
            MessageBox.Show("Lecto est déjà lancé (icône près de l'horloge).", "Lecto");
            return;
        }

        ApplicationConfiguration.Initialize();
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        Log.Write("Démarrage");
        var app = new TrayApp(forcedVoice);
        if (app.Started)
            Application.Run(app);
        else
            app.ExitThread();

        Log.Write("Arrêt");
    }
}
