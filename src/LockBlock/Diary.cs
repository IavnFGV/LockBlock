using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using BusyGarden.Support;

namespace LockBlock;

/// <summary>
/// What a failure can be repeated from: how the program was started, what is chosen, where it works, whom it asked and how long the answer took.
/// Names of the lines and fields are in docs/journal.md. Fields are listed by hand: nothing is copied from a file or from the text of an error.
/// </summary>
internal sealed class Diary(AppInfo app, string mode)
{
    private readonly string run = Guid.NewGuid().ToString("N")[..8];
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Dictionary<string, string> last = [];
    private (string Outcome, double Took)? checkedLast;
    private bool ended;

    /// <summary>The same file for the lines that Busy Garden writes itself.</summary>
    internal Journal Journal { get; } = new(app);

    /// <summary>usual, demo, stand, updated or rescue.</summary>
    internal string Mode { get; set; } = mode;

    internal void Start(string by) => Add("start", null, ("by", by));

    /// <summary>The first copy runs and does not answer this one.</summary>
    internal void Hung()
    {
        Mode = "rescue";
        Add("start", new EventError("NotResponding", null, null), ("by", "person"));
    }

    internal void Ready() => Add("ready", null, ("ms", clock.ElapsedMilliseconds));

    /// <summary>Once. A run without it was broken off.</summary>
    internal void Exit(string why)
    {
        if (ended) return;
        ended = true;
        Add("exit", null, ("why", why), ("minutes", (long)clock.Elapsed.TotalMinutes));
    }

    /// <summary>A line that is written again only when something in it is different.</summary>
    internal void Changed(string operation, params (string Name, object? Value)[] fields)
    {
        var now = string.Join("|", fields.Select(field => field.Value));
        if (last.TryGetValue(operation, out var before) && before == now) return;
        last[operation] = now;
        Add(operation, null, fields);
    }

    internal void Protection(ProtectionState state, string way, int code, long took) => Add(state == ProtectionState.Off ? "protection_off" : "protection_on",
        state == ProtectionState.Failed ? new EventError("Refused", null, null) : null, ("way", way), ("code", code), ("ms", took));

    /// <summary>Somebody outside was asked: another program, Windows, the network.</summary>
    internal void Asked(string operation, string? problem, long took, params (string Name, object? Value)[] fields)
    {
        // The look for updates repeats every hour without a network: only news of it are written.
        if (operation == "update_check")
        {
            var outcome = problem ?? "";
            if (checkedLast is { } old && old.Outcome == outcome && took < Math.Max(3 * old.Took, 2000)) return;
            checkedLast = (outcome, took);
        }
        Add(operation, problem == null ? null : new EventError(problem, null, null), [.. fields, ("ms", took)]);
    }

    /// <summary>The kind of the error and the places in the code. Its message may hold a path of the user. The program goes on.</summary>
    internal void Failed(Exception error) => Add(Crash.Operation, Crash.Describe(error), ("goes_on", true));

    private void Add(string operation, EventError? error, params (string Name, object? Value)[] fields)
    {
        var all = new Dictionary<string, JsonElement> { ["run"] = JsonSerializer.SerializeToElement(run), ["mode"] = JsonSerializer.SerializeToElement(Mode) };
        foreach (var (name, value) in fields) all[name] = JsonSerializer.SerializeToElement(value);
        Journal.Add(new JournalEvent(Guid.NewGuid().ToString(), error == null ? "succeeded" : "failed", operation, error, Attributes: all));
    }

    /// <summary>
    /// A report from --demo has to tell about the usual program: its lines and then those of the trial, every one marked.
    /// </summary>
    /// <param name="usual">The folder of the usual program.</param>
    /// <param name="trial">The folder of the trial; the joined journal is put into "report" there.</param>
    internal static void Join(string usual, string trial)
    {
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(trial, "report")).FullName;
            File.WriteAllLines(Path.Combine(target, "events.jsonl"), [.. Lines(usual), .. Lines(trial).Select(Mark)]);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } // The report will just know less.

        static string[] Lines(string folder) => Path.Combine(folder, "events.jsonl") is var file && File.Exists(file) ? File.ReadAllLines(file) : [];

        static string Mark(string line)
        {
            try
            {
                if (JsonNode.Parse(line) is not JsonObject item) return line;
                if (item["attributes"] is not JsonObject fields) item["attributes"] = fields = [];
                fields["mode"] ??= "demo";
                return item.ToJsonString();
            }
            catch (JsonException) { return line; }
        }
    }
}

/// <summary>Writes down how a request to the network has ended and how long the answer took. Addresses and content are not written.</summary>
internal sealed class Asking(Diary diary, string operation, HttpMessageHandler? instead) : DelegatingHandler(
    // As Busy Garden does by itself: a redirect could carry the key to another address, so it checks every one.
    instead ?? new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(15) })
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        var clock = Stopwatch.StartNew();
        try
        {
            var response = await base.SendAsync(request, cancel).ConfigureAwait(false);
            var code = (int)response.StatusCode;
            diary.Asked(operation, code < 400 ? null : $"Http{code}", clock.ElapsedMilliseconds, ("code", code));
            return response;
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException)
        {
            diary.Asked(operation, error is HttpRequestException { HttpRequestError: var kind } ? kind.ToString() : "NoAnswer", clock.ElapsedMilliseconds);
            throw;
        }
    }
}
