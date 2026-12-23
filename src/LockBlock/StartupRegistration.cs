using System.IO;
using Microsoft.Win32;

namespace LockBlock;

/// <summary>Start together with Windows: a line in HKCU\...\Run. Its name is the old one, or there would be two lines.</summary>
internal static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "LockBlock";

    internal static bool IsEnabled() => string.Equals(Registered(), Command, StringComparison.OrdinalIgnoreCase);

    /// <summary>LockBlock from another folder starts with Windows, for example version 1.</summary>
    internal static bool OtherCopy() => IsOther(Registered(), Command);

    internal static bool IsOther(string? registered, string own) =>
        registered != null && !string.Equals(registered, own, StringComparison.OrdinalIgnoreCase)
        && Path.GetFileName(registered.Trim('"')).Equals("LockBlock.exe", StringComparison.OrdinalIgnoreCase);

    internal static bool SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
            if (enabled) key.SetValue(ValueName, Command, RegistryValueKind.String);
            else key.DeleteValue(ValueName, false);
            return IsEnabled() == enabled;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return false; }
    }

    private static string? Registered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) as string;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return null; }
    }

    private static string Command => $"\"{Environment.ProcessPath}\"";
}
