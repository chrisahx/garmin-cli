using System.Net;
using System.Text.Json;
using Garmin.Cli;
using Garmin.Cli.Auth;
using Garmin.Cli.Output;
using Garmin.Cli.Storage;

namespace Garmin.Tests.Cli;

/// <summary>
/// Command-level coverage through <see cref="CliApplication"/>: the D013 output contract,
/// exit codes and the auth command surface (T008-TC01…TC12). Every host seam is faked; the
/// process boundary (Program.cs) is verified by running the built executable.
/// </summary>
public sealed class AuthCommandTests
{
    // T008-TC01: `auth login` with an env key exits 0, persists encrypted credentials and never
    // prints key material; the token endpoint receives the ApiKey authorization header.
    [Fact]
    public async Task Login_JsonMode_PersistsCredentialsAndPrintsDataWithoutKeyMaterial()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-1");
        harness.Handler.EnqueueText(TestJwt.Create(harness.Clock.UtcNow + TimeSpan.FromHours(2)));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "auth", "login"]);

        Assert.Equal(0, exitCode);
        string stdout = harness.Output.ToString();
        using JsonDocument document = JsonDocument.Parse(stdout);
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("native", data.GetProperty("keyProvider").GetString());
        Assert.False(stdout.Contains("key-1", StringComparison.Ordinal)); // The key is never printed.
        Assert.Equal("ApiKey key-1", Assert.Single(harness.Handler.Requests).GetHeader("Authorization"));
        Assert.NotNull(harness.Store.GetCredentials());
    }

    // T008-TC02: noninteractive `auth login` without an env key exits 2 with guidance; no prompt,
    // no network, nothing persisted.
    [Fact]
    public async Task Login_NoninteractiveWithoutEnvironmentKey_Exits2WithGuidanceAndPersistsNothing()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        CliApplication app = harness.CreateApp(); // The prompt seam throws if a prompt is attempted.

        int exitCode = await app.RunAsync(["--json", "auth", "login"]);

        Assert.Equal(2, exitCode);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("missing_api_key", error.GetProperty("code").GetString());
        string message = error.GetProperty("message").GetString()!;
        Assert.Contains("GARMIN_PERSONAL_API_KEY", message);
        Assert.Contains("interactive", message);
        Assert.Empty(harness.Handler.Requests);
        Assert.Null(harness.Store.GetCredentials());
    }

    // T008-TC03: a rejected key (401) exits 3 with actionable guidance; nothing is persisted.
    [Fact]
    public async Task Login_Unauthorized_Exits3WithoutPersisting()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-1");
        harness.Handler.EnqueueJson("""{"error":"invalid_key"}""", HttpStatusCode.Unauthorized);
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "auth", "login"]);

        Assert.Equal(3, exitCode);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("auth_failed", error.GetProperty("code").GetString());

        // TC03: the guidance must be actionable — it names the rejected credential and the remedy.
        string message = error.GetProperty("message").GetString()!;
        Assert.Contains("rejected", message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("personal API key", message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("garmin auth login", message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(harness.Store.GetCredentials());
    }

    // T008-TC04 (b): `auth login` is refused while GARMIN_ACCESS_TOKEN is set (mixing modes).
    [Fact]
    public async Task Login_AccessTokenEnvironmentSet_IsRefusedWithMixingModesError()
    {
        using AuthHarness harness = new();
        harness.Env.Set(LocalAuth.AccessTokenVariable, "tok-env");
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "auth", "login"]);

        Assert.Equal(2, exitCode);
        Assert.Contains("GARMIN_ACCESS_TOKEN", harness.Output.ToString());
        Assert.Empty(harness.Handler.Requests);
    }

    // T008-TC08 (command level): `auth status` reports the three states with zero HTTP calls.
    [Fact]
    public async Task Status_JsonMode_ReportsAllThreeStatesWithoutHttp()
    {
        // signed_out
        using (AuthHarness harness = new())
        {
            await harness.InitializeAsync();
            CliApplication app = harness.CreateApp();

            Assert.Equal(0, await app.RunAsync(["--json", "auth", "status"]));
            using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
            Assert.Equal("signed_out", document.RootElement.GetProperty("data").GetProperty("state").GetString());
            Assert.Empty(harness.Handler.Requests);
        }

        // local (+ provider + cached expiry)
        using (AuthHarness harness = new())
        {
            await harness.InitializeAsync();
            harness.SeedCredentials(
                "key-1",
                "cached-token",
                harness.Clock.UtcNow + TimeSpan.FromHours(2),
                KeyProvider.Native
            );
            CliApplication app = harness.CreateApp();

            Assert.Equal(0, await app.RunAsync(["--json", "auth", "status"]));
            using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
            JsonElement data = document.RootElement.GetProperty("data");
            Assert.Equal("local", data.GetProperty("state").GetString());
            Assert.Equal("native", data.GetProperty("keyProvider").GetString());
            Assert.True(data.TryGetProperty("cachedTokenExpiresAt", out _));
            Assert.Empty(harness.Handler.Requests);
        }

        // environment
        using (AuthHarness harness = new())
        {
            harness.Env.Set(LocalAuth.AccessTokenVariable, "tok-env");
            CliApplication app = harness.CreateApp();

            Assert.Equal(0, await app.RunAsync(["--json", "auth", "status"]));
            using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
            Assert.Equal("environment", document.RootElement.GetProperty("data").GetProperty("state").GetString());
            Assert.Empty(harness.Handler.Requests);
        }
    }

    // T008-TC09 (command level): logout deletes credentials + Native key; a failed deletion keeps
    // the cleanup pending and the next login is refused with retry-logout guidance.
    [Fact]
    public async Task Logout_DeletesCredentialsAndBlocksNextLoginUntilCleanupRetried()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials("key-1", null, null, KeyProvider.Native);
        CliApplication app = harness.CreateApp();

        Assert.Equal(0, await app.RunAsync(["--json", "auth", "logout"]));
        Assert.Null(harness.Store.GetCredentials());
        Assert.Null(harness.Store.GetPendingKeyCleanup());
        Assert.Null(harness.NativeStore.GetBytes(harness.NativeEntryName));

        // A logout whose key deletion fails leaves the cleanup pending…
        harness.SeedCredentials("key-2", null, null, KeyProvider.Native);
        harness.NativeStore.ThrowOnDelete = new IOException("vault unavailable");
        Assert.Equal(0, await app.RunAsync(["--json", "auth", "logout"]));
        Assert.NotNull(harness.Store.GetPendingKeyCleanup());
        harness.NativeStore.ThrowOnDelete = null;

        // …and the next login is refused with retry guidance (exit 1, local_error).
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-3");
        int exitCode = await app.RunAsync(["--json", "auth", "login"]);
        Assert.Equal(1, exitCode);
        // The capture holds one JSON line per invocation; the last line is this command's output.
        string lastLine = harness.Output.ToString().Trim().Split('\n').Last();
        using JsonDocument document = JsonDocument.Parse(lastLine);
        Assert.Equal("local_error", document.RootElement.GetProperty("error").GetProperty("code").GetString());
        Assert.Contains("logout", document.RootElement.GetProperty("error").GetProperty("message").GetString()!);
        Assert.Null(harness.Store.GetCredentials()); // Still refused: nothing was stored.
    }

    // T008-TC23 (added, command level): the full logout-retry protocol through the command
    // surface — a failed deletion keeps the cleanup pending, the retried logout completes it
    // (exit 0, keyCleanupCompleted in the JSON data) and the next login succeeds; human mode
    // renders the completion line (F001 regression).
    [Fact]
    public async Task Logout_RetryAfterFailedDeletion_CompletesCleanupAndUnblocksLogin()
    {
        // JSON mode.
        using (AuthHarness harness = new())
        {
            await harness.InitializeAsync();
            harness.SeedCredentials("key-1", null, null, KeyProvider.Native);
            harness.NativeStore.ThrowOnDelete = new IOException("vault unavailable");
            CliApplication app = harness.CreateApp();

            Assert.Equal(0, await app.RunAsync(["--json", "auth", "logout"]));
            Assert.NotNull(harness.Store.GetPendingKeyCleanup());

            // The vault recovers; the retried logout completes the protocol.
            harness.NativeStore.ThrowOnDelete = null;
            Assert.Equal(0, await app.RunAsync(["--json", "auth", "logout"]));
            Assert.Null(harness.Store.GetPendingKeyCleanup());
            Assert.Null(harness.NativeStore.GetBytes(harness.NativeEntryName));

            // The capture holds one JSON line per invocation; the last line is the retried logout.
            string lastLine = harness.Output.ToString().Trim().Split('\n').Last();
            using JsonDocument document = JsonDocument.Parse(lastLine);
            JsonElement data = document.RootElement.GetProperty("data");
            Assert.False(data.GetProperty("wasSignedIn").GetBoolean());
            Assert.True(data.GetProperty("keyCleanupCompleted").GetBoolean());
            Assert.False(data.GetProperty("pendingKeyCleanup").GetBoolean());

            // Login now succeeds.
            harness.Env.Set(LocalAuth.ApiKeyVariable, "key-2");
            harness.Handler.EnqueueText(TestJwt.Create(harness.Clock.UtcNow + TimeSpan.FromHours(2)));
            Assert.Equal(0, await app.RunAsync(["--json", "auth", "login"]));
            Assert.NotNull(harness.Store.GetCredentials());
        }

        // Human mode renders the completion line without a JSON envelope.
        using (AuthHarness harness = new())
        {
            await harness.InitializeAsync();
            harness.SeedCredentials("key-1", null, null, KeyProvider.Native);
            harness.NativeStore.ThrowOnDelete = new IOException("vault unavailable");
            CliApplication app = harness.CreateApp();

            Assert.Equal(0, await app.RunAsync(["auth", "logout"]));
            harness.NativeStore.ThrowOnDelete = null;

            Assert.Equal(0, await app.RunAsync(["auth", "logout"]));
            string stdout = harness.Output.ToString();
            Assert.Contains("key cleanup completed", stdout);
            Assert.DoesNotContain("\"data\"", stdout);
        }
    }

    // T008-TC18 (command level): a File-key fallback login prints the file_key_storage warning
    // inside the JSON data payload (AC1).
    [Fact]
    public async Task Login_FileKeyFallback_JsonDataCarriesFileKeyStorageWarning()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-1");
        harness.NativeStore.ThrowOnSet = new IOException("no secret service available");
        harness.Handler.EnqueueText(TestJwt.Create(harness.Clock.UtcNow + TimeSpan.FromHours(2)));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "auth", "login"]);

        Assert.Equal(0, exitCode);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("file", data.GetProperty("keyProvider").GetString());
        JsonElement warning = Assert.Single(data.GetProperty("warnings").EnumerateArray());
        Assert.Equal("file_key_storage", warning.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(warning.GetProperty("message").GetString()));
    }

    // T008-TC10: the JSON contract — success and failure are each exactly one JSON object on
    // stdout (no ANSI), with exit codes 0 and 3.
    [Fact]
    public async Task JsonContract_SuccessAndFailure_AreSingleObjectsWithDocumentedExitCodes()
    {
        // (a) successful `auth status`
        using (AuthHarness harness = new())
        {
            await harness.InitializeAsync();
            harness.SeedCredentials(
                "key-1",
                "cached-token",
                harness.Clock.UtcNow + TimeSpan.FromHours(2),
                KeyProvider.Native
            );
            CliApplication app = harness.CreateApp();

            int exitCode = await app.RunAsync(["--json", "auth", "status"]);

            Assert.Equal(0, exitCode);
            string stdout = harness.Output.ToString();
            Assert.False(stdout.Contains('\u001b')); // No ANSI in JSON mode.
            Assert.DoesNotContain("\n", stdout.TrimEnd()); // Exactly one line / one object.
            using JsonDocument document = JsonDocument.Parse(stdout);
            Assert.True(document.RootElement.TryGetProperty("data", out _));
            Assert.False(document.RootElement.TryGetProperty("error", out _));
        }

        // (b) forced API failure: `auth login` against a 401.
        using (AuthHarness harness = new())
        {
            await harness.InitializeAsync();
            harness.Env.Set(LocalAuth.ApiKeyVariable, "key-1");
            harness.Handler.EnqueueJson("""{"error":"invalid_key"}""", HttpStatusCode.Unauthorized);
            CliApplication app = harness.CreateApp();

            int exitCode = await app.RunAsync(["--json", "auth", "login"]);

            Assert.Equal(3, exitCode);
            string stdout = harness.Output.ToString();
            Assert.False(stdout.Contains('\u001b'));
            using JsonDocument document = JsonDocument.Parse(stdout);
            JsonElement error = document.RootElement.GetProperty("error");
            Assert.Equal("auth_failed", error.GetProperty("code").GetString());
            Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
            Assert.False(document.RootElement.TryGetProperty("data", out _));
        }
    }

    // T008-TC11: human mode renders state/provider/expiry as plain text — no JSON envelope.
    [Fact]
    public async Task Status_HumanMode_RendersTextWithoutJsonEnvelope()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials(
            "key-1",
            "cached-token",
            harness.Clock.UtcNow + TimeSpan.FromHours(2),
            KeyProvider.Native
        );
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["auth", "status"]);

        Assert.Equal(0, exitCode);
        string stdout = harness.Output.ToString();
        Assert.Contains("state: local", stdout);
        Assert.Contains("key provider: native", stdout);
        Assert.Contains("cached token expires", stdout);
        Assert.DoesNotContain("\"data\"", stdout);
        Assert.DoesNotContain("{", stdout);
    }

    // T008-TC12 (partial): help exits 0 for the root and the auth branch. Full rendering of the
    // command tree is verified by running the built executable (task verification step).
    [Fact]
    public async Task Help_ExitsZeroForRootAndAuthBranch()
    {
        using AuthHarness harness = new();
        CliApplication app = harness.CreateApp();

        Assert.Equal(0, await app.RunAsync(["--help"]));
        Assert.Equal(0, await app.RunAsync(["auth", "--help"]));
    }

    // D013: usage/parse errors exit 2 with the invalid_argument code (Spectre parse exceptions
    // have internal constructors, so the mapping is proven end-to-end here).
    [Fact]
    public async Task UnknownCommand_Exits2WithInvalidArgumentCode()
    {
        using AuthHarness harness = new();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "bogus"]);

        Assert.Equal(2, exitCode);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        Assert.Equal("invalid_argument", document.RootElement.GetProperty("error").GetProperty("code").GetString());
    }
}
