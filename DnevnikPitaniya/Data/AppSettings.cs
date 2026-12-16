using System.IO;
using System.Text.Json;
namespace DnevnikPitaniya;

public sealed class AppSettings
{
    public bool UseKilojoules { get; set; }
    public int? ActiveProfileId { get; set; }
    public static AppSettings Current { get; private set; } = Load();
    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DnevnikPitaniya", "settings.json");
    private static AppSettings Load()
    {
        try { return File.Exists(SettingsPath)
            ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new()
            : new(); }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        { return new(); }
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        string temporary = SettingsPath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this));
        File.Move(temporary, SettingsPath, true);
    }
}
