using System.Diagnostics;
using System.IO;
using BusyGarden.Support;

namespace LockBlock;

/// <summary>Updates, the journal and messages to the developer.</summary>
internal sealed class Services
{
    private readonly Journal journal;

    internal AppInfo App { get; }
    internal UpdateChecker Checker { get; }
    internal UpdateDownload Download { get; }
    internal UpdateInstall Install { get; }
    internal Feedback Feedback { get; }

    /// <summary>It has become known whether there is a new version.</summary>
    internal event Action? Checked;

    internal Services(bool demo)
    {
        var folder = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        App = AppInfo.From(typeof(Services).Assembly, "lockblock", "IavnFGV/LockBlock", "BusyPhysalis", AppFolder.Path, "{B7D9F0A4-52C6-4E1B-8C35-2F64A91D7E08}") with
        {
            ReportSettings = Path.Combine(folder, "report-hub.json"),
            InstallRoot = Path.GetDirectoryName(folder) ?? folder,
            ExeName = "LockBlock.exe",
        };
        journal = new Journal(App);
        Checker = new UpdateChecker(App);
        Download = new UpdateDownload(App, journal);
        Install = new UpdateInstall(App, journal, demo);
        Feedback = new Feedback(App, journal);
    }

    internal bool HasUpdate => Checker.State == UpdateState.Available;

    /// <summary>Once after the start, without words if there is no network.</summary>
    internal async Task CheckQuietly()
    {
        if (!App.Version.Released) return;
        await Checker.CheckAsync();
        Told();
    }

    internal void Told() => Checked?.Invoke();

    internal void Log(ProtectionState state) => journal.Add(new JournalEvent(Guid.NewGuid().ToString(), state == ProtectionState.Failed ? "failed" : "succeeded",
        state == ProtectionState.Off ? "protection_off" : "protection_on", state == ProtectionState.Failed ? new EventError("Refused", null, null) : null));

    /// <summary>The kind of the error and the place in the code. Its message may hold a path of the user.</summary>
    internal void Log(string operation, Exception error)
    {
        var places = new StackTrace(error).GetFrames().Select(frame => frame.GetMethod()).Where(method => method != null)
            .Select(method => $"   at {method!.DeclaringType?.FullName}.{method.Name}");
        journal.Add(new JournalEvent(Guid.NewGuid().ToString(), "failed", operation, new EventError(error.GetType().FullName, null, string.Join("\n", places))));
    }
}
