using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using RadioButton = System.Windows.Controls.RadioButton;

namespace Lecto;

sealed partial class SettingsWindow : Window
{
    const string Sample = "Voilà à quoi ressemble la lecture avec ces réglages. Tu peux bouger la vitesse et le volume pendant que je parle, le changement s'entend tout de suite.";
    const int TitleBarColor = 0x2E1715;

    static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    readonly Settings settings;
    readonly Reader reader;
    readonly Shortcuts shortcuts;
    ShortcutAction? choosing;

    public SettingsWindow(Settings settings, Reader reader, Shortcuts shortcuts)
    {
        this.shortcuts = shortcuts;
        this.settings = settings;
        this.reader = reader;
        InitializeComponent();

        Logo.Source = LargestFrame();
        SpeedSlider.Minimum = Settings.MinSpeed;
        SpeedSlider.Maximum = Settings.MaxSpeed;
        SpeedSlider.Value = settings.Speed;
        VolumeSlider.Value = settings.Volume * 100;
        ShowValues();
        FillVoices();
        ShowShortcuts();
        OnStateChanged(reader.State);

        // Après le remplissage, pour ne pas enregistrer les valeurs de départ.
        SpeedSlider.ValueChanged += (_, _) => OnSoundChanged();
        VolumeSlider.ValueChanged += (_, _) => OnSoundChanged();
        WatchChoice(ReadButton, ShortcutAction.Read);
        WatchChoice(RepeatButton, ShortcutAction.Repeat);
        Deactivated += (_, _) => StopChoosing();
        reader.StateChanged += OnStateChanged;
        Closed += (_, _) =>
        {
            StopChoosing();
            reader.StateChanged -= OnStateChanged;
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Native.SetTitleBar(new WindowInteropHelper(this).Handle, TitleBarColor);
    }

    static BitmapFrame LargestFrame()
    {
        var icon = new Uri("pack://application:,,,/Lecto;component/assets/lecto.ico");
        var decoder = BitmapDecoder.Create(icon, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        return decoder.Frames.MaxBy(f => f.PixelWidth)!;
    }

    void FillVoices()
    {
        var names = VoiceCatalog.FrenchVoices();
        if (!names.Contains(reader.VoiceName))
            names.Insert(0, reader.VoiceName);

        foreach (var name in names)
        {
            var pill = new RadioButton
            {
                Content = name.Replace("Microsoft ", ""),
                IsChecked = name == reader.VoiceName,
            };
            pill.Checked += (_, _) =>
            {
                settings.Voice = name;
                settings.Save();
                reader.ApplyVoiceSetting();
            };
            VoicePanel.Children.Add(pill);
        }
    }

    void OnSoundChanged()
    {
        settings.Speed = Math.Round(SpeedSlider.Value, 1);
        settings.Volume = Math.Round(VolumeSlider.Value) / 100;
        settings.Save();
        reader.ApplySoundSettings();
        ShowValues();
    }

    void ShowValues()
    {
        SpeedText.Text = "x " + settings.Speed.ToString("0.0", French);
        VolumeText.Text = $"{settings.Volume * 100:0} %";
    }

    void ShowShortcuts()
    {
        HintText.Text = $"Sélectionne un texte, puis {shortcuts[ShortcutAction.Read].Label}";
        foreach (var (action, button) in new[] { (ShortcutAction.Read, ReadButton), (ShortcutAction.Repeat, RepeatButton) })
        {
            button.IsChecked = choosing == action;
            button.Content = choosing == action ? "Appuie sur les touches" : shortcuts[action].Label;
        }

        var taken = Enum.GetValues<ShortcutAction>().Where(action => !shortcuts.IsActive(action)).ToList();
        if (choosing is not null)
            ShowMessage("Échap pour annuler. Si rien ne se passe, c'est qu'une autre appli utilise déjà ces touches.");
        else if (taken.Count > 0)
            ShowMessage($"{shortcuts[taken[0]].Label} est déjà pris par une autre appli. Clique dessus pour en choisir un autre.");
        else
            ShowMessage(null);
    }

    void ShowMessage(string? message)
    {
        ShortcutMessage.Text = message;
        ShortcutMessage.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
    }

    // Checked plutôt que Click, pour réagir aussi aux outils d'accessibilité.
    void WatchChoice(ToggleButton button, ShortcutAction action)
    {
        button.Checked += (_, _) =>
        {
            if (choosing == action)
                return;

            choosing = action;
            shortcuts.Suspend();
            ShowShortcuts();
        };
        button.Unchecked += (_, _) =>
        {
            if (choosing == action)
                StopChoosing();
        };
    }

    void StopChoosing()
    {
        if (choosing is null)
            return;

        choosing = null;
        shortcuts.Resume();
        ShowShortcuts();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (choosing is not { } action)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        // Avec Alt, WPF range la vraie touche dans SystemKey.
        e.Handled = true;
        var key = (Keys)KeyInterop.VirtualKeyFromKey(e.Key == Key.System ? e.SystemKey : e.Key);
        if (Shortcut.IsModifier(key))
            return;

        var shortcut = new Shortcut(Native.HeldModifiers(), key);
        if (shortcut == new Shortcut(Modifiers.None, Keys.Escape))
        {
            StopChoosing();
            return;
        }

        if (!shortcut.IsAllowed)
        {
            ShowMessage("Garde au moins deux touches appuyées parmi Win, Ctrl, Alt et Maj, puis ajoute une autre touche.");
            return;
        }

        bool changed = shortcuts.TrySet(action, shortcut);
        StopChoosing();
        if (!changed)
            ShowMessage($"{shortcut.Label} est déjà pris. L'ancien raccourci est gardé.");
    }

    void OnEditPronunciations(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(Pronunciations.EnsureFile()) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Write($"Ouverture des prononciations impossible : {ex.Message}");
        }
    }

    void OnStateChanged(ReaderState state) =>
        TestButton.Content = state == ReaderState.Idle ? "Écouter un essai" : "Arrêter la lecture";

    async void OnTest(object sender, RoutedEventArgs e)
    {
        if (reader.State != ReaderState.Idle)
        {
            reader.Stop();
            return;
        }

        try
        {
            await reader.SpeakAsync(Sample);
        }
        catch (Exception ex)
        {
            Log.Write($"Erreur pendant l'essai : {ex}");
        }
    }
}
