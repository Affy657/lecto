namespace Lecto;

sealed class TrayApp : ApplicationContext
{
    static readonly TimeSpan CopyTimeout = TimeSpan.FromMilliseconds(800);

    // Plus court en pause : sans sélection, la reprise ne doit pas se faire attendre.
    static readonly TimeSpan CopyTimeoutWhenPaused = TimeSpan.FromMilliseconds(350);

    readonly NotifyIcon tray;
    readonly ToolStripMenuItem pauseItem;
    readonly ToolStripMenuItem stopItem;
    readonly ToolStripMenuItem shortcutItem;
    readonly Settings settings = Settings.Load();
    readonly Shortcuts shortcuts;
    readonly Reader reader;
    readonly Icon idleIcon = TrayIcons.Create(active: false);
    readonly Icon activeIcon = TrayIcons.Create(active: true);
    bool capturing;
    string? lastSelection;
    SettingsWindow? window;

    public TrayApp(string? forcedVoice)
    {
        reader = new Reader(settings, forcedVoice);
        Log.Write($"Voix : {reader.VoiceName}");

        pauseItem = new ToolStripMenuItem("Mettre en pause", null, (_, _) => TogglePause());
        stopItem = new ToolStripMenuItem("Arrêter la lecture", null, (_, _) => reader.Stop());
        shortcutItem = new ToolStripMenuItem { Enabled = false };
        var voiceItem = new ToolStripMenuItem($"Voix : {reader.VoiceName}") { Enabled = false };
        reader.VoiceChanged += name => voiceItem.Text = $"Voix : {name}";
        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Réglages", null, (_, _) => ShowSettings()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(shortcutItem);
        menu.Items.Add(voiceItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(pauseItem);
        menu.Items.Add(stopItem);
        menu.Items.Add(new ToolStripMenuItem("Quitter", null, (_, _) => ExitThread()));

        tray = new NotifyIcon { ContextMenuStrip = menu };
        tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                ShowSettings();
        };

        shortcuts = new Shortcuts(settings);
        shortcuts.Pressed += OnShortcut;
        shortcuts.Changed += ShowState;
        reader.StateChanged += _ => ShowState();
        ShowState();
        tray.Visible = true;
    }

    /// <summary>Faux quand le raccourci de lecture est pris : il faut en choisir un autre dans les réglages.</summary>
    public bool CanRead => shortcuts.IsActive(ShortcutAction.Read);

    public void ShowSettings()
    {
        if (window is null)
        {
            window = new SettingsWindow(settings, reader, shortcuts);
            window.Closed += (_, _) => window = null;
            System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(window);
            window.Show();
        }

        if (window.WindowState == System.Windows.WindowState.Minimized)
            window.WindowState = System.Windows.WindowState.Normal;

        window.Activate();
    }

    void OnShortcut(ShortcutAction action)
    {
        if (action == ShortcutAction.Repeat)
            reader.RepeatSentence();
        else if (reader.State == ReaderState.Playing)
            reader.Pause();
        else
            ReadSelection();
    }

    void TogglePause()
    {
        if (reader.State == ReaderState.Playing)
            reader.Pause();
        else
            reader.Resume();
    }

    /// <summary>Lit la sélection. En pause, reprend la lecture si aucun autre texte n'est sélectionné.</summary>
    async void ReadSelection()
    {
        if (capturing)
            return;

        try
        {
            bool paused = reader.State == ReaderState.Paused;
            Selection? selection;
            capturing = true;
            try
            {
                selection = await SelectionReader.CaptureAsync(
                    shortcuts[ShortcutAction.Read].Key, paused ? CopyTimeoutWhenPaused : CopyTimeout);
            }
            finally
            {
                capturing = false;
            }

            if (paused && (selection is null || selection.IsWholeLine || selection.Text == lastSelection))
            {
                reader.Resume();
                return;
            }

            if (selection is null)
            {
                Log.Write("Aucun texte sélectionné");
                tray.ShowBalloonTip(2000, "Lecto", "Rien à lire : sélectionne d'abord du texte.", ToolTipIcon.None);
                return;
            }

            var speech = Pronunciations.Load().Apply(TextCleaner.ForSpeech(selection.Text, selection.Html));
            Log.Write($"Sélection de {selection.Text.Length} caractères, {speech.Length} à lire");
            lastSelection = selection.Text;
            await reader.SpeakAsync(speech);
        }
        catch (Exception ex)
        {
            Log.Write($"Erreur : {ex}");
        }
    }

    void ShowState()
    {
        var shortcut = shortcuts[ShortcutAction.Read].Label;
        tray.Icon = reader.State == ReaderState.Playing ? activeIcon : idleIcon;
        tray.Text = reader.State switch
        {
            ReaderState.Playing => $"Lecto : lecture en cours ({shortcut} pour la pause)",
            ReaderState.Paused => $"Lecto : en pause ({shortcut} pour reprendre)",
            _ => $"Lecto : sélectionne du texte puis {shortcut}",
        };
        shortcutItem.Text = $"Raccourci : {shortcut}";
        pauseItem.Text = reader.State == ReaderState.Paused ? "Reprendre" : "Mettre en pause";
        pauseItem.Enabled = stopItem.Enabled = reader.State != ReaderState.Idle;
    }

    protected override void ExitThreadCore()
    {
        window?.Close();
        shortcuts.Dispose();
        reader.Dispose();
        tray.Visible = false;
        tray.Dispose();
        idleIcon.Dispose();
        activeIcon.Dispose();
        base.ExitThreadCore();
    }
}
