using Garmin.Cli.Auth;
using Garmin.Cli.Storage;

namespace Garmin.Tests.Cli;

/// <summary>Covers T007-TC01, T007-TC02 and T007-TC08 (AC1/AC5): open/migrate, state-lock serialization, logout protocol.</summary>
public sealed class LocalStoreTests
{
    [Fact]
    public void StoragePaths_AreAbsoluteAndNormalizedAtConstruction()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Combine(".", "data"));
        FileTokenKey key = new(store.DatabasePath, temp.Combine(".", "config"));

        Assert.Equal(temp.Combine("data", "garmin.db"), store.DatabasePath);
        Assert.Equal(temp.Combine("data", "state.lock"), store.LockFilePath);
        Assert.Equal(Path.GetFullPath(key.KeyFilePath), key.KeyFilePath);
    }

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

        // F7/TC02 regression: re-check immediately before releasing — the second caller must
        // still be blocked at the moment of release, not merely at first observation.
        Assert.False(secondTask.IsCompleted, "second caller must still be blocked immediately before release");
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
    public async Task LockAsync_ReleasedAfterCapBeforeNextRetry_TimesOut()
    {
        using TempDirectory temp = new();
        using LocalStore blocker = new(temp.Path);
        using LocalStore waiter = new(temp.Path, lockTimeout: TimeSpan.FromMilliseconds(30));
        await using StateLock held = await blocker.LockAsync();
        Task<StateLock> pending = waiter.LockAsync();

        await Task.Delay(60);
        await held.DisposeAsync();

        await Assert.ThrowsAsync<LockTimeoutException>(() => pending);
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
    public async Task TwoStoresAlternatingLocks_SecondStoreLogoutIsVisibleToFirstStore()
    {
        // F5 regression: a lifetime tracking context would serve A's GetCredentials from the
        // identity map (stale row) even after B deleted it under the lock.
        using TempDirectory temp = new();
        using LocalStore storeA = new(temp.Path);
        using LocalStore storeB = new(temp.Path);
        await storeA.OpenAsync();
        await storeB.OpenAsync();

        await using (StateLock _ = await storeA.LockAsync())
        {
            storeA.SaveCredentials([1], KeyProvider.Native);
        }

        await using (StateLock _ = await storeB.LockAsync())
        {
            storeB.BeginLogout();
            storeB.ClearKeyCleanup();
        }

        await using (StateLock _ = await storeA.LockAsync())
        {
            // A must observe B's committed deletion (fresh database state, not a tracked entity).
            Assert.Null(storeA.GetCredentials());

            // A cleared cleanup must not keep blocking A: re-login succeeds immediately.
            storeA.SaveCredentials([2], KeyProvider.Native);
            Assert.NotNull(storeA.GetCredentials());
        }
    }

    [Fact]
    public async Task BeginLogout_DerivesCleanupProviderFromThePersistedRow()
    {
        // F5 regression: the cleanup intent must follow the persisted credentials row (derived,
        // never inferred or caller-supplied). The persisted row records File.
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);
        await store.OpenAsync();
        store.SaveCredentials([1], KeyProvider.File);

        store.BeginLogout();

        KeyCleanupRow? cleanup = store.GetPendingKeyCleanup();
        Assert.NotNull(cleanup);
        Assert.Equal((int)KeyProvider.File, cleanup.KeyProvider);
    }

    [Fact]
    public async Task OpenAsync_CreatesDatabaseWithOwnerOnlyMode()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        using LocalStore store = new(temp.Combine("data"));
        await store.OpenAsync();

        // F6 regression: garmin.db holds encrypted secrets; it must be 0600 from creation.
        Assert.Equal(
            UnixFileMode.UserRead | UnixFileMode.UserWrite,
            File.GetUnixFileMode(store.DatabasePath));
    }

    [Fact]
    public async Task LockAsync_CreatesLockFileWithOwnerOnlyMode()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        using LocalStore store = new(temp.Combine("data"));
        await store.OpenAsync();

        await using (StateLock _ = await store.LockAsync())
        {
            Assert.Equal(
                UnixFileMode.UserRead | UnixFileMode.UserWrite,
                File.GetUnixFileMode(store.LockFilePath));
        }
    }

    [Fact]
    public async Task OpenAsync_RejectsSymlinkedDatabasePath()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string dataDir = temp.Combine("data");
        Directory.CreateDirectory(dataDir);
        string realTarget = temp.Combine("elsewhere", "real.db");
        Directory.CreateDirectory(Path.GetDirectoryName(realTarget)!);
        File.WriteAllBytes(realTarget, [0]);
        File.CreateSymbolicLink(Path.Combine(dataDir, "garmin.db"), realTarget);

        using LocalStore store = new(dataDir);

        // F6 regression: SQLite must never be pointed at a symlinked database leaf.
        await Assert.ThrowsAsync<KeySecurityException>(() => store.OpenAsync());
        Assert.Equal(new byte[] { 0 }, await File.ReadAllBytesAsync(realTarget)); // target untouched
    }

    [Fact]
    public async Task BeginLogout_DeletesCredentialsAndInsertsCleanupInOneSaveChanges()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);
        await store.OpenAsync();
        store.SaveCredentials([9, 9], KeyProvider.Native);

        store.BeginLogout();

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

        store.BeginLogout();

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
        store.BeginLogout();
        Assert.Null(store.GetCredentials());
        Assert.NotNull(store.GetPendingKeyCleanup());

        // Re-creating credentials while the cleanup is pending is blocked (AC5).
        Assert.Throws<InvalidOperationException>(() => store.SaveCredentials([2], KeyProvider.Native));
        Assert.Null(store.GetCredentials());

        // Re-running the logout primitive while a cleanup is pending is a safe no-op.
        store.BeginLogout();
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
        await using StateLock held = await store.LockAsync();
        store.SaveCredentials([1], KeyProvider.Native);

        // T008's logout protocol with a failing keyring: the storage-side logout commits
        // (credentials gone, cleanup row pending), then the native key deletion fails. The
        // exception must propagate and the cleanup row must persist so the deletion is retried.
        FakeNativeTokenStore native = new();
        string otherEntry = "token-encryption-v1-" + FileTokenKey.ComputeStoreId(temp.Combine("data", "garmin.db"));
        string storeEntry = "token-encryption-v1-" + FileTokenKey.ComputeStoreId(store.DatabasePath);
        native.Set(storeEntry, new byte[32]);
        byte[] otherKey = new byte[32];
        otherKey[0] = 1;
        native.Set(otherEntry, otherKey);
        native.ThrowOnDelete = new InvalidOperationException("keyring locked");
        TokenKeys keys = new(
            new FileTokenKey(store.DatabasePath, temp.Combine("config")),
            static () => null,
            () => native);

        store.BeginLogout();
        Assert.Null(store.GetCredentials());
        KeyCleanupRow? pending = store.GetPendingKeyCleanup();
        Assert.NotNull(pending);
        Assert.Equal((int)KeyProvider.Native, pending.KeyProvider);
        Assert.Throws<InvalidOperationException>(() => keys.Delete((KeyProvider)pending.KeyProvider));
        Assert.Equal(storeEntry, native.LastDeleteAttempt);
        Assert.NotNull(native.GetBytes(storeEntry));
        KeyCleanupRow? retry = store.GetPendingKeyCleanup();
        Assert.NotNull(retry);
        Assert.Equal(pending.KeyProvider, retry.KeyProvider);
        Assert.Throws<InvalidOperationException>(() => store.SaveCredentials([2], KeyProvider.Native));

        // The vault becomes available again: the retried deletion succeeds and only then may the
        // cleanup row be cleared, unblocking credential re-creation.
        native.ThrowOnDelete = null;
        keys.Delete((KeyProvider)retry.KeyProvider);
        Assert.Null(native.GetBytes(storeEntry));
        Assert.Equal(otherKey, native.GetBytes(otherEntry));

        store.ClearKeyCleanup();
        Assert.Null(store.GetPendingKeyCleanup());
        store.SaveCredentials([2], KeyProvider.Native);
        Assert.NotNull(store.GetCredentials());
    }

    [Fact]
    public async Task BeginLogout_WithoutCredentials_IsNoOp()
    {
        using TempDirectory temp = new();
        using LocalStore store = new(temp.Path);
        await store.OpenAsync();

        store.BeginLogout();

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
