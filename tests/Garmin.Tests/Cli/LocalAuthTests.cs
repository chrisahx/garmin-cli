using System.Runtime.InteropServices;
using System.Text;
using Garmin.Cli;
using Garmin.Cli.Auth;
using Garmin.Cli.Output;
using Garmin.Cli.Storage;
using Garmin.Core;

namespace Garmin.Tests.Cli;

/// <summary>
/// Unit-level coverage of the CLI token lifecycle (D003/D009-D012) against real temp-dir SQLite
/// storage and fakes for every host seam. Command-level coverage (exit codes, JSON contract) lives
/// in <see cref="AuthCommandTests"/>.
/// </summary>
public sealed class LocalAuthTests
{
    // T008-TC01: login with GARMIN_PERSONAL_API_KEY validates via the token endpoint and persists
    // encrypted credentials with the recorded Native provider.
    [Fact]
    public async Task LoginAsync_EnvironmentKey_PersistsEncryptedCredentialsWithNativeProvider()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-1");
        harness.Handler.EnqueueText(TestJwt.Create(harness.Clock.UtcNow + TimeSpan.FromHours(2)));

        AuthLoginResult result = await harness.Auth.LoginAsync();

        // The token endpoint was called with the ApiKey authorization scheme.
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/personalapitoken-service/personal-api/personal-api-key/token", request.Uri?.AbsolutePath);
        Assert.Equal("ApiKey key-1", request.GetHeader("Authorization"));

        // Credentials persisted encrypted; a decrypt round-trip yields the API key and the minted token.
        CredentialRow? row = harness.Store.GetCredentials();
        Assert.NotNull(row);
        Assert.Equal((int)KeyProvider.Native, row.KeyProvider);
        EncryptedSecretRecord? record = harness.ReadStoredRecord();
        Assert.NotNull(record);
        Assert.Equal("key-1", record.ApiKey);
        Assert.Equal(result.TokenExpiresAt, record.CachedTokenExpiresAt);
        Assert.NotNull(record.CachedAccessToken);

        // Key material is never exposed: the raw blob holds no plaintext key.
        Assert.False(Encoding.UTF8.GetString(row.EncryptedSecrets).Contains("key-1", StringComparison.Ordinal));
        Assert.Equal(KeyProvider.Native, result.KeyProvider);
        Assert.Empty(result.Warnings);
    }

    // T008-TC13: an invalid GARMIN_ENCRYPTION_KEY (16 bytes) fails hard BEFORE any network call,
    // with guidance about the key length.
    [Fact]
    public async Task LoginAsync_InvalidEncryptionKey_FailsBeforeAnyNetworkCallWithLengthGuidance()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.Env.Set(TokenKeys.EnvironmentKeyVariable, Convert.ToBase64String(new byte[16]));
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-1");

        InvalidEncryptionKeyException exception = await Assert.ThrowsAsync<InvalidEncryptionKeyException>(() =>
            harness.Auth.LoginAsync()
        );

        Assert.Contains("32 bytes", exception.Message);
        Assert.Contains("16", exception.Message);
        Assert.Empty(harness.Handler.Requests); // No token-endpoint request was made.
        Assert.Null(harness.Store.GetCredentials()); // Nothing was persisted.
    }

    // T008-TC04 (b): login is refused while GARMIN_ACCESS_TOKEN is set — mixing modes is an error.
    [Fact]
    public async Task LoginAsync_AccessTokenEnvironmentSet_IsRefusedWithMixingModesError()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.Env.Set(LocalAuth.AccessTokenVariable, "tok-env");
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-1");

        InvalidArgumentsException exception = await Assert.ThrowsAsync<InvalidArgumentsException>(() =>
            harness.Auth.LoginAsync()
        );

        Assert.Contains("GARMIN_ACCESS_TOKEN", exception.Message);
        Assert.Empty(harness.Handler.Requests);
        Assert.Null(harness.Store.GetCredentials());
    }

    // T008-TC14 (added): the interactive hidden-prompt path supplies the API key when no env key
    // is present and prompts are allowed.
    [Fact]
    public async Task LoginAsync_InteractivePrompt_UsesEnteredKey()
    {
        string? promptedFor = null;
        using AuthHarness harness = new(allowInteractivePrompt: true, readSecret: prompt =>
        {
            promptedFor = prompt;
            return "key-from-prompt";
        });
        await harness.InitializeAsync();
        harness.Handler.EnqueueText(TestJwt.Create(harness.Clock.UtcNow + TimeSpan.FromHours(2)));

        AuthLoginResult result = await harness.Auth.LoginAsync();

        Assert.NotNull(promptedFor);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("ApiKey key-from-prompt", request.GetHeader("Authorization"));
        Assert.Equal("key-from-prompt", harness.ReadStoredRecord()?.ApiKey);
        Assert.Equal(KeyProvider.Native, result.KeyProvider);
    }

    // T008-TC15 (added): without prompts allowed and without an env key, login fails with the
    // missing_api_key code and guidance — no prompt attempted, nothing persisted.
    [Fact]
    public async Task LoginAsync_NoEnvironmentKeyAndNoPrompt_FailsWithMissingApiKeyGuidance()
    {
        using AuthHarness harness = new(); // Prompts disallowed; the prompt seam throws if called.
        await harness.InitializeAsync();

        InvalidArgumentsException exception = await Assert.ThrowsAsync<InvalidArgumentsException>(() =>
            harness.Auth.LoginAsync()
        );

        Assert.Equal("missing_api_key", exception.ErrorCode);
        Assert.Contains("GARMIN_PERSONAL_API_KEY", exception.Message);
        Assert.Contains("interactive", exception.Message);
        Assert.Empty(harness.Handler.Requests);
        Assert.Null(harness.Store.GetCredentials());
    }

    // T008-TC04 (a): GARMIN_ACCESS_TOKEN is returned verbatim with zero DB access and no HTTP.
    [Fact]
    public async Task GetAccessTokenAsync_AccessTokenEnvironmentSet_ReturnsVerbatimWithoutAnyDbAccess()
    {
        using AuthHarness harness = new();
        harness.Env.Set(LocalAuth.AccessTokenVariable, "tok-env");
        // The store is deliberately never opened: stateless mode must not touch local state (D012).

        string token = await harness.Auth.GetAccessTokenAsync();

        Assert.Equal("tok-env", token);
        Assert.Empty(harness.Handler.Requests);
        Assert.False(Directory.Exists(harness.Store.DataDirectory));
    }

    // T008-TC05: no credentials row and no env token → LoginRequiredException with both remedies.
    [Fact]
    public async Task GetAccessTokenAsync_NoCredentials_ThrowsLoginRequiredWithGuidance()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();

        LoginRequiredException exception = await Assert.ThrowsAsync<LoginRequiredException>(async () =>
        {
            _ = await harness.Auth.GetAccessTokenAsync();
        });

        Assert.Contains("garmin auth login", exception.Message);
        Assert.Contains("GARMIN_ACCESS_TOKEN", exception.Message);
        Assert.Empty(harness.Handler.Requests);
    }

    // T008-TC06: a cached token valid beyond the 1-hour window is reused without any HTTP call.
    [Fact]
    public async Task GetAccessTokenAsync_CachedTokenWellWithinReuseWindow_IsReusedWithoutHttp()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials(
            "key-1",
            "cached-token",
            harness.Clock.UtcNow + TimeSpan.FromHours(3),
            KeyProvider.Native
        );

        string first = await harness.Auth.GetAccessTokenAsync();
        string second = await harness.Auth.GetAccessTokenAsync();

        Assert.Equal("cached-token", first);
        Assert.Equal("cached-token", second);
        Assert.Empty(harness.Handler.Requests); // The token endpoint was never called.
    }

    // T008-TC07: a cached token inside the 1-hour window triggers exactly one re-exchange; the
    // persisted record is updated (new cached token + expiry, API key unchanged) and re-encrypted.
    [Fact]
    public async Task GetAccessTokenAsync_CachedTokenNearExpiry_ReExchangesAndPersistsUpdatedRecord()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials(
            "key-1",
            "cached-token",
            harness.Clock.UtcNow + TimeSpan.FromMinutes(10),
            KeyProvider.Native
        );
        harness.Handler.EnqueueText(TestJwt.Create(harness.Clock.UtcNow + TimeSpan.FromHours(2)));

        string token = await harness.Auth.GetAccessTokenAsync();

        // Exactly one re-exchange happened, with the stored API key.
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("ApiKey key-1", request.GetHeader("Authorization"));
        Assert.Equal("header", token.Split('.')[0]); // The freshly minted token is returned.
        Assert.NotEqual("cached-token", token);

        // The persisted record carries the new cached token/expiry; the API key is unchanged.
        EncryptedSecretRecord? record = harness.ReadStoredRecord();
        Assert.NotNull(record);
        Assert.Equal("key-1", record.ApiKey);
        Assert.Equal(token, record.CachedAccessToken);
        Assert.Equal(harness.Clock.UtcNow + TimeSpan.FromHours(2), record.CachedTokenExpiresAt);

        // Still encrypted at rest: the raw blob contains no plaintext token or key.
        byte[] blob = harness.Store.GetCredentials()!.EncryptedSecrets;
        string blobText = System.Text.Encoding.UTF8.GetString(blob);
        Assert.False(blobText.Contains("key-1", StringComparison.Ordinal));
        Assert.False(blobText.Contains(token, StringComparison.Ordinal));
    }

    // T008-TC09: logout deletes the credentials row and the Native key; no KeyCleanup remains.
    [Fact]
    public async Task LogoutAsync_NativeCredentials_DeletesCredentialsAndKeyWithoutCleanupRow()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials("key-1", null, null, KeyProvider.Native);
        Assert.NotNull(harness.NativeStore.GetBytes(harness.NativeEntryName));

        AuthLogoutResult result = await harness.Auth.LogoutAsync();

        Assert.True(result.WasSignedIn);
        Assert.False(result.PendingKeyCleanup);
        Assert.Empty(result.Warnings);
        Assert.Null(harness.Store.GetCredentials());
        Assert.Null(harness.Store.GetPendingKeyCleanup());
        Assert.Null(harness.NativeStore.GetBytes(harness.NativeEntryName)); // The key was deleted.
    }

    // T008-TC09 (retry protocol): a failed key deletion keeps the KeyCleanup row, and the next
    // login is refused with retry-logout guidance.
    [Fact]
    public async Task LogoutAsync_KeyDeletionFailure_KeepsCleanupRowAndBlocksLogin()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials("key-1", null, null, KeyProvider.Native);
        harness.NativeStore.ThrowOnDelete = new IOException("vault unavailable");

        AuthLogoutResult result = await harness.Auth.LogoutAsync();

        Assert.True(result.WasSignedIn);
        Assert.True(result.PendingKeyCleanup);
        Assert.Single(result.Warnings);
        Assert.Equal(CliWarning.KeyCleanupPending, result.Warnings[0].Code);
        Assert.Null(harness.Store.GetCredentials()); // Credentials are gone.
        Assert.NotNull(harness.Store.GetPendingKeyCleanup()); // The cleanup intent persists.

        // A subsequent login is refused with actionable retry guidance.
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-1");
        InvalidOperationException loginException = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            harness.Auth.LoginAsync()
        );
        Assert.Contains("logout", loginException.Message);
        Assert.Empty(harness.Handler.Requests); // Refused before any network access.
    }

    // T008-TC09 (External): External keys are never deleted; no cleanup intent is recorded.
    [Fact]
    public async Task LogoutAsync_ExternalProvider_NeverDeletesTheKey()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials("key-1", null, null, KeyProvider.External);

        // An unrelated native entry must survive: logout honors the recorded provider only.
        harness.NativeStore.Set(harness.NativeEntryName, new byte[32]);

        AuthLogoutResult result = await harness.Auth.LogoutAsync();

        Assert.True(result.WasSignedIn);
        Assert.False(result.PendingKeyCleanup);
        Assert.Null(harness.Store.GetCredentials());
        Assert.Null(harness.Store.GetPendingKeyCleanup()); // External never schedules a cleanup.
        Assert.NotNull(harness.NativeStore.GetBytes(harness.NativeEntryName)); // Native store untouched.
        Assert.NotNull(harness.Env.Read(TokenKeys.EnvironmentKeyVariable)); // The env key is intact.
    }

    // T008-TC16 (added): logout while already signed out is an idempotent success.
    [Fact]
    public async Task LogoutAsync_AlreadySignedOut_IsIdempotentSuccess()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();

        AuthLogoutResult result = await harness.Auth.LogoutAsync();

        Assert.False(result.WasSignedIn);
        Assert.False(result.PendingKeyCleanup);
        Assert.Empty(result.Warnings);
        Assert.Null(harness.Store.GetPendingKeyCleanup());
    }

    // T008-TC20 (added): the Native retry protocol completes — when a logout's key deletion
    // failed, the retried logout (the very remedy the warning and the login refusal name)
    // deletes the key, clears the cleanup row and unblocks login (D009; F001 regression).
    [Fact]
    public async Task LogoutAsync_NativeKeyDeletionFailure_RetryCompletesCleanupAndUnblocksLogin()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials("key-1", null, null, KeyProvider.Native);
        harness.NativeStore.ThrowOnDelete = new IOException("vault unavailable");

        AuthLogoutResult failed = await harness.Auth.LogoutAsync();
        Assert.True(failed.PendingKeyCleanup);
        Assert.NotNull(harness.Store.GetPendingKeyCleanup());
        Assert.NotNull(harness.NativeStore.GetBytes(harness.NativeEntryName)); // The key survives.

        // The vault recovers; the retried logout must finish the protocol.
        harness.NativeStore.ThrowOnDelete = null;

        AuthLogoutResult retry = await harness.Auth.LogoutAsync();
        Assert.False(retry.WasSignedIn);
        Assert.True(retry.KeyCleanupCompleted);
        Assert.False(retry.PendingKeyCleanup);
        Assert.Empty(retry.Warnings);
        Assert.Null(harness.Store.GetPendingKeyCleanup()); // The cleanup row is gone.
        Assert.Null(harness.NativeStore.GetBytes(harness.NativeEntryName)); // The key is deleted.

        // Login is no longer blocked.
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-2");
        harness.Handler.EnqueueText(TestJwt.Create(harness.Clock.UtcNow + TimeSpan.FromHours(2)));
        AuthLoginResult login = await harness.Auth.LoginAsync();

        Assert.Equal(KeyProvider.Native, login.KeyProvider);
        Assert.NotNull(harness.Store.GetCredentials());
        Assert.Equal("key-2", harness.ReadStoredRecord()?.ApiKey);
    }

    // T008-TC21 (added): the File provider follows the same retry protocol — a failed key-file
    // deletion keeps the cleanup pending; once the keys directory is owner-only again, the
    // retried logout deletes the key, clears the row and unblocks login (D009; F001 regression).
    [Fact]
    public async Task LogoutAsync_FileKeyDeletionFailure_RetryCompletesCleanupAndUnblocksLogin()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return; // The fault injection below relies on Unix file modes (mirrors FileTokenKeyTests).
        }

        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials("key-1", null, null, KeyProvider.File);
        Assert.True(File.Exists(harness.FileTokenKey.KeyFilePath));

        // Fault: the keys directory stops being owner-only, so FileTokenKey.Delete's validation
        // fails and the first logout keeps the cleanup pending.
        string keysDirectory = Path.GetDirectoryName(harness.FileTokenKey.KeyFilePath)!;
        File.SetUnixFileMode(
            keysDirectory,
            UnixFileMode.UserRead
                | UnixFileMode.UserWrite
                | UnixFileMode.UserExecute
                | UnixFileMode.GroupRead
                | UnixFileMode.GroupExecute
        );

        AuthLogoutResult failed = await harness.Auth.LogoutAsync();
        Assert.True(failed.PendingKeyCleanup);
        Assert.Null(harness.Store.GetCredentials());
        KeyCleanupRow? cleanup = harness.Store.GetPendingKeyCleanup();
        Assert.NotNull(cleanup);
        Assert.Equal((int)KeyProvider.File, cleanup.KeyProvider);

        // The fault clears; the retried logout must finish the protocol.
        File.SetUnixFileMode(keysDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        AuthLogoutResult retry = await harness.Auth.LogoutAsync();
        Assert.False(retry.WasSignedIn);
        Assert.True(retry.KeyCleanupCompleted);
        Assert.False(retry.PendingKeyCleanup);
        Assert.Empty(retry.Warnings);
        Assert.Null(harness.Store.GetPendingKeyCleanup());
        Assert.False(File.Exists(harness.FileTokenKey.KeyFilePath)); // The key file is gone.

        // Login is no longer blocked.
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-2");
        harness.Handler.EnqueueText(TestJwt.Create(harness.Clock.UtcNow + TimeSpan.FromHours(2)));
        AuthLoginResult login = await harness.Auth.LoginAsync();

        Assert.NotNull(harness.Store.GetCredentials());
        Assert.Equal("key-2", harness.ReadStoredRecord()?.ApiKey);
    }

    // T008-TC22 (added): a retried logout whose deletion still fails keeps the cleanup pending
    // with the same guidance; login stays blocked (D009 failure semantics preserved on the
    // retry path).
    [Fact]
    public async Task LogoutAsync_RetryWhileDeletionStillFailing_KeepsCleanupPendingAndLoginBlocked()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials("key-1", null, null, KeyProvider.Native);
        harness.NativeStore.ThrowOnDelete = new IOException("vault unavailable");
        await harness.Auth.LogoutAsync();

        // Retry while the vault is still unavailable.
        AuthLogoutResult retry = await harness.Auth.LogoutAsync();
        Assert.False(retry.WasSignedIn);
        Assert.False(retry.KeyCleanupCompleted);
        Assert.True(retry.PendingKeyCleanup);
        CliWarning warning = Assert.Single(retry.Warnings);
        Assert.Equal(CliWarning.KeyCleanupPending, warning.Code);
        Assert.Contains("garmin auth logout", warning.Message);
        Assert.NotNull(harness.Store.GetPendingKeyCleanup()); // Still pending.
        Assert.NotNull(harness.NativeStore.GetBytes(harness.NativeEntryName)); // The key survives.

        // Login is still blocked with retry guidance and no network access.
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-1");
        InvalidOperationException loginException = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            harness.Auth.LoginAsync()
        );
        Assert.Contains("logout", loginException.Message);
        Assert.Empty(harness.Handler.Requests);
    }

    // T008-TC08 (1/3): no credentials row → state=signed_out, zero HTTP calls.
    [Fact]
    public async Task StatusAsync_NoCredentials_ReportsSignedOut()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();

        AuthStatusResult result = await harness.Auth.StatusAsync();

        Assert.Equal("signed_out", result.State);
        Assert.Null(result.KeyProvider);
        Assert.Null(result.CachedTokenExpiresAt);
        Assert.Empty(result.Warnings);
        Assert.Empty(harness.Handler.Requests); // status never calls the API.
    }

    // T008-TC08 (2/3): credentials present → state=local + key provider + cached expiry, zero HTTP.
    [Fact]
    public async Task StatusAsync_CredentialsPresent_ReportsLocalWithProviderAndExpiry()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        DateTimeOffset expiry = harness.Clock.UtcNow + TimeSpan.FromHours(2);
        harness.SeedCredentials("key-1", "cached-token", expiry, KeyProvider.Native);

        AuthStatusResult result = await harness.Auth.StatusAsync();

        Assert.Equal("local", result.State);
        Assert.Equal(KeyProvider.Native, result.KeyProvider);
        Assert.Equal(expiry, result.CachedTokenExpiresAt);
        Assert.Empty(result.Warnings);
        Assert.Empty(harness.Handler.Requests);
    }

    // T008-TC08 (3/3): GARMIN_ACCESS_TOKEN set → state=environment with zero DB access, zero HTTP.
    [Fact]
    public async Task StatusAsync_AccessTokenEnvironmentSet_ReportsEnvironmentWithoutDbAccess()
    {
        using AuthHarness harness = new();
        harness.Env.Set(LocalAuth.AccessTokenVariable, "tok-env");

        AuthStatusResult result = await harness.Auth.StatusAsync();

        Assert.Equal("environment", result.State);
        Assert.Null(result.KeyProvider);
        Assert.Null(result.CachedTokenExpiresAt);
        Assert.Empty(harness.Handler.Requests);
        Assert.False(Directory.Exists(harness.Store.DataDirectory)); // Stateless: no local state touched.
    }

    // T008-TC18 (added): when the native store is unavailable, login falls back to the File key
    // and emits the file_key_storage warning (AC1); credentials persist under the File provider.
    [Fact]
    public async Task LoginAsync_NativeStoreUnavailable_FallsBackToFileKeyWithWarning()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.Env.Set(LocalAuth.ApiKeyVariable, "key-1");
        harness.NativeStore.ThrowOnSet = new IOException("no secret service available");
        harness.Handler.EnqueueText(TestJwt.Create(harness.Clock.UtcNow + TimeSpan.FromHours(2)));

        AuthLoginResult result = await harness.Auth.LoginAsync();

        Assert.Equal(KeyProvider.File, result.KeyProvider);
        CliWarning warning = Assert.Single(result.Warnings);
        Assert.Equal(CliWarning.FileKeyStorage, warning.Code);

        // The credentials persist encrypted under the recorded File provider and stay decryptable.
        CredentialRow? row = harness.Store.GetCredentials();
        Assert.NotNull(row);
        Assert.Equal((int)KeyProvider.File, row.KeyProvider);
        EncryptedSecretRecord? record = harness.ReadStoredRecord();
        Assert.NotNull(record);
        Assert.Equal("key-1", record.ApiKey);
    }

    // T008-TC19 (added): a fresh login rebuilds the record, so a stale cached token from a
    // previous login is never carried over (AC1/D009).
    [Fact]
    public async Task LoginAsync_ReLogin_ReplacesStaleCachedTokenFields()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials(
            "old-key",
            "old-cached-token",
            harness.Clock.UtcNow + TimeSpan.FromHours(5),
            KeyProvider.Native
        );
        harness.Env.Set(LocalAuth.ApiKeyVariable, "new-key");
        string freshToken = TestJwt.Create(harness.Clock.UtcNow + TimeSpan.FromHours(2));
        harness.Handler.EnqueueText(freshToken);

        AuthLoginResult result = await harness.Auth.LoginAsync();

        EncryptedSecretRecord? record = harness.ReadStoredRecord();
        Assert.NotNull(record);
        Assert.Equal("new-key", record.ApiKey);
        Assert.Equal(freshToken, record.CachedAccessToken); // The stale cached token is gone.
        Assert.Equal(result.TokenExpiresAt, record.CachedTokenExpiresAt);
    }

    // T008-TC17 (added): an unreadable credentials record still reports state + provider, with a
    // warning and no expiry — status degrades gracefully instead of failing.
    [Fact]
    public async Task StatusAsync_UnreadableRecord_ReportsLocalWithWarning()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.SeedCredentials(
            "key-1",
            "cached-token",
            harness.Clock.UtcNow + TimeSpan.FromHours(2),
            KeyProvider.External
        );

        // Replace the protecting env key with an invalid one: the recorded External key is unusable.
        harness.Env.Set(TokenKeys.EnvironmentKeyVariable, Convert.ToBase64String(new byte[16]));

        AuthStatusResult result = await harness.Auth.StatusAsync();

        Assert.Equal("local", result.State);
        Assert.Equal(KeyProvider.External, result.KeyProvider);
        Assert.Null(result.CachedTokenExpiresAt);
        Assert.Single(result.Warnings);
        Assert.Equal(CliWarning.CredentialsUnreadable, result.Warnings[0].Code);
        Assert.Empty(harness.Handler.Requests);
    }
}
