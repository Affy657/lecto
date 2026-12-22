using System.Diagnostics;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace Lecto;

sealed class Reader : IDisposable
{
    readonly Settings settings;
    readonly string? forcedVoice;
    IVoice voice;
    MediaPlayer? player;
    double playerSpeed = 1;
    TaskCompletionSource<bool>? playback;
    int session;

    public Reader(Settings settings, string? forcedVoice)
    {
        this.settings = settings;
        this.forcedVoice = forcedVoice;
        voice = VoiceCatalog.Create(WantedVoice);
    }

    public event Action<bool>? PlayingChanged;

    public event Action<string>? VoiceChanged;

    public bool IsPlaying { get; private set; }

    public string VoiceName => voice.Name;

    string? WantedVoice => forcedVoice ?? settings.Voice;

    bool HasWantedVoice => WantedVoice is { } wanted
        ? voice.Name.Contains(wanted, StringComparison.OrdinalIgnoreCase)
        : voice.IsNatural;

    /// <summary>Applique la vitesse et le volume tout de suite, même au milieu d'une lecture.</summary>
    public void ApplySoundSettings()
    {
        if (player is not { } current)
            return;

        current.Volume = settings.Volume;
        current.PlaybackSession.PlaybackRate = settings.Speed / playerSpeed;
    }

    public void ApplyVoiceSetting()
    {
        Stop();
        UpgradeVoice();
    }

    public async Task SpeakAsync(string text)
    {
        Stop();
        int token = ++session;
        SetPlaying(true);
        UpgradeVoice();

        var chunks = Chunker.Split(text);
        Log.Write($"Lecture de {text.Length} caractères en {chunks.Count} morceau(x) avec {voice.Name}");
        var total = Stopwatch.StartNew();

        Task<Audio>? pending = SynthesizeAsync(chunks[0]);
        for (int i = 0; i < chunks.Count; i++)
        {
            Audio audio;
            try
            {
                audio = await pending!;
            }
            catch (Exception ex)
            {
                Log.Write($"Échec de la synthèse : {ex.Message}");
                break;
            }

            if (token != session)
            {
                audio.Dispose();
                return;
            }

            if (i == 0)
                Log.Write($"Début de la lecture après {total.ElapsedMilliseconds} ms");

            pending = i + 1 < chunks.Count ? SynthesizeAsync(chunks[i + 1]) : null;
            bool completed = await PlayAsync(audio);
            if (!completed || token != session)
            {
                Discard(pending);
                return;
            }
        }

        if (token != session)
            return;

        Log.Write($"Lecture terminée après {total.Elapsed.TotalSeconds:0.0} s");
        ReleasePlayer();
        SetPlaying(false);
    }

    public void Stop()
    {
        if (!IsPlaying)
            return;

        session++;
        ReleasePlayer();
        playback?.TrySetResult(false);
        SetPlaying(false);
        Log.Write("Lecture arrêtée");
    }

    public void Dispose()
    {
        session++;
        ReleasePlayer();
        playback?.TrySetResult(false);
        voice.Dispose();
    }

    void UpgradeVoice()
    {
        if (HasWantedVoice)
            return;

        var better = WantedVoice is { } wanted ? VoiceCatalog.Find(wanted) : null;
        if (better is null && !voice.IsNatural)
            better = VoiceCatalog.CreateNatural();

        if (better is not null)
            SwitchTo(better);
    }

    async Task<Audio> SynthesizeAsync(string chunk)
    {
        var used = voice;
        try
        {
            return await used.SynthesizeAsync(chunk, settings.Speed);
        }
        catch (Exception ex) when (used is SapiVoice && ReferenceEquals(used, voice) && forcedVoice is null)
        {
            Log.Write($"Échec de {used.Name} ({ex.Message}), retour à la voix Windows");
            SwitchTo(VoiceCatalog.Fallback());
            return await voice.SynthesizeAsync(chunk, settings.Speed);
        }
    }

    Task<bool> PlayAsync(Audio audio)
    {
        ReleasePlayer();
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var next = new MediaPlayer
        {
            AudioCategory = MediaPlayerAudioCategory.Speech,
            Source = MediaSource.CreateFromStream(audio.Stream, audio.ContentType),
        };
        next.CommandManager.IsEnabled = false;
        next.MediaEnded += (_, _) => done.TrySetResult(true);
        next.MediaFailed += (_, e) =>
        {
            Log.Write($"Échec de lecture d'un morceau : {e.ErrorMessage}");
            done.TrySetResult(true);
        };

        player = next;
        playerSpeed = audio.Speed;
        playback = done;
        ApplySoundSettings();
        next.Play();
        return done.Task;
    }

    void SwitchTo(IVoice next)
    {
        var previous = voice;
        voice = next;
        previous.Dispose();
        Log.Write($"Voix : {next.Name}");
        VoiceChanged?.Invoke(next.Name);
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

    static void Discard(Task<Audio>? pending) =>
        pending?.ContinueWith(t =>
        {
            if (t.IsCompletedSuccessfully)
                t.Result.Dispose();
        }, TaskScheduler.Default);
}
