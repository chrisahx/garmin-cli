using System.Security.Cryptography;
using Garmin.Cli.Output;
using Garmin.Cli.Storage;
using Garmin.Core;

namespace Garmin.Cli.Auth;

/// <summary>
/// The CLI-side token lifecycle (decisions D003/D009-D012): login/logout/status operations and
/// the <see cref="IGarminTokenProvider"/> implementation, all under the T007 state lock.
/// </summary>
internal sealed class LocalAuth : IGarminTokenProvider
{
    internal const string AccessTokenVariable = "GARMIN_ACCESS_TOKEN";
    internal const string ApiKeyVariable = "GARMIN_PERSONAL_API_KEY";

    /// <summary>D003: the cached bearer is reused only while more than one hour of validity remains.</summary>
    internal static readonly TimeSpan CachedTokenReuseWindow = TimeSpan.FromHours(1);

    private readonly LocalStore _store;
    private readonly TokenKeys _tokenKeys;
    private readonly GarminAuthClient _authClient;
    private readonly Func<string, string?> _readEnvironment;
    private readonly TimeProvider _timeProvider;
    private readonly bool _allowInteractivePrompt;
    private readonly Func<string, string> _readSecret;

    public LocalAuth(
        LocalStore store,
        TokenKeys tokenKeys,
        GarminAuthClient authClient,
        Func<string, string?> readEnvironment,
        TimeProvider timeProvider,
        bool allowInteractivePrompt,
        Func<string, string> readSecret
    )
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(tokenKeys);
        ArgumentNullException.ThrowIfNull(authClient);
        ArgumentNullException.ThrowIfNull(readEnvironment);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(readSecret);
        _store = store;
        _tokenKeys = tokenKeys;
        _authClient = authClient;
        _readEnvironment = readEnvironment;
        _timeProvider = timeProvider;
        _allowInteractivePrompt = allowInteractivePrompt;
        _readSecret = readSecret;
    }

    /// <summary>
    /// Supplies the bearer token for API requests (D002/D003): the stateless
    /// <c>GARMIN_ACCESS_TOKEN</c> short-circuit, then the cached token while it remains valid
    /// beyond the one-hour reuse window, otherwise a re-exchange of the stored API key. All
    /// credential and key operations run under the state lock.
    /// </summary>
    public async ValueTask<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        // Stateless mode (D012): return the environment token verbatim; never touch local state.
        string? environmentToken = _readEnvironment(AccessTokenVariable);
        if (!string.IsNullOrEmpty(environmentToken))
        {
            return environmentToken;
        }

        await _store.OpenAsync(cancellationToken);
        await using StateLock _ = await _store.LockAsync(cancellationToken);

        CredentialRow? credentials = _store.GetCredentials() ?? throw new LoginRequiredException();

        KeyProvider provider = (KeyProvider)credentials.KeyProvider;
        byte[] key = _tokenKeys.Load(provider);
        try
        {
            using TokenCipher cipher = new(key);
            EncryptedSecretRecord record = cipher.Decrypt(credentials.EncryptedSecrets);

            // Reuse the cached bearer only while it stays valid beyond the 1-hour window (D003,
            // mirroring the official client's caching semantics).
            if (
                record.CachedAccessToken is { } cachedToken
                && record.CachedTokenExpiresAt is { } expiresAt
                && expiresAt - _timeProvider.GetUtcNow() > CachedTokenReuseWindow
            )
            {
                return cachedToken;
            }

            // There is no refresh token: refreshing means re-exchanging the API key (D003). The
            // updated record is saved in a single SaveChanges through SaveCredentials.
            GarminToken token = await _authClient.ExchangeApiKeyAsync(record.ApiKey, cancellationToken);
            EncryptedSecretRecord updated = record with
            {
                CachedAccessToken = token.AccessToken,
                CachedTokenExpiresAt = token.ExpiresAt,
            };
            _store.SaveCredentials(cipher.Encrypt(updated), provider);
            return token.AccessToken;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public async Task<AuthLoginResult> LoginAsync(CancellationToken cancellationToken = default)
    {
        // Mixing stateless and stored mode is an error, not a silent override (D012); refused
        // before any local or remote access.
        if (!string.IsNullOrEmpty(_readEnvironment(AccessTokenVariable)))
        {
            throw new InvalidArgumentsException(
                $"{AccessTokenVariable} is set; unset it to log in with stored credentials "
                    + "(mixing stateless and stored mode is not supported)."
            );
        }

        await _store.OpenAsync(cancellationToken);
        await using StateLock _ = await _store.LockAsync(cancellationToken);

        // A previous logout may still owe a key deletion; it must finish before re-login (D009).
        if (_store.GetPendingKeyCleanup() != null)
        {
            throw new InvalidOperationException(
                "A key cleanup from a previous logout is pending; run `garmin auth logout` to finish it before logging in again."
            );
        }

        // Resolve the encryption key BEFORE the network (D011): existing logins keep their
        // recorded provider and the key is test-decrypted; new logins select a provider.
        CredentialRow? existing = _store.GetCredentials();
        KeyProvider provider;
        byte[] key;
        bool usedKeyFileFallback;
        if (existing != null)
        {
            provider = (KeyProvider)existing.KeyProvider;
            key = _tokenKeys.Load(provider);
            usedKeyFileFallback = false;
        }
        else
        {
            KeySelection selection = _tokenKeys.Select();
            provider = selection.Provider;
            key = selection.Key;
            usedKeyFileFallback = selection.UsedKeyFileFallback;
        }

        try
        {
            using TokenCipher cipher = new(key);
            if (existing != null)
            {
                cipher.Decrypt(existing.EncryptedSecrets);
            }

            string apiKey = ResolveApiKey();

            // Validate by exchanging; a rejected key (401/403) fails without persisting anything
            // (AC1), with actionable guidance instead of the raw endpoint error (TC03).
            GarminToken token;
            try
            {
                token = await _authClient.ExchangeApiKeyAsync(apiKey, cancellationToken);
            }
            catch (GarminApiException exception) when (exception.StatusCode is 401 or 403)
            {
                throw new GarminApiException(
                    $"The Garmin API rejected the personal API key (HTTP {(int)exception.StatusCode}). "
                        + "Verify the key at https://connect.garmin.com/app/settings/personalApiToken, "
                        + "then run `garmin auth login` again.",
                    exception.StatusCode
                );
            }

            // The fresh record never carries stale cached-token fields (AC1); the API key is the
            // root secret and the minted bearer is cached as an optimization (D003/D009).
            EncryptedSecretRecord record = new()
            {
                ApiKey = apiKey,
                CachedAccessToken = token.AccessToken,
                CachedTokenExpiresAt = token.ExpiresAt,
            };
            _store.SaveCredentials(cipher.Encrypt(record), provider);

            List<CliWarning> warnings = [];
            if (usedKeyFileFallback)
            {
                warnings.Add(
                    new CliWarning(
                        CliWarning.FileKeyStorage,
                        "The native credential store was unavailable; the encryption key was saved to a "
                            + "permission-protected file. Anyone who obtains both the key file and the data "
                            + "directory can decrypt the stored credentials."
                    )
                );
            }

            return new AuthLoginResult(provider, token.ExpiresAt, warnings);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    /// <summary>
    /// Deletes the stored credentials under the state lock. For Native/File providers the key
    /// deletion is attempted in the same locked section; a failure keeps the KeyCleanup row
    /// pending so the next login is blocked and <c>garmin auth logout</c> can be retried (D009).
    /// When no credentials exist but a cleanup row is pending, this invocation RETRIES the
    /// recorded deletion — the remedy the pending warning and the login refusal both name — and
    /// clears the row once it succeeds; a failure keeps the row pending as before. External keys
    /// are never deleted (D011). Nothing here claims secure erasure or remote revocation.
    /// </summary>
    public async Task<AuthLogoutResult> LogoutAsync(CancellationToken cancellationToken = default)
    {
        await _store.OpenAsync(cancellationToken);
        await using StateLock _ = await _store.LockAsync(cancellationToken);

        CredentialRow? credentials = _store.GetCredentials();
        if (credentials == null)
        {
            // Retry path (D009): a previous logout may have failed to delete the key, leaving
            // this intent row pending. Retrying it here is what the cleanup warning and the
            // login refusal direct the user to; without it the protocol could never complete.
            KeyCleanupRow? pendingCleanup = _store.GetPendingKeyCleanup();
            if (pendingCleanup == null)
            {
                return new AuthLogoutResult(
                    WasSignedIn: false,
                    PendingKeyCleanup: false,
                    KeyCleanupCompleted: false,
                    []
                );
            }

            try
            {
                _tokenKeys.Delete((KeyProvider)pendingCleanup.KeyProvider);
                _store.ClearKeyCleanup();
                return new AuthLogoutResult(
                    WasSignedIn: false,
                    PendingKeyCleanup: false,
                    KeyCleanupCompleted: true,
                    []
                );
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The key survives and the cleanup stays pending; the retry remains possible.
                return new AuthLogoutResult(
                    WasSignedIn: false,
                    PendingKeyCleanup: true,
                    KeyCleanupCompleted: false,
                    [KeyCleanupPendingWarning(exception)]
                );
            }
        }

        KeyProvider provider = (KeyProvider)credentials.KeyProvider;

        // Deletes the credentials row and inserts the KeyCleanup intent (Native/File) in one
        // SaveChanges (D009); the provider comes from the persisted row, never a caller argument.
        _store.BeginLogout();

        if (provider == KeyProvider.External)
        {
            return new AuthLogoutResult(WasSignedIn: true, PendingKeyCleanup: false, KeyCleanupCompleted: false, []);
        }

        try
        {
            _tokenKeys.Delete(provider);
            _store.ClearKeyCleanup();
            return new AuthLogoutResult(WasSignedIn: true, PendingKeyCleanup: false, KeyCleanupCompleted: false, []);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Credentials are gone but the key survives: keep the cleanup row so login stays
            // blocked and the deletion remains retryable (D009 logout protocol).
            return new AuthLogoutResult(
                WasSignedIn: true,
                PendingKeyCleanup: true,
                KeyCleanupCompleted: false,
                [KeyCleanupPendingWarning(exception)]
            );
        }
    }

    /// <summary>
    /// Reports the authentication state — <c>environment</c>, <c>signed_out</c> or <c>local</c> —
    /// with the recorded key provider and cached-token expiry. Never calls the API (AC3); there
    /// are no refresh/login-required states because there is no refresh protocol (D003).
    /// </summary>
    public async Task<AuthStatusResult> StatusAsync(CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(_readEnvironment(AccessTokenVariable)))
        {
            return new AuthStatusResult(AuthStates.Environment, KeyProvider: null, CachedTokenExpiresAt: null, []);
        }

        await _store.OpenAsync(cancellationToken);
        await using StateLock _ = await _store.LockAsync(cancellationToken);

        CredentialRow? credentials = _store.GetCredentials();
        if (credentials == null)
        {
            return new AuthStatusResult(AuthStates.SignedOut, KeyProvider: null, CachedTokenExpiresAt: null, []);
        }

        KeyProvider provider = (KeyProvider)credentials.KeyProvider;
        DateTimeOffset? cachedExpiresAt = null;
        List<CliWarning> warnings = [];
        try
        {
            byte[] key = _tokenKeys.Load(provider);
            try
            {
                using TokenCipher cipher = new(key);
                cachedExpiresAt = cipher.Decrypt(credentials.EncryptedSecrets).CachedTokenExpiresAt;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The row still reports state and provider; only the cached expiry is unreadable.
            // Degrade with a warning instead of failing the whole status report.
            warnings.Add(
                new CliWarning(
                    CliWarning.CredentialsUnreadable,
                    $"The stored credentials record could not be read ({exception.Message})."
                )
            );
        }

        return new AuthStatusResult(AuthStates.Local, provider, cachedExpiresAt, warnings);
    }

    /// <summary>
    /// Resolves the personal API key from <c>GARMIN_PERSONAL_API_KEY</c> or, when interactive
    /// prompts are allowed (never under <c>--json</c>), the hidden prompt. Missing noninteractive
    /// input fails with exit-code-2 guidance instead of prompting (D012/D013).
    /// </summary>
    private string ResolveApiKey()
    {
        string? environmentKey = _readEnvironment(ApiKeyVariable);
        if (!string.IsNullOrEmpty(environmentKey))
        {
            return environmentKey;
        }

        if (!_allowInteractivePrompt)
        {
            throw new InvalidArgumentsException(
                $"No Garmin personal API key available: set {ApiKeyVariable} or run "
                    + "`garmin auth login` in an interactive terminal.",
                CliErrorCodes.MissingApiKey
            );
        }

        string entered = _readSecret("Garmin personal API key: ");
        if (string.IsNullOrWhiteSpace(entered))
        {
            throw new InvalidArgumentsException("No Garmin personal API key entered.", CliErrorCodes.MissingApiKey);
        }

        return entered.Trim();
    }

    /// <summary>
    /// The keep-pending warning for a failed key deletion (D009): the cleanup row persists,
    /// login stays blocked and the guidance names the retry — which a later <c>garmin auth
    /// logout</c> now actually performs.
    /// </summary>
    private static CliWarning KeyCleanupPendingWarning(Exception exception) =>
        new(
            CliWarning.KeyCleanupPending,
            $"The encryption key could not be deleted ({exception.Message}); "
                + "run `garmin auth logout` again to finish the cleanup."
        );
}

/// <summary>The outcome of a successful <c>garmin auth login</c>.</summary>
/// <param name="KeyProvider">The encryption-key provider recorded with the credentials row (D011).</param>
/// <param name="TokenExpiresAt">Expiration of the bearer token minted during the validating exchange.</param>
/// <param name="Warnings">Structured warnings (e.g. the file-key fallback), empty when none.</param>
internal sealed record AuthLoginResult(
    KeyProvider KeyProvider,
    DateTimeOffset TokenExpiresAt,
    IReadOnlyList<CliWarning> Warnings
);

/// <summary>The outcome of <c>garmin auth logout</c>.</summary>
/// <param name="WasSignedIn">
/// True when this invocation deleted stored credentials; false when it found none (an idempotent
/// no-op or a pending-key-cleanup retry).
/// </param>
/// <param name="PendingKeyCleanup">
/// True when the key deletion failed and its cleanup row persists; login stays blocked until
/// <c>garmin auth logout</c> is retried (D009).
/// </param>
/// <param name="KeyCleanupCompleted">
/// True when this invocation retried and completed a key cleanup left pending by a previous
/// failed logout (D009).
/// </param>
/// <param name="Warnings">Structured warnings, empty when none.</param>
internal sealed record AuthLogoutResult(
    bool WasSignedIn,
    bool PendingKeyCleanup,
    bool KeyCleanupCompleted,
    IReadOnlyList<CliWarning> Warnings
);

/// <summary>The outcome of <c>garmin auth status</c>; never calls the API (AC3).</summary>
/// <param name="State">One of <c>environment</c>, <c>signed_out</c>, <c>local</c> (D003: no refresh states).</param>
/// <param name="KeyProvider">The recorded encryption-key provider, when a credentials row exists.</param>
/// <param name="CachedTokenExpiresAt">The cached bearer expiry, when the record could be read.</param>
/// <param name="Warnings">Structured warnings (e.g. an unreadable record), empty when none.</param>
internal sealed record AuthStatusResult(
    string State,
    KeyProvider? KeyProvider,
    DateTimeOffset? CachedTokenExpiresAt,
    IReadOnlyList<CliWarning> Warnings
);

/// <summary>The <c>state</c> values reported by <c>garmin auth status</c> (AC3, D003).</summary>
internal static class AuthStates
{
    /// <summary>A <c>GARMIN_ACCESS_TOKEN</c> is set; local state is neither read nor written.</summary>
    internal const string Environment = "environment";

    /// <summary>No credentials row exists.</summary>
    internal const string SignedOut = "signed_out";

    /// <summary>Encrypted credentials are stored locally.</summary>
    internal const string Local = "local";
}
