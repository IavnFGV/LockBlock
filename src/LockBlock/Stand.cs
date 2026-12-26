using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LockBlock;

/// <summary>
/// --stand: a failure from a report is repeated here, beside the working program. Its folder holds settings.json and stand.json,
/// Windows and GitHub are played: they answer as stand.json says and after its delays. Nothing outside is asked. See docs/journal.md.
/// </summary>
internal sealed class Stand
{
    public bool PowerAgrees { get; set; } = true;
    public int PowerMs { get; set; }

    /// <summary>none, new or fails.</summary>
    public string Updates { get; set; } = "none";
    public int UpdatesMs { get; set; }

    /// <summary>For measuring: the window is open outside the screen and takes no keyboard, protection is turned on and off every so many seconds.</summary>
    public bool Window { get; set; }
    public int ToggleS { get; set; }

    internal static Stand Read(string folder)
    {
        var file = Path.Combine(folder, "stand.json");
        return File.Exists(file) ? JsonSerializer.Deserialize<Stand>(File.ReadAllText(file), new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }) ?? new() : new();
    }

    /// <summary>One copy for a folder, not for the computer.</summary>
    internal static string NameOf(string folder) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)).ToUpperInvariant())))[..12];

    /// <summary>Windows holds the thread of the windows while it thinks, and so does this.</summary>
    internal bool Power()
    {
        Thread.Sleep(PowerMs);
        return PowerAgrees;
    }

    /// <summary>GitHub with no releases, with a new one, or none at all. There is nothing to download from it.</summary>
    internal HttpMessageHandler Network() => new Played(this);

    private sealed class Played(Stand stand) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            await Task.Delay(stand.UpdatesMs, cancel).ConfigureAwait(false);
            if (stand.Updates == "fails") throw new HttpRequestException(HttpRequestError.ConnectionError);
            if (request.RequestUri!.Host != "api.github.com") return new(HttpStatusCode.NotFound);
            const string name = "9.0.0-build.9999";
            var release = $$"""{"draft":false,"prerelease":false,"tag_name":"v{{name}}","body":"Stand","published_at":null,"assets":[{"name":"BusyPhysalis-{{name}}-win-x64-setup.exe","state":"uploaded"}]}""";
            return new(HttpStatusCode.OK) { Content = new StringContent(stand.Updates == "new" ? $"[{release}]" : "[]") };
        }
    }
}
