using System.Diagnostics;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace LisMoi;

sealed class Reader : IDisposable
{
    readonly string? forcedVoice;
    IVoice voice;
    MediaPlayer? player;
    TaskCompletionSource<bool>? playback;
    int session;

    public Reader(string? forcedVoice)
    {
        this.forcedVoice = forcedVoice;
        voice = VoiceCatalog.Create(forcedVoice);
    }

    public event Action<bool>? PlayingChanged;

    public event Action<string>? VoiceChanged;

    public bool IsPlaying { get; private set; }

    public string VoiceName => voice.Name;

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
        if (forcedVoice is not null || voice.IsNatural)
            return;

        var natural = VoiceCatalog.CreateNatural();
        if (natural is not null)
            SwitchTo(natural);
    }

    async Task<Audio> SynthesizeAsync(string chunk)
    {
        try
        {
            return await voice.SynthesizeAsync(chunk);
        }
        catch (Exception ex) when (voice is SapiVoice && forcedVoice is null)
        {
            Log.Write($"Échec de {voice.Name} ({ex.Message}), retour à la voix Windows");
            SwitchTo(VoiceCatalog.Fallback());
            return await voice.SynthesizeAsync(chunk);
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
        playback = done;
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
