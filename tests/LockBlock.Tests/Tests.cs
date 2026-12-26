using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using BusyGarden.Motion;
using BusyGarden.Motion.Data;
using BusyGarden.Support;
using BusyGarden.Wpf;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)] // The folder of settings is one for all.

namespace LockBlock.Tests;

public sealed class Tests
{
    /// <summary>The tests never touch the settings of the person who runs them.</summary>
    [ModuleInitializer]
    internal static void Setup() => AppFolder.Usual = AppFolder.Path = Path.Combine(Path.GetTempPath(), "busy-physalis-tests-" + Guid.NewGuid().ToString("N"));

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
        File.WriteAllText(AppFolder.Of("settings.json"), """{ "ShowHint": false }"""); // Written before the number of the schema.
        Assert.False(AppSettings.Load().ShowHint);
        File.Delete(AppFolder.Of("settings.json"));
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("null")]
    [InlineData("""{ "Theme": 3 }""")]
    [InlineData("""{ "Schema": 2, "ProtectAtStart": false }""")] // Of a newer version.
    public void BrokenSettingsAreKeptAside(string text)
    {
        Directory.CreateDirectory(AppFolder.Path);
        File.WriteAllText(AppFolder.Of("settings.json"), text);
        Assert.True(AppSettings.Load().ProtectAtStart);
        Assert.True(new AppSettings().Save());
        Assert.Equal(text, File.ReadAllText(AppFolder.Of("settings.broken.json")));
        File.Delete(AppFolder.Of("settings.json"));
        File.Delete(AppFolder.Of("settings.broken.json"));
    }

    /// <summary>Every key of the code is in both dictionaries, and nothing there is left over.</summary>
    [Fact]
    public void DictionariesAndCodeHaveTheSameKeys()
    {
        var folder = Path.Combine(Home(), "..", "..", "src", "LockBlock");
        HashSet<string> Read(string language) =>
            [.. JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(folder, "texts", language + ".json")))!.Keys];
        var code = string.Concat(Directory.GetFiles(folder, "*.cs").Select(File.ReadAllText));
        var used = Regex.Matches(code, @"\bSpeech\.Text\(""([^""]+)""").Select(match => match.Groups[1].Value).ToArray();
        Assert.Equal(Regex.Count(code, @"\bSpeech\.Text\("), used.Length); // A key made in the code cannot be checked.
        var russian = Read("ru");
        Assert.Equal(russian.Order(), Read("en").Order());
        Assert.Equal(russian.Order(), used.Distinct().Order());
    }

    /// <summary>The second copy believes an old build, waits for a new one and does not wait for ever.</summary>
    [Fact]
    public void SecondCopyWaitsForTheAnswerOfTheFirst()
    {
        var name = @"Local\LockBlock.Test." + Guid.NewGuid().ToString("N");
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset);
        Assert.True(Program.Answers(show, name, TimeSpan.Zero));
        Assert.True(show.WaitOne(0));

        using var answer = new EventWaitHandle(true, EventResetMode.ManualReset, name); // The answer to somebody before.
        Assert.False(Program.Answers(show, name, TimeSpan.FromMilliseconds(100)));
        Assert.True(show.WaitOne(0));

        var shown = ThreadPool.RegisterWaitForSingleObject(show, (_, _) => answer.Set(), null, Timeout.Infinite, false);
        Assert.True(Program.Answers(show, name, TimeSpan.FromSeconds(10)));
        shown.Unregister(null);
    }

    /// <summary>The movie of an installation begins with almost nothing, only grows, and its waiting starts where it ends.</summary>
    [Fact]
    public void LanternIsMadeWhileAnUpdateIsInstalled()
    {
        var lantern = Lantern.Of(Flower.Get("physalis"))!;
        double Long(double share) => Unfolding.Lines(lantern.Draw(Unfolding.Pose(share), 144).Lines, share).Sum(line => line.Points.Length);
        Assert.Equal(0, Long(0));
        var steps = Enumerable.Range(0, 101).Select(i => Long(i / 100.0)).ToArray();
        Assert.Equal(steps.Order(), steps);
        Assert.Equal(lantern.Draw(LanternPose.Lit, 144).Lines.Sum(line => line.Points.Length), steps[^1]);
        Assert.Equal(LanternPose.Lit, Unfolding.Pose(1));
        foreach (var moment in new[] { 0, .5, 1 }) Assert.Equal(0, Unfolding.Wait(moment).Strength);
    }

    private static string Home([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;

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
    public void ReleasesOfVersionOneAreNotUpdates() => Assert.Null(BuildVersion.Parse("v1.0.1"));

    /// <summary>Every page, the menu and the hint in both languages and themes, and then the life of the same window.</summary>
    [OnGitHubFact]
    public void AllWindowsAreDrawnAndLive()
    {
        var (path, folder, code) = (AppFolder.Path, Path.Combine(AppFolder.Path, "pictures"), -1);
        Exception? problem = null; // Or the test would only say that something is wrong.
        var thread = new Thread(() => code = Pictures.Make(folder, async (app, window) =>
        {
            try
            {
                Assert.False(Keyboard.Taken, "The pictures took the keyboard");
                await Live(app, window);
            }
            catch (Exception error) { problem = error; }
        }));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        AppFolder.Usual = AppFolder.Path = path;
        Assert.True(problem == null, problem?.ToString());
        Assert.Equal(0, code);
        Assert.Equal(1 + 2 + 4 * (12 + 2 + 5 + 5), Directory.GetFiles(folder, "*.png").Length);
    }

    private static async Task Live(App app, MainWindow window)
    {
        // Another language comes into the open window, nothing stays in the old one.
        Speech.Choose(LanguageChoice.Russian);
        app.Protection.Set(true);
        Speech.Choose(LanguageChoice.English);
        foreach (var section in Enumerable.Range(0, window.Count))
        {
            window.Section = section;
            await Pictures.Settle();
            var words = Parts<TextBlock>(window).Select(block => block.Text).Append(window.Title)
                .Concat(Parts<FrameworkElement>(window).Select(AutomationProperties.GetName));
            Assert.Empty(words.Where(text => Regex.IsMatch(text, "[А-Яа-яЁё]") && text != "Русский").Distinct());
        }

        // The usual settings come back, and the choices of the window show them.
        window.Section = 1;
        (app.Settings.ProtectAtStart, app.Settings.ShowHint, app.Settings.CheckUpdates, app.Settings.Pair) = (false, false, false, "berry");
        (app.Settings.Theme, app.Settings.Language, app.Settings.Animation, app.WithWindows) = ("Dark", "English", false, true);
        app.Theme.ChoosePair("berry");
        Press("Reset settings");
        await Pictures.Settle();
        Press("Cancel");
        Assert.Equal("berry", app.Settings.Pair);
        Press("Reset settings");
        await Pictures.Settle();
        Press("Reset");
        Assert.Equal(JsonSerializer.Serialize(new AppSettings()), JsonSerializer.Serialize(AppSettings.Load()));
        Assert.Equal((ThemeChoice.System, LanguageChoice.System, "old", false), (app.Theme.Choice, Speech.Choice, app.Theme.Pair.Id, app.WithWindows));
        Assert.Equal(ProtectionState.On, app.Protection.State);
        var journal = File.ReadAllLines(AppFolder.Of("events.jsonl"));
        Assert.Contains("\"operation\":\"state\"", journal[^1]);
        Assert.Contains("\"settings\":\"reset\"", journal[^1]);
        window.Section = 0;
        Animations.User = false;
        await Pictures.Settle();
        Assert.Equal([true, false, true], Parts<CheckBox>(window).Where(check => check.IsVisible).Select(check => check.IsChecked == true));

        await Keyboard.Walk(app, window);
        await Flash.Watch(app, window);

        // The window of the program waits while the movie of the installation is drawn.
        var (movie, clock) = (Unfolding.Movie(), System.Diagnostics.Stopwatch.StartNew());
        for (var i = 0; i < 100; i++)
        {
            var frame = new DrawingVisual();
            using (var canvas = frame.RenderOpen())
            {
                movie.Draw(canvas, new Rect(0, 0, 144, 144), i / 99.0);
                movie.Ready!(canvas, new Rect(0, 0, 144, 144), i / 100.0);
            }
            new System.Windows.Media.Imaging.RenderTargetBitmap(144, 144, 96, 96, PixelFormats.Pbgra32).Render(frame);
        }
        Console.WriteLine($"The movie is drawn in {clock.ElapsedMilliseconds} ms");
        Assert.InRange(clock.Elapsed.TotalSeconds, 0, 10);

        app.Protection.Set(true);
        window.Section = 0;

        // The cross hides the window and protection goes on; the exit closes everything.
        window.Close();
        await Pictures.Settle();
        Assert.False(window.IsVisible);
        Assert.Equal(ProtectionState.On, app.Protection.State);
        Speech.Choose(LanguageChoice.Russian);
        window.Show();
        await Pictures.Settle();
        Assert.Equal("Физалис", window.Title);
        window.Close();
        await Pictures.Settle();
        app.End("person");
        Assert.Empty(app.Windows);

        void Press(string name) => Parts<Button>(window).Single(button => button.IsVisible && button.Content as string == name)
            .RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }

    internal static IEnumerable<T> Parts<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T part) yield return part;
            foreach (var inner in Parts<T>(child)) yield return inner;
        }
    }
}
