namespace Lecto;

static class Program
{
    const string InstanceName = "Lecto.Instance";
    const string ShowSignalName = "Lecto.Afficher";

    [STAThread]
    static void Main(string[] args)
    {
        int voiceArg = Array.IndexOf(args, "--voix");
        string? forcedVoice = voiceArg >= 0 && voiceArg + 1 < args.Length ? args[voiceArg + 1] : null;
        bool atLogon = args.Contains("--demarrage");

        using var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSignalName);
        using var mutex = new Mutex(true, InstanceName, out bool first);
        if (!first)
        {
            // Déjà lancé : l'instance en place ouvre sa fenêtre de réglages.
            if (!atLogon)
            {
                Native.AllowAnyForegroundWindow();
                showSignal.Set();
            }

            return;
        }

        ApplicationConfiguration.Initialize();
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        Log.Write(atLogon ? "Démarrage avec Windows" : "Démarrage");
        try
        {
            Run(forcedVoice, showSignal, showWindow: !atLogon);
        }
        catch (Exception ex)
        {
            Log.Write($"Arrêt sur erreur : {ex}");
            throw;
        }

        Log.Write("Arrêt");
    }

    static void Run(string? forcedVoice, EventWaitHandle showSignal, bool showWindow)
    {
        var app = new TrayApp(forcedVoice);
        if (!app.Started)
        {
            app.ExitThread();
            return;
        }

        var ui = SynchronizationContext.Current!;
        var registration = ThreadPool.RegisterWaitForSingleObject(
            showSignal, (_, _) => ui.Post(_ => app.ShowSettings(), null), null, Timeout.Infinite, executeOnlyOnce: false);

        if (showWindow)
            app.ShowSettings();

        Application.Run(app);
        registration.Unregister(null);
    }
}
