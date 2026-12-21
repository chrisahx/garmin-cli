using System.Net;
using Garmin.Cli;
using Garmin.Cli.Auth;
using Garmin.Cli.Output;

// Composition root (decisions D005/D012): everything platform/host-dependent is resolved here
// and injected; nothing below reads the environment implicitly.

Func<string, string?> readEnvironment = Environment.GetEnvironmentVariable;

using CancellationTokenSource cancellation = new();
Console.CancelKeyPress += (_, eventArgs) =>
{
    // Map Ctrl+C to cancellation; it surfaces as exit code 1 through the D013 contract.
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

bool isInteractive = !Console.IsInputRedirected && !Console.IsOutputRedirected;

try
{
    using HttpClient httpClient = CreateHttpClient(readEnvironment);
    CliApplication application = new(
        ResolveDataDirectory(readEnvironment),
        httpClient,
        readEnvironment,
        TimeProvider.System,
        isInteractive,
        ConsoleSecretReader.Read);
    return await application.RunAsync(args, cancellation.Token);
}
#pragma warning disable CA1031 // The D013 contract maps EVERY escaping exception to an exit code; a narrow catch here would crash the CLI with a stack trace instead.
catch (Exception exception)
#pragma warning restore CA1031
{
    // Composition-root failures (e.g. an invalid GARMIN_PERSONAL_API_BASE_URL) never reach the
    // command layer; map them through the same D013 contract, including the --json mode, so
    // stdout always carries exactly one contract object.
    CommandOutput output = new(
        args.Any(argument => string.Equals(argument, "--json", StringComparison.Ordinal)),
        Console.Out);
    return output.WriteFailure(exception);
}

static string ResolveDataDirectory(Func<string, string?> readEnvironment)
{
    // D012: GARMIN_DATA_DIR overrides the state directory when set and non-empty.
    string? overrideDirectory = readEnvironment("GARMIN_DATA_DIR");
    if (!string.IsNullOrEmpty(overrideDirectory))
    {
        return overrideDirectory;
    }

    // %LOCALAPPDATA% (Windows) / ~/Library/Application Support (macOS) / ~/.local/share (Linux),
    // via SpecialFolder.LocalApplicationData with the ~/.local/share fallback on Unix.
    string applicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    if (string.IsNullOrEmpty(applicationData))
    {
        applicationData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".local",
            "share");
    }

    return Path.Combine(applicationData, "garmin-cli");
}

static HttpClient CreateHttpClient(Func<string, string?> readEnvironment)
{
    // D005: host-owned shared client — no redirects, no cookies, 15 s timeout.
    string baseUrl = readEnvironment("GARMIN_PERSONAL_API_BASE_URL") is { Length: > 0 } configured
        ? configured
        : "https://personal.connectapi.garmin.com";
    if (!baseUrl.EndsWith('/'))
    {
        baseUrl += "/";
    }

    // Parse the base address FIRST: an invalid GARMIN_PERSONAL_API_BASE_URL must fail before any
    // disposable exists. On the success path the client owns the handler and disposes it with the
    // caller's `using HttpClient`; if client construction fails, the catch disposes the handler,
    // so disposal happens exactly once on every path. CA2000 cannot see the BCL ownership
    // transfer, hence the scoped suppression (same convention as CliApplication's CA1031 pragma).
#pragma warning disable CA2000 // The HttpClient owns the handler on the success path (disposed with the caller's using); the catch owns it on the failure path.
    Uri baseAddress = new(baseUrl);
    SocketsHttpHandler handler = new()
    {
        AllowAutoRedirect = false,
        UseCookies = false,
    };
    try
    {
        return new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(15),
            BaseAddress = baseAddress,
        };
    }
    catch
    {
        handler.Dispose();
        throw;
    }
#pragma warning restore CA2000
}
