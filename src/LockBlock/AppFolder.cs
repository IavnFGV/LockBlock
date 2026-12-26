namespace LockBlock;

/// <summary>Settings and the journal. They live outside the program: an update replaces its folder.</summary>
internal static class AppFolder
{
    /// <summary>Of the usual program, also while a trial works in a folder of its own.</summary>
    internal static string Usual { get; set; } = System.IO.Path.Combine(
        Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? System.IO.Path.GetTempPath(), "LockBlock"); // The test of the installer gives its own folder.

    internal static string Path { get; set; } = Usual;

    internal static string Of(string name) => System.IO.Path.Combine(Path, name);
}
