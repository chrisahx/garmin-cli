using System.Diagnostics;
using Garmin.Cli.Auth;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Garmin.Cli.Storage;

/// <summary>
/// SQLite credential store for the CLI (D009): one <c>garmin.db</c> per data directory plus a
/// cross-process <c>state.lock</c>. Opening runs the compiled-in migrations under the state lock;
/// connection pooling is disabled and the command timeout is 5 s (short-lived CLI semantics).
/// All key/DB operations are expected to happen under <see cref="LockAsync"/>.
/// </summary>
/// <remarks>
/// Single-threaded by design: one CLI invocation owns one instance at a time.
/// </remarks>
internal sealed class LocalStore : IDisposable
{
    public const string DatabaseFileName = "garmin.db";
    public const string LockFileName = "state.lock";

    /// <summary>D009 state-lock cap: retry every 100 ms for up to 20 s.</summary>
    public static readonly TimeSpan DefaultLockTimeout = TimeSpan.FromSeconds(20);

    private static readonly TimeSpan LockRetryDelay = TimeSpan.FromMilliseconds(100);
    private const int CommandTimeoutSeconds = 5;
    private const int SingletonRowId = 1;

    private readonly string _dataDirectory;
    private readonly TimeSpan _lockTimeout;
    private bool _opened;
    private bool _disposed;

    public LocalStore(string dataDirectory, TimeSpan? lockTimeout = null)
    {
        _dataDirectory = PrivateFiles.AbsolutePath(dataDirectory);
        _lockTimeout = lockTimeout ?? DefaultLockTimeout;
        DatabasePath = Path.Combine(_dataDirectory, DatabaseFileName);
        LockFilePath = Path.Combine(_dataDirectory, LockFileName);
    }

    public string DataDirectory => _dataDirectory;

    public string DatabasePath { get; }

    public string LockFilePath { get; }

    /// <summary>
    /// Acquires the cross-process state lock: opens <c>state.lock</c> with <c>FileShare.None</c>,
    /// retrying every 100 ms until the configured cap (default 20 s). Cancellable; throws
    /// <see cref="LockTimeoutException"/> when the cap elapses. Dispose the result to release.
    /// </summary>
    public async Task<StateLock> LockAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        PrivateFiles.EnsurePrivateDirectory(_dataDirectory);

        long start = Stopwatch.GetTimestamp();
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                // OpenLockFile applies the owner-only creation policy (F6) and preserves the
                // FileShare.None exclusivity semantics while another invocation holds the lock.
                return new StateLock(PrivateFiles.OpenLockFile(LockFilePath));
            }
            catch (IOException)
            {
                TimeSpan remaining = _lockTimeout - Stopwatch.GetElapsedTime(start);
                if (remaining < TimeSpan.FromMilliseconds(1))
                {
                    break; // Task.Delay truncates sub-millisecond intervals to zero.
                }

                await Task.Delay(remaining < LockRetryDelay ? remaining : LockRetryDelay, cancellationToken);
            }
        } while (Stopwatch.GetElapsedTime(start) < _lockTimeout);

        throw new LockTimeoutException(
            $"Could not acquire the CLI state lock '{LockFilePath}' within {_lockTimeout.TotalSeconds:0.###} s; another garmin invocation may be running.");
    }

    /// <summary>
    /// Ensures the data directory, then opens the database and runs the compiled-in migrations
    /// under the state lock. The lock is released before returning so further instances (or
    /// operations) can proceed; row accessors then work against the opened database.
    /// </summary>
    public async Task OpenAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_opened)
        {
            return;
        }

        // Migrations run under the state lock (D009), including first creation.
        await using (StateLock _ = await LockAsync(cancellationToken))
        {
            // F6: the database file is made private under the lock — a symlinked leaf is rejected,
            // and garmin.db is created/tightened 0600 and validated before SQLite ever sees it.
            PrivateFiles.EnsurePrivateStateFile(DatabasePath);

            await using LocalDatabase database = CreateDatabase();
            await database.Database.MigrateAsync(cancellationToken);
        }

        _opened = true;
    }

    /// <summary>Returns the single credentials row (Id=1), or null when signed out.</summary>
    public CredentialRow? GetCredentials()
    {
        using LocalDatabase database = BeginOperation();
        return database.Credentials.Find(SingletonRowId);
    }

    /// <summary>
    /// Upserts the single credentials row (Id=1) with the encrypted secret blob and the recorded
    /// key provider. Refuses while a <see cref="KeyCleanupRow"/> is pending (AC5): a logout's key
    /// deletion must finish before credentials can be re-created.
    /// </summary>
    public void SaveCredentials(byte[] encryptedSecrets, KeyProvider keyProvider)
    {
        ArgumentNullException.ThrowIfNull(encryptedSecrets);
        using LocalDatabase database = BeginOperation();
        if (database.KeyCleanups.Find(SingletonRowId) != null)
        {
            throw new InvalidOperationException(
                "Cannot store credentials while a key cleanup is pending; finish the logout key deletion first.");
        }

        CredentialRow? row = database.Credentials.Find(SingletonRowId);
        if (row == null)
        {
            row = new CredentialRow { Id = SingletonRowId };
            database.Credentials.Add(row);
        }

        row.EncryptedSecrets = encryptedSecrets;
        row.KeyProvider = (int)keyProvider;
        database.SaveChanges();
    }

    /// <summary>Returns the pending key-cleanup row (Id=1), or null when none is pending.</summary>
    public KeyCleanupRow? GetPendingKeyCleanup()
    {
        using LocalDatabase database = BeginOperation();
        return database.KeyCleanups.Find(SingletonRowId);
    }

    /// <summary>
    /// Logout primitive (AC5/D009): deletes the credentials row and inserts the
    /// <see cref="KeyCleanupRow"/> for deletable key providers (Native/File) in one
    /// <c>SaveChanges</c>. External keys are never deleted, so no cleanup intent is recorded.
    /// Idempotent: no-op when credentials are absent or a cleanup is already pending. F5: the
    /// cleanup provider is derived from the persisted credentials row, never a caller argument.
    /// </summary>
    public void BeginLogout()
    {
        using LocalDatabase database = BeginOperation();
        if (database.KeyCleanups.Find(SingletonRowId) != null)
        {
            return; // A cleanup is already pending (crash-safe retry of a failed logout).
        }

        CredentialRow? credentials = database.Credentials.Find(SingletonRowId);
        if (credentials == null)
        {
            return; // Nothing stored; nothing to clean up.
        }

        // AC5: credentials and the cleanup intent change in one SaveChanges. F5: the provider comes
        // from the persisted row, so a caller cannot schedule the wrong key deletion.
        database.Credentials.Remove(credentials);
        KeyProvider persisted = (KeyProvider)credentials.KeyProvider;
        if (persisted is KeyProvider.Native or KeyProvider.File)
        {
            database.KeyCleanups.Add(new KeyCleanupRow { Id = SingletonRowId, KeyProvider = (int)persisted });
        }

        database.SaveChanges();
    }

    /// <summary>Removes the pending key-cleanup row once the recorded key deletion succeeded.</summary>
    public void ClearKeyCleanup()
    {
        using LocalDatabase database = BeginOperation();
        KeyCleanupRow? row = database.KeyCleanups.Find(SingletonRowId);
        if (row == null)
        {
            return;
        }

        database.KeyCleanups.Remove(row);
        database.SaveChanges();
    }

    public void Dispose()
    {
        _disposed = true;
    }

    /// <summary>
    /// Begins a database operation with a fresh <see cref="LocalDatabase"/> context (F5): a
    /// lifetime tracking context would serve reads from its identity map and could miss rows
    /// committed by another instance under the lock. The caller owns and must dispose the result.
    /// </summary>
    private LocalDatabase BeginOperation()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_opened)
        {
            throw new InvalidOperationException("LocalStore has not been opened; call OpenAsync first.");
        }

        return CreateDatabase();
    }

    private LocalDatabase CreateDatabase()
    {
        SqliteConnectionStringBuilder connectionString = new()
        {
            DataSource = DatabasePath,
            Pooling = false,
        };

        DbContextOptions<LocalDatabase> options = new DbContextOptionsBuilder<LocalDatabase>()
            .UseSqlite(connectionString.ToString(), sqlite => sqlite.CommandTimeout(CommandTimeoutSeconds))
            .Options;
        return new LocalDatabase(options);
    }
}
