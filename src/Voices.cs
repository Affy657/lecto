using System.Speech.Synthesis;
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

    public SapiVoice(string name, bool isNatural)
    {
        synthesizer.SelectVoice(name);
        synthesizer.Rate = Rate;
        Name = name;
        IsNatural = isNatural;
    }

    public string Name { get; }

    public bool IsNatural { get; }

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
    public static IVoice Create(string? forced)
    {
        if (forced is not null)
        {
            var sapi = SapiFrenchVoices().FirstOrDefault(v => v.Name.Contains(forced, StringComparison.OrdinalIgnoreCase));
            if (sapi is not null)
                return new SapiVoice(sapi.Name, sapi.IsLocalNatural);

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
        var french = WinRtSynthesizer.AllVoices
            .Where(v => v.Language.StartsWith("fr", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var info = french.FirstOrDefault(v => v.DisplayName.Contains("Julie", StringComparison.OrdinalIgnoreCase))
            ?? french.FirstOrDefault()
            ?? WinRtSynthesizer.DefaultVoice;

        return new WinRtVoice(info);
    }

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
