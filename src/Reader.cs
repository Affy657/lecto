using System.Diagnostics;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;

namespace LisMoi;

sealed class Reader : IDisposable
{
    const double SpeakingRate = 1.2;

    readonly SynchronizationContext ui;
    readonly SpeechSynthesizer synthesizer = new();
    readonly Stopwatch elapsed = new();
    MediaPlayer? player;
    int session;

    public Reader(SynchronizationContext ui)
    {
        this.ui = ui;
        synthesizer.Voice = PickVoice();
        synthesizer.Options.SpeakingRate = SpeakingRate;
    }

    public event Action<bool>? PlayingChanged;

    public bool IsPlaying { get; private set; }

    public string VoiceName => synthesizer.Voice.DisplayName;

    public async Task SpeakAsync(string text)
    {
        Stop();
        int token = ++session;
        SetPlaying(true);

        SpeechSynthesisStream stream;
        var synthesis = Stopwatch.StartNew();
        try
        {
            stream = await synthesizer.SynthesizeTextToStreamAsync(text);
        }
        catch (Exception ex)
        {
            Log.Write($"Échec de la synthèse : {ex.Message}");
            if (token == session)
                SetPlaying(false);
            return;
        }

        if (token != session)
        {
            stream.Dispose();
            return;
        }

        Log.Write($"Synthèse prête en {synthesis.ElapsedMilliseconds} ms");

        var next = new MediaPlayer
        {
            AudioCategory = MediaPlayerAudioCategory.Speech,
            Source = MediaSource.CreateFromStream(stream, stream.ContentType),
        };
        next.CommandManager.IsEnabled = false;
        next.MediaEnded += (_, _) => ui.Post(_ => End(token, "terminée"), null);
        next.MediaFailed += (_, e) => ui.Post(_ => End(token, $"en échec ({e.ErrorMessage})"), null);
        player = next;
        elapsed.Restart();
        next.Play();
    }

    public void Stop()
    {
        if (!IsPlaying)
            return;

        session++;
        ReleasePlayer();
        SetPlaying(false);
        Log.Write("Lecture arrêtée");
    }

    public void Dispose()
    {
        session++;
        ReleasePlayer();
        synthesizer.Dispose();
    }

    void End(int token, string outcome)
    {
        if (token != session)
            return;

        Log.Write($"Lecture {outcome} après {elapsed.Elapsed.TotalSeconds:0.0} s");
        ReleasePlayer();
        SetPlaying(false);
    }

    void ReleasePlayer()
    {
        var current = player;
        player = null;
        if (current is null)
            return;

        current.Pause();
        current.Dispose();
    }

    void SetPlaying(bool playing)
    {
        if (IsPlaying == playing)
            return;

        IsPlaying = playing;
        PlayingChanged?.Invoke(playing);
    }

    static VoiceInformation PickVoice()
    {
        var french = SpeechSynthesizer.AllVoices
            .Where(v => v.Language.StartsWith("fr", StringComparison.OrdinalIgnoreCase))
            .ToList();

        return french.FirstOrDefault(v => v.DisplayName.Contains("Natural", StringComparison.OrdinalIgnoreCase))
            ?? french.FirstOrDefault(v => v.DisplayName.Contains("Julie", StringComparison.OrdinalIgnoreCase))
            ?? french.FirstOrDefault()
            ?? SpeechSynthesizer.DefaultVoice;
    }
}
