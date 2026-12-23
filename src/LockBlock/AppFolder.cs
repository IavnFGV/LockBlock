namespace LockBlock;

/// <summary>Settings and the journal. They live outside the program: an update replaces its folder.</summary>
internal static class AppFolder
{
    internal static string Path { get; set; } = System.IO.Path.Combine(
        Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? System.IO.Path.GetTempPath(), "LockBlock"); // The test of the installer gives its own folder.

    internal static string Of(string name) => System.IO.Path.Combine(Path, name);
}
