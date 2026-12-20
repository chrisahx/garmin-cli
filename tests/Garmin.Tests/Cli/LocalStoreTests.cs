using Garmin.Cli.Auth;
using Garmin.Cli.Storage;

namespace Garmin.Tests.Cli;

/// <summary>Covers T007-TC01, T007-TC02 and T007-TC08 (AC1/AC5): open/migrate, state-lock serialization, logout protocol.</summary>
public sealed class LocalStoreTests
{
    [Fact]
    public async Task OpenAsync_TwiceAgainstSameDataDir_SingleDbAndSharedData()
    {
        using TempDirectory temp = new();
        string dataDir = temp.Combine("data");

        using LocalStore storeA = new(dataDir);
        await storeA.OpenAsync();
        storeA.SaveCredentials([1, 2, 3], KeyProvider.Native);

        using LocalStore storeB = new(dataDir);
        await storeB.OpenAsync();

        // A single garmin.db and state.lock exist for the data dir.
        Assert.Equal(storeA.DatabasePath, storeB.DatabasePath);
        Assert.True(File.Exists(storeA.DatabasePath));
        Assert.True(File.Exists(storeA.LockFilePath));
        Assert.Equal("garmin.db", Path.GetFileName(storeA.DatabasePath));
        Assert.Equal("state.lock", Path.GetFileName(storeA.LockFilePath));

        // Migrations ran (both tables queryable) and instance B sees instance A's row.
        CredentialRow? row = storeB.GetCredentials();
        Assert.NotNull(row);
        Assert.Equal(SingletonRowId, row.Id);
        Assert.Equal(new byte[] { 1, 2, 3 }, row.EncryptedSecrets);
        Assert.Equal((int)KeyProvider.Native, row.KeyProvider);
        Assert.Null(storeB.GetPendingKeyCleanup());
    }

    [Fact]
    public async Task OpenAsync_AppliesMigrationsToFreshDatabase()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Combine("data"));

        await store.OpenAsync();

        // No credentials yet, but the schema is queryable (migration applied on open).
        Assert.Null(store.GetCredentials());
        Assert.Null(store.GetPendingKeyCleanup());
    }

    [Fact]
    public async Task LockAsync_SecondCallerWaitsUntilFirstReleases()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);
        await store.OpenAsync();

        await using StateLock first = await store.LockAsync();

        Task<StateLock> secondTask = store.LockAsync();
        Assert.False(secondTask.IsCompleted, "second caller must block while the first holds the lock");

        await Task.Delay(300); // first holds past several retry intervals
        await first.DisposeAsync();

        await using StateLock second = await secondTask;
        Assert.True(secondTask.IsCompleted);
    }

    [Fact]
    public async Task LockAsync_HeldBeyondCap_ThrowsLockTimeout()
    {
        using TempDirectory temp = new();
        using LocalStore blocker = new(temp.Path);
        await blocker.OpenAsync();
        await using StateLock held = await blocker.LockAsync();

        using LocalStore store = new(temp.Path, lockTimeout: TimeSpan.FromMilliseconds(300));

        LockTimeoutException exception = await Assert.ThrowsAsync<LockTimeoutException>(() => store.LockAsync());
        Assert.Contains("state.lock", exception.Message);
    }

    [Fact]
    public async Task LockAsync_CancellationWhileWaiting_ThrowsOperationCanceled()
    {
        using TempDirectory temp = new();
        using LocalStore blocker = new(temp.Path);
        await blocker.OpenAsync();
        await using StateLock held = await blocker.LockAsync();

        using CancellationTokenSource cancellationTokenSource = new(50);
        using LocalStore store = new(temp.Path);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => store.LockAsync(cancellationTokenSource.Token));
    }

    [Fact]
    public async Task BeginLogout_DeletesCredentialsAndInsertsCleanupInOneSaveChanges()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);
        await store.OpenAsync();
        store.SaveCredentials([9, 9], KeyProvider.Native);

        store.BeginLogout(KeyProvider.Native);

        // Credentials and the cleanup intent appear together (single SaveChanges).
        Assert.Null(store.GetCredentials());
        KeyCleanupRow? cleanup = store.GetPendingKeyCleanup();
        Assert.NotNull(cleanup);
        Assert.Equal(SingletonRowId, cleanup.Id);
        Assert.Equal((int)KeyProvider.Native, cleanup.KeyProvider);
    }

    [Fact]
    public async Task BeginLogout_ExternalProvider_RecordsNoCleanupIntent()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);
        await store.OpenAsync();
        store.SaveCredentials([9, 9], KeyProvider.External);

        store.BeginLogout(KeyProvider.External);

        // External keys are never deleted (D011), so no pending cleanup may block re-login.
        Assert.Null(store.GetCredentials());
        Assert.Null(store.GetPendingKeyCleanup());
    }

    [Fact]
    public async Task PendingKeyCleanup_BlocksCredentialRecreation_UntilCleared()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);
        await store.OpenAsync();
        store.SaveCredentials([1], KeyProvider.Native);

        // Logout whose key deletion failed (T008 keeps the cleanup row until the deletion
        // succeeds): credentials are gone, the cleanup intent persists.
        store.BeginLogout(KeyProvider.Native);
        Assert.Null(store.GetCredentials());
        Assert.NotNull(store.GetPendingKeyCleanup());

        // Re-creating credentials while the cleanup is pending is blocked (AC5).
        Assert.Throws<InvalidOperationException>(() => store.SaveCredentials([2], KeyProvider.Native));
        Assert.Null(store.GetCredentials());

        // Re-running the logout primitive while a cleanup is pending is a safe no-op.
        store.BeginLogout(KeyProvider.Native);
        Assert.NotNull(store.GetPendingKeyCleanup());

        // After the key deletion succeeded and the cleanup row was cleared, the store is usable.
        store.ClearKeyCleanup();
        Assert.Null(store.GetPendingKeyCleanup());
        store.SaveCredentials([2], KeyProvider.Native);
        Assert.NotNull(store.GetCredentials());
    }

    [Fact]
    public async Task BeginLogout_FailingKeyDeletionKeepsCleanupPending_UntilRetrySucceeds()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);
        await store.OpenAsync();
        store.SaveCredentials([1], KeyProvider.Native);

        // T008's logout protocol with a failing keyring: the storage-side logout commits
        // (credentials gone, cleanup row pending), then the native key deletion fails. The
        // exception must propagate and the cleanup row must persist so the deletion is retried.
        FakeNativeTokenStore native = new();
        native.Set(TokenKeys.NativeEntryName, new byte[32]);
        native.ThrowOnDelete = new InvalidOperationException("keyring locked");
        TokenKeys keys = new(
            new FileTokenKey(temp.Combine("data", "garmin.db"), temp.Combine("config")),
            static () => null,
            () => native);

        store.BeginLogout(KeyProvider.Native);
        Assert.Null(store.GetCredentials());
        Assert.NotNull(store.GetPendingKeyCleanup());

        Assert.Throws<InvalidOperationException>(() => keys.Delete(KeyProvider.Native));
        Assert.NotNull(store.GetPendingKeyCleanup()); // still pending: retryable
        Assert.Throws<InvalidOperationException>(() => store.SaveCredentials([2], KeyProvider.Native));

        // The vault becomes available again: the retried deletion succeeds and only then may the
        // cleanup row be cleared, unblocking credential re-creation.
        native.ThrowOnDelete = null;
        keys.Delete(KeyProvider.Native);
        Assert.Null(native.GetBytes(TokenKeys.NativeEntryName));

        store.ClearKeyCleanup();
        store.SaveCredentials([2], KeyProvider.Native);
        Assert.NotNull(store.GetCredentials());
    }

    [Fact]
    public async Task BeginLogout_WithoutCredentials_IsNoOp()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);
        await store.OpenAsync();

        store.BeginLogout(KeyProvider.Native);

        Assert.Null(store.GetCredentials());
        Assert.Null(store.GetPendingKeyCleanup());
    }

    [Fact]
    public async Task SaveCredentials_UpsertsSingleRow()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);
        await store.OpenAsync();

        store.SaveCredentials([1], KeyProvider.Native);
        store.SaveCredentials([2], KeyProvider.File);

        CredentialRow? row = store.GetCredentials();
        Assert.NotNull(row);
        Assert.Equal(SingletonRowId, row.Id);
        Assert.Equal(new byte[] { 2 }, row.EncryptedSecrets);
        Assert.Equal((int)KeyProvider.File, row.KeyProvider);
    }

    [Fact]
    public async Task Accessors_BeforeOpen_Throw()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);

        Assert.Throws<InvalidOperationException>(() => store.GetCredentials());
        Assert.Throws<InvalidOperationException>(() => store.SaveCredentials([1], KeyProvider.Native));
    }

    private const int SingletonRowId = 1;
}
