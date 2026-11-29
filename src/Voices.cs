using Windows.Storage.Streams;
using SapiSynthesizer = System.Speech.Synthesis.SpeechSynthesizer;
using WinRtSynthesizer = Windows.Media.SpeechSynthesis.SpeechSynthesizer;

namespace LisMoi;

sealed record Audio(IRandomAccessStream Stream, string ContentType) : IDisposable
{
    public void Dispose() => Stream.Dispose();
}

interface IVoice : IDisposable
{
    string Name { get; }

    bool IsNatural { get; }

    Task<Audio> SynthesizeAsync(string text);
}

sealed class WinRtVoice : IVoice
{
    const double SpeakingRate = 1.2;

    readonly WinRtSynthesizer synthesizer = new();

    public WinRtVoice(Windows.Media.SpeechSynthesis.VoiceInformation info)
    {
        synthesizer.Voice = info;
        synthesizer.Options.SpeakingRate = SpeakingRate;
    }

    public string Name => synthesizer.Voice.DisplayName;

    public bool IsNatural => false;

    public async Task<Audio> SynthesizeAsync(string text)
    {
        var stream = await synthesizer.SynthesizeTextToStreamAsync(text);
        return new Audio(stream, stream.ContentType);
    }

    public void Dispose() => synthesizer.Dispose();
}

sealed class SapiVoice : IVoice
{
    const int Rate = 2;

    readonly SapiSynthesizer synthesizer = new();
    readonly Lock gate = new();

    public SapiVoice(string name)
    {
        synthesizer.SelectVoice(name);
        synthesizer.Rate = Rate;
        Name = name;
    }

    public string Name { get; }

    public bool IsNatural => VoiceCatalog.IsNaturalName(Name);

    public Task<Audio> SynthesizeAsync(string text) => Task.Run(() =>
    {
        var buffer = new MemoryStream();
        lock (gate)
        {
            try
            {
                synthesizer.SetOutputToWaveStream(buffer);
                synthesizer.Speak(text);
            }
            finally
            {
                synthesizer.SetOutputToNull();
            }
        }

        if (buffer.Length <= 44)
            throw new InvalidOperationException("la voix n'a produit aucun son");

        buffer.Position = 0;
        return new Audio(buffer.AsRandomAccessStream(), "audio/wav");
    });

    public void Dispose() => synthesizer.Dispose();
}

static class VoiceCatalog
{
    public static bool IsNaturalName(string name) =>
        name.Contains("Natural", StringComparison.OrdinalIgnoreCase)
        && !name.Contains("Online", StringComparison.OrdinalIgnoreCase);

    public static IVoice Create(string? forced)
    {
        if (forced is not null)
        {
            var sapi = SapiFrenchVoices().FirstOrDefault(n => n.Contains(forced, StringComparison.OrdinalIgnoreCase));
            if (sapi is not null)
                return new SapiVoice(sapi);

            var winRt = WinRtSynthesizer.AllVoices.FirstOrDefault(v => v.DisplayName.Contains(forced, StringComparison.OrdinalIgnoreCase));
            if (winRt is not null)
                return new WinRtVoice(winRt);

            Log.Write($"Voix « {forced} » introuvable");
        }

        return CreateNatural() ?? Fallback();
    }

    public static IVoice? CreateNatural()
    {
        try
        {
            var natural = SapiFrenchVoices().Where(IsNaturalName).ToList();
            var name = natural.FirstOrDefault(n => n.Contains("Denise", StringComparison.OrdinalIgnoreCase)) ?? natural.FirstOrDefault();
            return name is null ? null : new SapiVoice(name);
        }
        catch (Exception ex)
        {
            Log.Write($"Voix naturelles indisponibles : {ex.Message}");
            return null;
        }
    }

    public static IVoice Fallback()
    {
        var french = WinRtSynthesizer.AllVoices
            .Where(v => v.Language.StartsWith("fr", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var info = french.FirstOrDefault(v => v.DisplayName.Contains("Julie", StringComparison.OrdinalIgnoreCase))
            ?? french.FirstOrDefault()
            ?? WinRtSynthesizer.DefaultVoice;

        return new WinRtVoice(info);
    }

    static List<string> SapiFrenchVoices()
    {
        using var probe = new SapiSynthesizer();
        return probe.GetInstalledVoices()
            .Where(v => v.Enabled && v.VoiceInfo?.Culture?.TwoLetterISOLanguageName == "fr")
            .Select(v => v.VoiceInfo.Name)
            .OfType<string>()
            .ToList();
    }
}
