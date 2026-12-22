using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using RadioButton = System.Windows.Controls.RadioButton;

namespace Lecto;

sealed partial class SettingsWindow : Window
{
    const string Sample = "Voilà à quoi ressemble la lecture avec ces réglages. Tu peux bouger la vitesse et le volume pendant que je parle, le changement s'entend tout de suite.";
    const int TitleBarColor = 0x2E1715;

    static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    readonly Settings settings;
    readonly Reader reader;

    public SettingsWindow(Settings settings, Reader reader)
    {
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
        OnPlayingChanged(reader.IsPlaying);

        // Après le remplissage, pour ne pas enregistrer les valeurs de départ.
        SpeedSlider.ValueChanged += (_, _) => OnSoundChanged();
        VolumeSlider.ValueChanged += (_, _) => OnSoundChanged();
        reader.PlayingChanged += OnPlayingChanged;
        Closed += (_, _) => reader.PlayingChanged -= OnPlayingChanged;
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

    void OnPlayingChanged(bool playing) => TestButton.Content = playing ? "Arrêter la lecture" : "Écouter un essai";

    async void OnTest(object sender, RoutedEventArgs e)
    {
        if (reader.IsPlaying)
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
