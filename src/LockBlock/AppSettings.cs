using System.IO;
using System.Text.Json;

namespace LockBlock;

/// <summary>The choices of the user.</summary>
public sealed class AppSettings
{
    /// <summary>Raised when an older version would read the file wrongly. A file without the number is as old as the first ones.</summary>
    internal const int Known = 1;
    public int Schema { get; set; } = Known;

    /// <summary>Turn protection on when the program starts.</summary>
    public bool ProtectAtStart { get; set; } = true;
    public bool ShowHint { get; set; } = true;
    public bool Animation { get; set; } = true;
    public string Theme { get; set; } = "System";
    public string Language { get; set; } = "System";
    public string? Pair { get; set; }

    /// <summary>Look for a new version once a day.</summary>
    public bool CheckUpdates { get; set; } = true;

    /// <summary>Where these come from, for the journal: first, kept, broken, newer, unreadable or reset.</summary>
    internal string Source { get; set; } = "first";

    /// <summary>False before the very first start of a version with settings.</summary>
    internal static bool Exist => File.Exists(AppFolder.Of("settings.json"));

    /// <summary>A file that cannot be understood, or is of a newer version, is put aside, or the next Save would wipe it.</summary>
    public static AppSettings Load()
    {
        var file = AppFolder.Of("settings.json");
        try
        {
            if (!Exist) return new();
            var source = "broken";
            try
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file));
                if (settings is { Schema: >= 1 and <= Known })
                {
                    settings.Source = "kept";
                    return settings;
                }
                if (settings is { Schema: > Known }) source = "newer";
            }
            catch (JsonException) { }
            File.Move(file, AppFolder.Of("settings.broken.json"), overwrite: true);
            return new() { Source = source };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return new() { Source = "unreadable" }; }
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
