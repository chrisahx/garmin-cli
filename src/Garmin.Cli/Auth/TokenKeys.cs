using System.Security.Cryptography;

namespace Garmin.Cli.Auth;

/// <summary>
/// Result of a new-login key selection (D011).
/// </summary>
/// <param name="Key">The 32-byte encryption key. The caller owns it and should zeroize it after use.</param>
/// <param name="Provider">The provider to record with the credentials row.</param>
/// <param name="UsedKeyFileFallback">
/// True when the native store was unavailable and a File key was generated instead; T008 renders
/// the one-time <c>file_key_storage</c> warning for this case.
/// </param>
internal readonly record struct KeySelection(byte[] Key, KeyProvider Provider, bool UsedKeyFileFallback);

/// <summary>
/// Encryption key selection and persistence (D011). Selection for a NEW login runs in order:
/// (1) <c>GARMIN_ENCRYPTION_KEY</c> env — valid base64 32 bytes or hard failure, never a
/// fallback; (2) an existing file key — reused, never clobbered; (3) the native OS store —
/// write, read back, fixed-time compare; (4) File fallback with a caller-visible fallback signal.
/// Existing logins always load their recorded provider — no inference, no migration.
/// </summary>
internal sealed class TokenKeys
{
    internal const string EnvironmentKeyVariable = "GARMIN_ENCRYPTION_KEY";
    internal const string NativeServiceName = "com.github.chrisahx.garmin-cli";

    /// <summary>
    /// Prefix of the store-scoped native key entry (D020). The full entry name is
    /// <c>token-encryption-v1-&lt;store-id&gt;</c>, where the store-id is the same lowercase-hex
    /// SHA-256 of the canonicalized DB path used for the file key — one native entry per store, so
    /// one store's logout can never touch another store's key.
    /// </summary>
    internal const string NativeEntryNamePrefix = "token-encryption-v1-";

    internal const int KeySizeInBytes = 32;

    private readonly Func<string?> _readEnvironmentVariable;
    private readonly Func<INativeTokenStore> _createNativeStore;
    private readonly FileTokenKey _fileTokenKey;

    /// <summary>This store's native key entry name (D020 store-scoped).</summary>
    private string NativeEntryName => NativeEntryNamePrefix + _fileTokenKey.StoreId;

    public TokenKeys(FileTokenKey fileTokenKey)
        : this(
            fileTokenKey,
            () => Environment.GetEnvironmentVariable(EnvironmentKeyVariable),
            static () => new LatchkeyNativeTokenStore(NativeServiceName)
        ) { }

    internal TokenKeys(
        FileTokenKey fileTokenKey,
        Func<string?> readEnvironmentVariable,
        Func<INativeTokenStore> createNativeStore
    )
    {
        _fileTokenKey = fileTokenKey;
        _readEnvironmentVariable = readEnvironmentVariable;
        _createNativeStore = createNativeStore;
    }

    /// <summary>Selects an encryption key for a NEW login, in the D011 order.</summary>
    public KeySelection Select()
    {
        // 1. External env key: valid base64 32 bytes or hard failure — never a fallback.
        string? environmentValue = _readEnvironmentVariable();
        if (environmentValue != null)
        {
            return new KeySelection(
                ParseExternalKey(environmentValue),
                KeyProvider.External,
                UsedKeyFileFallback: false
            );
        }

        // 2. Existing file key (e.g. from an interrupted first login): reuse, never clobber.
        byte[]? existingFileKey = _fileTokenKey.TryLoad();
        if (existingFileKey != null)
        {
            return new KeySelection(existingFileKey, KeyProvider.File, UsedKeyFileFallback: false);
        }

        // 3. Native OS store: write, read back, fixed-time compare before accepting.
        byte[]? nativeKey = TryAcquireNativeKey();
        if (nativeKey != null)
        {
            return new KeySelection(nativeKey, KeyProvider.Native, UsedKeyFileFallback: false);
        }

        // 4. Native unavailable or erroring (headless host, locked vault, misbehaving store):
        // fall back to a File key and signal the caller so it can warn (T008 renders the
        // file_key_storage warning).
        return new KeySelection(_fileTokenKey.CreateNew(), KeyProvider.File, UsedKeyFileFallback: true);
    }

    /// <summary>
    /// Generates and registers a key in the native OS store, accepting it only after a read-back
    /// fixed-time compare. Returns null when the store is unavailable, errors, or misbehaves —
    /// every such failure is a fallback trigger for the caller (D011).
    /// </summary>
    private byte[]? TryAcquireNativeKey()
    {
        try
        {
            INativeTokenStore nativeStore = _createNativeStore();
            byte[] generated = RandomNumberGenerator.GetBytes(KeySizeInBytes);
            try
            {
                nativeStore.Set(NativeEntryName, generated);
                byte[]? readBack = nativeStore.GetBytes(NativeEntryName);
                if (readBack == null || !CryptographicOperations.FixedTimeEquals(readBack, generated))
                {
                    // F8: zeroize the internally-owned read-back before discarding it. Best
                    // effort: do not leave a corrupt entry behind for a later login.
                    if (readBack != null)
                    {
                        CryptographicOperations.ZeroMemory(readBack);
                    }

                    TryDeleteQuietly(nativeStore, NativeEntryName);
                    return null;
                }

                return readBack; // Success: ownership of the read-back transfers to the caller.
            }
            finally
            {
                CryptographicOperations.ZeroMemory(generated);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Broad catch is intentional: any native-store failure triggers the File fallback.
            return null;
        }
    }

    /// <summary>
    /// Loads the key recorded for an EXISTING login. Never infers a different provider and
    /// never migrates (D011): switching requires logout/login.
    /// </summary>
    public byte[] Load(KeyProvider provider)
    {
        switch (provider)
        {
            case KeyProvider.External:
            {
                string? environmentValue = _readEnvironmentVariable()
                    ?? throw new InvalidEncryptionKeyException(
                        $"{EnvironmentKeyVariable} is not set; the recorded External key is unavailable."
                    );
                return ParseExternalKey(environmentValue);
            }

            case KeyProvider.Native:
            {
                // No fallback here: an existing login keeps its recorded provider even when the
                // vault is locked or unavailable (D011).
                INativeTokenStore nativeStore = _createNativeStore();
                byte[]? key = nativeStore.GetBytes(NativeEntryName)
                    ?? throw new InvalidOperationException(
                        $"The native token store has no '{NativeEntryName}' entry; run garmin auth login again."
                    );
                return key;
            }

            case KeyProvider.File:
                return _fileTokenKey.TryLoad()
                    ?? throw new InvalidOperationException(
                        $"No file token key exists at '{_fileTokenKey.KeyFilePath}'; run garmin auth login again."
                    );

            default:
                throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown key provider.");
        }
    }

    /// <summary>
    /// Deletes the key on logout. External keys are never deleted (D011); Native/File failures
    /// propagate so the caller can keep the KeyCleanup row pending for a retry.
    /// </summary>
    public void Delete(KeyProvider provider)
    {
        switch (provider)
        {
            case KeyProvider.External:
                return; // CLI-managed env keys are never deleted.
            case KeyProvider.Native:
                _createNativeStore().Delete(NativeEntryName);
                return;
            case KeyProvider.File:
                _fileTokenKey.Delete();
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown key provider.");
        }
    }

    private static byte[] ParseExternalKey(string environmentValue)
    {
        byte[] key;
        try
        {
            key = Convert.FromBase64String(environmentValue);
        }
        catch (FormatException)
        {
            throw new InvalidEncryptionKeyException(
                $"{EnvironmentKeyVariable} is not valid base64; expected a base64-encoded 32-byte key."
            );
        }

        if (key.Length != KeySizeInBytes)
        {
            int actualLength = key.Length;
            CryptographicOperations.ZeroMemory(key); // F8: a rejected key buffer must not linger.
            throw new InvalidEncryptionKeyException(
                $"{EnvironmentKeyVariable} must decode to {KeySizeInBytes} bytes; got {actualLength}."
            );
        }

        return key; // Success: ownership of the decoded key transfers to the caller.
    }

    private static void TryDeleteQuietly(INativeTokenStore nativeStore, string entryName)
    {
        try
        {
            nativeStore.Delete(entryName);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Best effort; the primary failure is surfaced by the caller.
        }
    }
}
