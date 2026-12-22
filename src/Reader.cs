using System.Diagnostics;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace Lecto;

enum ReaderState
{
    Idle,
    Playing,
    Paused,
}

sealed class Reader : IDisposable
{
    readonly Settings settings;
    readonly string? forcedVoice;
    IVoice voice;
    MediaPlayer? player;
    Audio? playing;
    int playingIndex;
    bool goBack;
    TaskCompletionSource? playback;
    int session;

    public Reader(Settings settings, string? forcedVoice)
    {
        this.settings = settings;
        this.forcedVoice = forcedVoice;
        voice = VoiceCatalog.Create(WantedVoice);
    }

    public event Action<ReaderState>? StateChanged;

    public event Action<string>? VoiceChanged;

    public ReaderState State { get; private set; }

    public string VoiceName => voice.Name;

    string? WantedVoice => forcedVoice ?? settings.Voice;

    bool HasWantedVoice => WantedVoice is { } wanted
        ? voice.Name.Contains(wanted, StringComparison.OrdinalIgnoreCase)
        : voice.IsNatural;

    /// <summary>Applique la vitesse et le volume tout de suite, même au milieu d'une lecture.</summary>
    public void ApplySoundSettings()
    {
        if (player is null || playing is null)
            return;

        player.Volume = settings.Volume;
        player.PlaybackSession.PlaybackRate = settings.Speed / playing.Speed;
    }

    public void ApplyVoiceSetting()
    {
        Stop();
        UpgradeVoice();
    }

    public async Task SpeakAsync(string text)
    {
        Stop();
        var chunks = Chunker.Split(text);
        if (chunks.Count == 0)
            return;

        int token = ++session;
        SetState(ReaderState.Playing);
        UpgradeVoice();

        Log.Write($"Lecture de {text.Length} caractères en {chunks.Count} morceau(x) avec {voice.Name}");
        var total = Stopwatch.StartNew();
        bool started = false;

        // Gardés jusqu'à la fin de la lecture, pour pouvoir revenir en arrière.
        var sounds = new Task<Audio>?[chunks.Count];
        Task<Audio> Prepare(int index) => sounds[index] ??= SynthesizeAsync(chunks[index]);

        int i = 0;
        bool fromLastSentence = false;
        while (i < chunks.Count)
        {
            Audio audio;
            try
            {
                audio = await Prepare(i);
            }
            catch (Exception ex)
            {
                if (token != session)
                    return;

                Log.Write($"Échec de la synthèse : {ex.Message}");
                break;
            }

            if (token != session)
                return;

            if (!started)
                Log.Write($"Début de la lecture après {total.ElapsedMilliseconds} ms");

            started = true;
            if (i + 1 < chunks.Count)
                Observe(Prepare(i + 1));

            await PlayAsync(audio, i, fromLastSentence ? audio.Sentences[^1] : TimeSpan.Zero);
            if (token != session)
                return;

            fromLastSentence = goBack;
            i += goBack ? -1 : 1;
            goBack = false;
        }

        Log.Write($"Lecture terminée après {total.Elapsed.TotalSeconds:0.0} s");
        ReleasePlayer();
        SetState(ReaderState.Idle);
    }

    public void Pause()
    {
        if (State != ReaderState.Playing)
            return;

        player?.Pause();
        SetState(ReaderState.Paused);
        Log.Write("Lecture en pause");
    }

    public void Resume()
    {
        if (State != ReaderState.Paused)
            return;

        SetState(ReaderState.Playing);
        player?.Play();
        Log.Write("Lecture reprise");
    }

    /// <summary>Relit la phrase en cours, ou celle d'avant si elle vient de commencer.</summary>
    public void RepeatSentence()
    {
        if (State == ReaderState.Idle || player is null || playing is null)
            return;

        SetState(ReaderState.Playing);
        var from = playing.RepeatFrom(player.PlaybackSession.Position);
        if (from is null && playingIndex > 0)
        {
            goBack = true;
            playback?.TrySetResult();
        }
        else
        {
            player.PlaybackSession.Position = from ?? TimeSpan.Zero;
            player.Play();
        }

        Log.Write("Phrase relue");
    }

    public void Stop()
    {
        if (State == ReaderState.Idle)
            return;

        End();
        SetState(ReaderState.Idle);
        Log.Write("Lecture arrêtée");
    }

    public void Dispose()
    {
        End();
        voice.Dispose();
    }

    void End()
    {
        session++;
        goBack = false;
        ReleasePlayer();
        playback?.TrySetResult();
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

    async Task<Audio> SynthesizeAsync(Chunk chunk)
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

    Task PlayAsync(Audio audio, int index, TimeSpan from)
    {
        ReleasePlayer();
        var ui = SynchronizationContext.Current!;
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var next = new MediaPlayer { AudioCategory = MediaPlayerAudioCategory.Speech };
        next.CommandManager.IsEnabled = false;
        next.MediaEnded += (_, _) => done.TrySetResult();
        next.MediaFailed += (_, e) =>
        {
            Log.Write($"Échec de lecture d'un morceau : {e.ErrorMessage}");
            done.TrySetResult();
        };
        // La position ne peut être choisie qu'une fois le son ouvert.
        next.MediaOpened += (_, _) => ui.Post(_ =>
        {
            if (!ReferenceEquals(player, next))
                return;

            if (from > TimeSpan.Zero)
                next.PlaybackSession.Position = from;

            ApplySoundSettings();
            if (State == ReaderState.Playing)
                next.Play();
        }, null);

        player = next;
        playing = audio;
        playingIndex = index;
        playback = done;
        ApplySoundSettings();
        next.Source = MediaSource.CreateFromStream(new MemoryStream(audio.Data).AsRandomAccessStream(), audio.ContentType);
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
        playing = null;
        if (current is null)
            return;

        current.Pause();
        current.Dispose();
    }

    void SetState(ReaderState state)
    {
        if (State == state)
            return;

        State = state;
        StateChanged?.Invoke(state);
    }

    // Un morceau préparé d'avance peut échouer sans que personne ne l'attende.
    static void Observe(Task task) =>
        task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
}
