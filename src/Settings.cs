using System.Text.Json;

namespace Lecto;

sealed class Settings
{
    public const double MinSpeed = 0.8;
    public const double MaxSpeed = 2.4;

    static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Lecto", "reglages.json");

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public double Speed { get; set; } = 1.4;

    public double Volume { get; set; } = 1;

    /// <summary>Nom de la voix choisie, ou null pour prendre la meilleure disponible.</summary>
    public string? Voice { get; set; }

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath) && JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) is { } settings)
            {
                settings.Speed = Math.Clamp(settings.Speed, MinSpeed, MaxSpeed);
                settings.Volume = Math.Clamp(settings.Volume, 0, 1);
                return settings;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Log.Write($"Réglages illisibles, valeurs par défaut : {ex.Message}");
        }

        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, Json));
            File.Move(temporary, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write($"Enregistrement des réglages impossible : {ex.Message}");
        }
    }
}
