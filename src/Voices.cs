using System.Speech.Synthesis;
using Windows.Media.Core;
using SapiSynthesizer = System.Speech.Synthesis.SpeechSynthesizer;
using WinRtSynthesizer = Windows.Media.SpeechSynthesis.SpeechSynthesizer;

namespace Lecto;

interface IVoice : IDisposable
{
    string Name { get; }

    bool IsNatural { get; }

    /// <summary>Prépare le son à la vitesse la plus proche que sait faire la voix (<see cref="Audio.Speed"/>).</summary>
    Task<Audio> SynthesizeAsync(Chunk chunk, double speed);
}

sealed class WinRtVoice : IVoice
{
    readonly WinRtSynthesizer synthesizer = new();

    public WinRtVoice(Windows.Media.SpeechSynthesis.VoiceInformation info)
    {
        synthesizer.Voice = info;
        synthesizer.Options.IncludeWordBoundaryMetadata = true;
    }

    public string Name => synthesizer.Voice.DisplayName;

    public bool IsNatural => false;

    public async Task<Audio> SynthesizeAsync(Chunk chunk, double speed)
    {
        synthesizer.Options.SpeakingRate = speed;
        using var stream = await synthesizer.SynthesizeTextToStreamAsync(chunk.Text);
        var marks = stream.TimedMetadataTracks
            .SelectMany(track => track.Cues)
            .OfType<SpeechCue>()
            .Where(cue => cue.StartPositionInInput is not null)
            .Select(cue => new Audio.Mark(cue.StartPositionInInput!.Value, cue.StartTime))
            .OrderBy(mark => mark.Position)
            .ToList();

        var buffer = new MemoryStream();
        await stream.AsStreamForRead().CopyToAsync(buffer);
        return new Audio(buffer.ToArray(), stream.ContentType, speed, Audio.Locate(chunk, marks));
    }

    public void Dispose() => synthesizer.Dispose();
}

sealed class SapiVoice : IVoice
{
    static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    readonly SapiSynthesizer synthesizer = CreateSynthesizer();
    readonly Lock gate = new();

    public SapiVoice(string name, bool isNatural)
    {
        synthesizer.SelectVoice(name);
        Name = name;
        IsNatural = isNatural;
    }

    public string Name { get; }

    public bool IsNatural { get; }

    public Task<Audio> SynthesizeAsync(Chunk chunk, double speed) => Task.Run(() =>
    {
        int rate = Enumerable.Range(-10, 21).MinBy(r => Math.Abs(SpeedOf(r) - speed));
        var buffer = new MemoryStream();
        var marks = new List<Audio.Mark>();
        var completed = new TaskCompletionSource();

        void OnWord(object? sender, SpeakProgressEventArgs e) => marks.Add(new(e.CharacterPosition, e.AudioPosition));
        void OnCompleted(object? sender, SpeakCompletedEventArgs e)
        {
            if (e.Error is null)
                completed.TrySetResult();
            else
                completed.TrySetException(e.Error);
        }

        lock (gate)
        {
            synthesizer.SpeakProgress += OnWord;
            synthesizer.SpeakCompleted += OnCompleted;
            try
            {
                synthesizer.Rate = rate;
                synthesizer.SetOutputToWaveStream(buffer);

                // Speak ne signale pas quand les repères des mots sont tous arrivés, SpeakAsync si.
                synthesizer.SpeakAsync(chunk.Text);
                completed.Task.WaitAsync(Timeout).GetAwaiter().GetResult();
            }
            finally
            {
                synthesizer.SpeakProgress -= OnWord;
                synthesizer.SpeakCompleted -= OnCompleted;
                synthesizer.SetOutputToNull();
            }
        }

        if (buffer.Length <= 44)
            throw new InvalidOperationException("la voix n'a produit aucun son");

        return new Audio(buffer.ToArray(), "audio/wav", SpeedOf(rate), Audio.Locate(chunk, marks));
    });

    // Sans contexte d'interface, pour que les repères n'attendent pas le fil de l'interface.
    static SapiSynthesizer CreateSynthesizer()
    {
        var context = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            return new SapiSynthesizer();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(context);
        }
    }

    // En arrière-plan : une synthèse en cours garde le verrou le temps de finir.
    public void Dispose() => Task.Run(() =>
    {
        lock (gate)
            synthesizer.Dispose();
    });

    // Vitesses mesurées sur Denise ; les voix SAPI classiques suivent 3^(cran / 10).
    double SpeedOf(int rate) => IsNatural
        ? 1 + rate * (rate > 0 ? 0.2 : 0.066)
        : Math.Pow(3, rate / 10.0);
}

static class VoiceCatalog
{
    /// <summary>Voix proposées dans les réglages : la naturelle locale, puis celles de Windows.</summary>
    public static List<string> FrenchVoices()
    {
        var names = new List<string>();
        try
        {
            names.AddRange(SapiFrenchVoices().Where(v => v.IsLocalNatural).Select(v => v.Name));
            names.AddRange(WinRtFrenchVoices().Select(v => v.DisplayName));
        }
        catch (Exception ex)
        {
            Log.Write($"Liste des voix incomplète : {ex.Message}");
        }

        return names.Distinct().ToList();
    }

    public static IVoice Create(string? wanted) =>
        (wanted is null ? null : Find(wanted)) ?? CreateNatural() ?? Fallback();

    public static IVoice? Find(string wanted)
    {
        try
        {
            // Le nom exact d'une voix Windows passe avant son double SAPI (« Hortense » et « Hortense Desktop »).
            var exact = WinRtFrenchVoices().FirstOrDefault(v => v.DisplayName == wanted);
            if (exact is not null)
                return new WinRtVoice(exact);

            var sapi = SapiFrenchVoices().FirstOrDefault(v => v.Name.Contains(wanted, StringComparison.OrdinalIgnoreCase));
            if (sapi is not null)
                return new SapiVoice(sapi.Name, sapi.IsLocalNatural);

            var winRt = WinRtSynthesizer.AllVoices.FirstOrDefault(v => v.DisplayName.Contains(wanted, StringComparison.OrdinalIgnoreCase));
            if (winRt is not null)
                return new WinRtVoice(winRt);

            Log.Write($"Voix « {wanted} » introuvable");
        }
        catch (Exception ex)
        {
            Log.Write($"Voix « {wanted} » indisponible : {ex.Message}");
        }

        return null;
    }

    public static IVoice? CreateNatural()
    {
        try
        {
            var natural = SapiFrenchVoices().Where(v => v.IsLocalNatural).ToList();
            var voice = natural.FirstOrDefault(v => v.Name.Contains("Denise", StringComparison.OrdinalIgnoreCase)) ?? natural.FirstOrDefault();
            return voice is null ? null : new SapiVoice(voice.Name, isNatural: true);
        }
        catch (Exception ex)
        {
            Log.Write($"Voix naturelles indisponibles : {ex.Message}");
            return null;
        }
    }

    public static IVoice Fallback()
    {
        var french = WinRtFrenchVoices();

        var info = french.FirstOrDefault(v => v.DisplayName.Contains("Julie", StringComparison.OrdinalIgnoreCase))
            ?? french.FirstOrDefault()
            ?? WinRtSynthesizer.DefaultVoice;

        return new WinRtVoice(info);
    }

    static List<Windows.Media.SpeechSynthesis.VoiceInformation> WinRtFrenchVoices() =>
        WinRtSynthesizer.AllVoices
            .Where(v => v.Language.StartsWith("fr", StringComparison.OrdinalIgnoreCase))
            .ToList();

    static List<SapiEntry> SapiFrenchVoices()
    {
        using var probe = new SapiSynthesizer();
        var voices = new List<SapiEntry>();
        foreach (var installed in probe.GetInstalledVoices())
        {
            var info = installed.VoiceInfo;
            if (!installed.Enabled || info?.Name is not { } name || info.Culture?.TwoLetterISOLanguageName != "fr")
                continue;

            voices.Add(new SapiEntry(name, IsLocalNatural(name, info)));
        }

        return voices;
    }

    static bool IsLocalNatural(string name, VoiceInfo info)
    {
        if (info.AdditionalInfo.TryGetValue("NaturalVoiceType", out var type) && type is not null)
            return type.Contains("Local", StringComparison.OrdinalIgnoreCase);

        return name.Contains("Natural", StringComparison.OrdinalIgnoreCase)
            && !name.Contains("Online", StringComparison.OrdinalIgnoreCase);
    }

    sealed record SapiEntry(string Name, bool IsLocalNatural);
}
