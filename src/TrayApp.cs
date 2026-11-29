namespace LisMoi;

sealed class TrayApp : ApplicationContext
{
    const string Shortcut = "Win+Alt+Espace";

    readonly NotifyIcon tray;
    readonly ToolStripMenuItem stopItem;
    readonly HotKeyWindow hotKey;
    readonly Reader reader;
    readonly Icon idleIcon = TrayIcons.Create(active: false);
    readonly Icon activeIcon = TrayIcons.Create(active: true);
    bool capturing;

    public TrayApp(string? forcedVoice)
    {
        reader = new Reader(forcedVoice);
        reader.PlayingChanged += OnPlayingChanged;
        Log.Write($"Voix : {reader.VoiceName}");

        stopItem = new ToolStripMenuItem("Arrêter la lecture", null, (_, _) => reader.Stop()) { Enabled = false };
        var voiceItem = new ToolStripMenuItem($"Voix : {reader.VoiceName}") { Enabled = false };
        reader.VoiceChanged += name => voiceItem.Text = $"Voix : {name}";
        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem($"Raccourci : {Shortcut}") { Enabled = false });
        menu.Items.Add(voiceItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(stopItem);
        menu.Items.Add(new ToolStripMenuItem("Quitter", null, (_, _) => ExitThread()));

        tray = new NotifyIcon
        {
            Icon = idleIcon,
            Text = $"Lis-moi : sélectionne du texte puis {Shortcut}",
            ContextMenuStrip = menu,
            Visible = true,
        };

        hotKey = new HotKeyWindow(HotKeyWindow.ModWin | HotKeyWindow.ModAlt, Keys.Space);
        if (!hotKey.Registered)
        {
            Log.Write("Raccourci déjà pris");
            MessageBox.Show($"Le raccourci {Shortcut} est déjà utilisé par une autre application.", "Lis-moi");
            return;
        }

        hotKey.Pressed += OnHotKey;
        Started = true;
    }

    public bool Started { get; }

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
                tray.ShowBalloonTip(2000, "Lis-moi", "Rien à lire : sélectionne d'abord du texte.", ToolTipIcon.None);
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
        tray.Text = playing ? $"Lis-moi : lecture en cours ({Shortcut} pour arrêter)" : $"Lis-moi : sélectionne du texte puis {Shortcut}";
        stopItem.Enabled = playing;
    }

    protected override void ExitThreadCore()
    {
        hotKey.Dispose();
        reader.Dispose();
        tray.Visible = false;
        tray.Dispose();
        idleIcon.Dispose();
        activeIcon.Dispose();
        base.ExitThreadCore();
    }
}
