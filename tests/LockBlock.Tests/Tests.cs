using System.IO;
using System.Runtime.CompilerServices;
using BusyGarden.Support;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)] // The folder of settings is one for all.

namespace LockBlock.Tests;

public sealed class Tests
{
    /// <summary>The tests never touch the settings of the person who runs them.</summary>
    [ModuleInitializer]
    internal static void Setup() => AppFolder.Path = Path.Combine(Path.GetTempPath(), "busy-physalis-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void ProtectionAsksWindowsOnlyWhenItChanges()
    {
        var (asked, freed, told) = (0, 0, 0);
        var protection = new Protection(() => { asked++; return true; }, () => freed++);
        protection.Changed += () => told++;
        protection.Set(false);
        Assert.Equal((0, 0, 0), (asked, freed, told));
        protection.Set(true);
        protection.Set(true);
        Assert.Equal((ProtectionState.On, 1, 0, 1), (protection.State, asked, freed, told));
        Assert.InRange(DateTime.Now - protection.Since, TimeSpan.Zero, TimeSpan.FromSeconds(5));
        protection.Toggle();
        Assert.Equal((ProtectionState.Off, 1, 1, 2), (protection.State, asked, freed, told));
    }

    [Fact]
    public void RefusalIsShownAndCanBeRepeated()
    {
        var (agrees, told) = (false, 0);
        var protection = new Protection(() => agrees, () => { });
        protection.Changed += () => told++;
        protection.Toggle();
        protection.Toggle();
        Assert.Equal((ProtectionState.Failed, 2), (protection.State, told));
        agrees = true;
        protection.Toggle();
        Assert.Equal(ProtectionState.On, protection.State);
    }

    [Fact]
    public void WindowsTakesTheRequestAndGivesItBack()
    {
        var power = new PowerRequestManager();
        Assert.True(power.Enable());
        Assert.True(power.IsEnabled);
        Assert.True(power.Enable());
        power.Disable();
        Assert.False(power.IsEnabled);
        Assert.True(power.Enable());
        power.Dispose();
        Assert.False(power.IsEnabled);
    }

    [Fact]
    public void SettingsAreKeptAndABrokenFileDoesNotStopTheProgram()
    {
        Assert.True(AppSettings.Load().ProtectAtStart);
        Assert.True(new AppSettings { ProtectAtStart = false, ShowHint = false, Language = "English", Pair = "berry" }.Save());
        var read = AppSettings.Load();
        Assert.Equal((false, false, true, "English", "berry"), (read.ProtectAtStart, read.ShowHint, read.Animation, read.Language, read.Pair));
        File.WriteAllText(AppFolder.Of("settings.json"), "{ broken");
        Assert.True(AppSettings.Load().ProtectAtStart);
        File.Delete(AppFolder.Of("settings.json"));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("\"C:\\new\\app\\LockBlock.exe\"", false)]
    [InlineData("\"C:\\NEW\\app\\lockblock.exe\"", false)]
    [InlineData("\"D:\\old one\\LockBlock.exe\"", true)]
    [InlineData("\"D:\\old\\Another.exe\"", false)]
    public void OldCopyInAutostartIsRecognised(string? registered, bool other) =>
        Assert.Equal(other, StartupRegistration.IsOther(registered, "\"C:\\new\\app\\LockBlock.exe\""));

    [Fact]
    public void OldCopyIsSeenWhileItRuns()
    {
        var name = @"Local\LockBlock.Test." + Guid.NewGuid().ToString("N");
        using var started = new ManualResetEventSlim();
        using var stop = new ManualResetEventSlim();
        var old = new Thread(() =>
        {
            using var mutex = new Mutex(true, name, out _); // As version 1 does.
            started.Set();
            stop.Wait();
        });
        old.Start();
        started.Wait();
        using var copy = new OldCopy(name);
        Assert.True(copy.Runs);
        stop.Set();
        old.Join();
        Assert.False(copy.Runs);
        using (new Mutex(true, name, out var first)) Assert.False(first); // Version 1 would leave at once.
    }

    [Fact]
    public void JournalHasOnlyTheStateAndThePlaceOfAnError()
    {
        var services = new Services(true);
        services.Log(ProtectionState.On);
        services.Log(ProtectionState.Off);
        services.Log(ProtectionState.Failed);
        try { throw new IOException(@"C:\Users\somebody\secret.txt"); }
        catch (IOException error) { services.Log("crash", error); }
        var journal = File.ReadAllText(AppFolder.Of("events.jsonl"));
        Assert.Contains("protection_on", journal);
        Assert.Contains("protection_off", journal);
        Assert.Contains("Refused", journal);
        Assert.Contains("System.IO.IOException", journal);
        Assert.DoesNotContain("secret", journal);
    }

    [Fact]
    public void ReleasesOfVersionOneAreNotUpdates() => Assert.Null(BuildVersion.Parse("v1.0.1"));

    /// <summary>Every page, the menu and the hint in both languages and themes.</summary>
    [Fact]
    public void AllWindowsAreDrawn()
    {
        var (path, folder, code) = (AppFolder.Path, Path.Combine(AppFolder.Path, "pictures"), -1);
        var thread = new Thread(() => code = Pictures.Make(folder));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        AppFolder.Path = path;
        Assert.Equal(0, code);
        Assert.Equal(1 + 4 * 11, Directory.GetFiles(folder, "*.png").Length);
    }
}
