namespace Lecto;

sealed class TrayApp : ApplicationContext
{
    const string Shortcut = "Win+Alt+Espace";

    readonly NotifyIcon tray;
    readonly ToolStripMenuItem stopItem;
    readonly HotKeyWindow hotKey;
    readonly Settings settings = Settings.Load();
    readonly Reader reader;
    readonly Icon idleIcon = TrayIcons.Create(active: false);
    readonly Icon activeIcon = TrayIcons.Create(active: true);
    bool capturing;
    SettingsWindow? window;

    public TrayApp(string? forcedVoice)
    {
        reader = new Reader(settings, forcedVoice);
        reader.PlayingChanged += OnPlayingChanged;
        Log.Write($"Voix : {reader.VoiceName}");

        stopItem = new ToolStripMenuItem("Arrêter la lecture", null, (_, _) => reader.Stop()) { Enabled = false };
        var voiceItem = new ToolStripMenuItem($"Voix : {reader.VoiceName}") { Enabled = false };
        reader.VoiceChanged += name => voiceItem.Text = $"Voix : {name}";
        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Réglages", null, (_, _) => ShowSettings()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem($"Raccourci : {Shortcut}") { Enabled = false });
        menu.Items.Add(voiceItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(stopItem);
        menu.Items.Add(new ToolStripMenuItem("Quitter", null, (_, _) => ExitThread()));

        tray = new NotifyIcon
        {
            Icon = idleIcon,
            Text = $"Lecto : sélectionne du texte puis {Shortcut}",
            ContextMenuStrip = menu,
            Visible = true,
        };
        tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                ShowSettings();
        };

        hotKey = new HotKeyWindow(HotKeyWindow.ModWin | HotKeyWindow.ModAlt, Keys.Space);
        if (!hotKey.Registered)
        {
            Log.Write("Raccourci déjà pris");
            MessageBox.Show($"Le raccourci {Shortcut} est déjà utilisé par une autre application.", "Lecto");
            return;
        }

        hotKey.Pressed += OnHotKey;
        Started = true;
    }

    public bool Started { get; }

    public void ShowSettings()
    {
        if (window is null)
        {
            window = new SettingsWindow(settings, reader);
            window.Closed += (_, _) => window = null;
            System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(window);
            window.Show();
        }

        if (window.WindowState == System.Windows.WindowState.Minimized)
            window.WindowState = System.Windows.WindowState.Normal;

        window.Activate();
    }

    async void OnHotKey()
    {
        if (reader.IsPlaying)
        {
            reader.Stop();
            return;
        }

        if (capturing)
            return;

        capturing = true;
        try
        {
            var selection = await SelectionReader.CaptureAsync();
            if (selection is null)
            {
                Log.Write("Aucun texte sélectionné");
                tray.ShowBalloonTip(2000, "Lecto", "Rien à lire : sélectionne d'abord du texte.", ToolTipIcon.None);
                return;
            }

            var speech = TextCleaner.ForSpeech(selection);
            Log.Write($"Sélection de {selection.Length} caractères, {speech.Length} à lire");
            if (speech.Length == 0)
                return;

            await reader.SpeakAsync(speech);
        }
        catch (Exception ex)
        {
            Log.Write($"Erreur : {ex}");
        }
        finally
        {
            capturing = false;
        }
    }

    void OnPlayingChanged(bool playing)
    {
        tray.Icon = playing ? activeIcon : idleIcon;
        tray.Text = playing ? $"Lecto : lecture en cours ({Shortcut} pour arrêter)" : $"Lecto : sélectionne du texte puis {Shortcut}";
        stopItem.Enabled = playing;
    }

    protected override void ExitThreadCore()
    {
        window?.Close();
        hotKey.Dispose();
        reader.Dispose();
        tray.Visible = false;
        tray.Dispose();
        idleIcon.Dispose();
        activeIcon.Dispose();
        base.ExitThreadCore();
    }
}
