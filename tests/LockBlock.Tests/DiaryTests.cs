using System.IO;
using System.Text.Json;
using BusyGarden.Support;
using Xunit;

namespace LockBlock.Tests;

/// <summary>A failure can be repeated from the journal, and there is nothing of the person in it.</summary>
public sealed class DiaryTests : IDisposable
{
    private readonly (string Path, string Usual) before = (AppFolder.Path, AppFolder.Usual);

    public DiaryTests() => AppFolder.Path = AppFolder.Usual = Path.Combine(before.Path, Guid.NewGuid().ToString("N"));
    public void Dispose() => (AppFolder.Path, AppFolder.Usual) = before;

    private static JsonElement[] Lines(string? folder = null) =>
        [.. File.ReadAllLines(Path.Combine(folder ?? AppFolder.Path, "events.jsonl")).Select(line => JsonDocument.Parse(line).RootElement)];
    private static string Operation(JsonElement line) => line.GetProperty("operation").GetString()!;
    private static JsonElement Field(JsonElement line, string name) => line.GetProperty("attributes").GetProperty(name);

    [Fact]
    public void RunIsSeenFromStartToExit()
    {
        var diary = new Diary(Services.About(), "usual");
        diary.Start("windows");
        diary.Changed("state", ("theme", "Dark"));
        diary.Changed("state", ("theme", "Dark"));
        diary.Changed("state", ("theme", "Light"));
        diary.Protection(ProtectionState.Failed, "thread_state", 5, 12);
        try { throw new IOException(@"C:\Users\somebody\secret.txt"); }
        catch (IOException error) { diary.Failed(error); }
        diary.Ready();
        diary.Exit("person");
        diary.Exit("other");
        var lines = Lines();
        Assert.Equal(["start", "state", "state", "protection_on", "crash", "ready", "exit"], lines.Select(Operation));
        Assert.Single(lines.Select(line => Field(line, "run").GetString()).Distinct());
        Assert.All(lines, line => Assert.InRange(line.GetProperty("attributes").EnumerateObject().Count(), 2, 20));
        Assert.Equal(("windows", "usual"), (Field(lines[0], "by").GetString(), Field(lines[0], "mode").GetString()));
        Assert.Equal((5, 12), (Field(lines[3], "code").GetInt32(), Field(lines[3], "ms").GetInt32()));
        Assert.Equal("IOException", lines[4].GetProperty("error").GetProperty("type").GetString());
        Assert.Equal("person", Field(lines[^1], "why").GetString());
        Assert.DoesNotContain("secret", File.ReadAllText(AppFolder.Of("events.jsonl")));
    }

    [Fact]
    public void HungCopyIsNamed()
    {
        new Diary(Services.About(), "usual").Hung();
        var line = Assert.Single(Lines());
        Assert.Equal(("start", "failed", "NotResponding", "rescue"), (Operation(line), line.GetProperty("status").GetString(), line.GetProperty("error").GetProperty("type").GetString(), Field(line, "mode").GetString()));
    }

    /// <summary>The stand plays GitHub with a delay, and the journal has the outcome and the time.</summary>
    [Theory]
    [InlineData("none", UpdateState.NoReleases, null)]
    [InlineData("new", UpdateState.Available, null)]
    [InlineData("fails", UpdateState.Failed, "ConnectionError")]
    public async Task StandPlaysGitHub(string updates, UpdateState state, string? problem)
    {
        var diary = new Diary(Services.About(), "stand");
        using var services = new Services(diary, true, () => true, new Stand { Updates = updates, UpdatesMs = 300 });
        await services.Checker.CheckAsync();
        await services.Checker.CheckAsync();
        Assert.Equal(state, services.Checker.State);
        Assert.False(services.Feedback.CanSend);
        var line = Assert.Single(Lines()); // The same answer is not written twice.
        Assert.Equal(("update_check", "stand"), (Operation(line), Field(line, "mode").GetString()));
        Assert.InRange(Field(line, "ms").GetInt32(), 250, 30_000);
        Assert.Equal(problem, line.TryGetProperty("error", out var error) ? error.GetProperty("type").GetString() : null);
    }

    [Fact]
    public void StandPlaysWindowsAndHasItsOwnName()
    {
        File.WriteAllText(Path.Combine(Directory.CreateDirectory(AppFolder.Path).FullName, "stand.json"), """{ "power_agrees": false, "power_ms": 1, "updates": "new", "updates_ms": 5, "window": true, "toggle_s": 60 }""");
        var stand = Stand.Read(AppFolder.Path);
        Assert.Equal((false, 1, "new", 5), (stand.Power(), stand.PowerMs, stand.Updates, stand.UpdatesMs));
        Assert.Equal((true, 60), (stand.Window, stand.ToggleS));
        Assert.True(Stand.Read(Path.Combine(AppFolder.Path, "nothing")).Power());
        Assert.Equal(Stand.NameOf(AppFolder.Path), Stand.NameOf(AppFolder.Path.ToUpperInvariant() + "\\"));
        Assert.NotEqual(Stand.NameOf(AppFolder.Path), Stand.NameOf(AppFolder.Usual + "1"));
    }

    /// <summary>A report from --demo has the lines of the usual program, and every line of the trial is marked.</summary>
    [Fact]
    public void ReportOfATrialTellsAboutTheUsualProgram()
    {
        new Diary(Services.About(), "usual").Start("person");
        AppFolder.Path = AppFolder.Of("demo");
        var diary = new Diary(Services.About(), "demo");
        diary.Start("person");
        diary.Journal.Add(new JournalEvent("x", "succeeded", "update_verify")); // As Busy Garden writes it.
        using var services = new Services(diary, true, () => true);
        services.Gather();
        Assert.Equal(["usual", "demo", "demo"], Lines(AppFolder.Of("report")).Select(line => Field(line, "mode").GetString()));
        var report = Feedback.Describe(services.Feedback.Build(true, "words", null));
        Assert.Contains("\"mode\":\"usual\"", report);
        Assert.Contains("\"mode\":\"demo\"", report);
    }

    [Fact]
    public void SourceOfSettingsIsKnown()
    {
        Assert.Equal("first", AppSettings.Load().Source);
        new AppSettings().Save();
        Assert.Equal("kept", AppSettings.Load().Source);
        File.WriteAllText(AppFolder.Of("settings.json"), "{ broken");
        Assert.Equal("broken", AppSettings.Load().Source);
        File.WriteAllText(AppFolder.Of("settings.json"), """{ "Schema": 2 }""");
        Assert.Equal("newer", AppSettings.Load().Source);
    }

    [Fact]
    public void ScreensHaveOnlyNumbers() => Assert.Matches(@"^(\d+x\d+@\d+(, )?)*$", Place.Screens());
}
