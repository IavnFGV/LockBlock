using System.IO;
using System.Text.Json;

namespace LockBlock;

/// <summary>The choices of the user.</summary>
public sealed class AppSettings
{
    /// <summary>Turn protection on when the program starts.</summary>
    public bool ProtectAtStart { get; set; } = true;
    public bool ShowHint { get; set; } = true;
    public bool Animation { get; set; } = true;
    public string Theme { get; set; } = "System";
    public string Language { get; set; } = "System";
    public string? Pair { get; set; }

    /// <summary>False before the very first start of a version with settings.</summary>
    internal static bool Exist => File.Exists(AppFolder.Of("settings.json"));

    public static AppSettings Load()
    {
        try
        {
            if (Exist) return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppFolder.Of("settings.json"))) ?? new();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { }
        return new();
    }

    /// <returns>False when the disk did not take it: the choice lasts until the program ends.</returns>
    public bool Save()
    {
        try
        {
            Directory.CreateDirectory(AppFolder.Path);
            var file = AppFolder.Of("settings.json");
            File.WriteAllText(file + ".new", JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(file + ".new", file, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
    }

    internal static T Choice<T>(string name) where T : struct, Enum => Enum.TryParse<T>(name, out var value) ? value : default;
}
