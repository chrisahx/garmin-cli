using System.Security.Cryptography;
using Garmin.Cli.Auth;
using Garmin.Cli.Storage;
using Latchkey;

namespace Garmin.Tests.Cli;

/// <summary>Covers T007-TC05 and T007-TC06 (AC3/D011): new-login selection order and recorded-provider loading.</summary>
public sealed class TokenKeysTests
{
    private static FileTokenKey NewFileTokenKey(TempDirectory temp) =>
        new(temp.Combine("data", "garmin.db"), temp.Combine("config"));

    private static TokenKeys NewTokenKeys(
        TempDirectory temp,
        Dictionary<string, string?> environment,
        Func<INativeTokenStore> createNativeStore) =>
        new(
            NewFileTokenKey(temp),
            () => environment.TryGetValue(TokenKeys.EnvironmentKeyVariable, out string? value) ? value : null,
            createNativeStore);

    private static Dictionary<string, string?> EmptyEnvironment() => new();

    /// <summary>D020 store-scoped native entry name for the default test database path.</summary>
    private static string NativeEntry(TempDirectory temp) =>
        "token-encryption-v1-" + FileTokenKey.ComputeStoreId(temp.Combine("data", "garmin.db"));

    private static TokenKeys NewTokenKeysForDb(
        TempDirectory temp,
        string dataDir,
        Func<INativeTokenStore> createNativeStore) =>
        new(
            new FileTokenKey(temp.Combine(dataDir, "garmin.db"), temp.Combine("config")),
            static () => null,
            createNativeStore);

    // ---- T007-TC05(a): valid env key -> External, never deleted on logout path ----

    [Fact]
    public void Select_ValidEnvironmentKey_SelectsExternal()
    {
        using TempDirectory temp = new();
        byte[] environmentKey = RandomNumberGenerator.GetBytes(32);
        Dictionary<string, string?> environment = new()
        {
            [TokenKeys.EnvironmentKeyVariable] = Convert.ToBase64String(environmentKey),
        };
        FakeNativeTokenStore native = new();
        TokenKeys keys = NewTokenKeys(temp, environment, () => native);

        KeySelection selection = keys.Select();

        Assert.Equal(KeyProvider.External, selection.Provider);
        Assert.Equal(environmentKey, selection.Key);
        Assert.False(selection.UsedKeyFileFallback);
        Assert.Equal(0, native.SetCount); // the native store is never consulted
    }

    [Fact]
    public void Delete_ExternalProvider_NeverDeletesTheKey()
    {
        using TempDirectory temp = new();
        string environmentKeyValue = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        Dictionary<string, string?> environment = new()
        {
            [TokenKeys.EnvironmentKeyVariable] = environmentKeyValue,
        };
        FakeNativeTokenStore native = new();
        native.Set(NativeEntry(temp), RandomNumberGenerator.GetBytes(32));
        FileTokenKey fileKey = NewFileTokenKey(temp);
        byte[] existingFileKey = fileKey.CreateNew();
        TokenKeys keys = NewTokenKeys(temp, environment, () => native);

        keys.Delete(KeyProvider.External);

        // F7/TC05 strengthening: an External logout preserves the env value (TokenKeys never
        // writes env), the pre-existing file key, and any native entries.
        Assert.Equal(environmentKeyValue, environment[TokenKeys.EnvironmentKeyVariable]);
        Assert.NotNull(native.GetBytes(NativeEntry(temp)));
        Assert.True(File.Exists(fileKey.KeyFilePath));
        Assert.Equal(existingFileKey, fileKey.TryLoad());
    }

    // ---- T007-TC05(b): invalid env key -> hard failure, no fallback ----

    [Fact]
    public void Select_InvalidEnvironmentKeyLength_HardFailsWithoutFallback()
    {
        using TempDirectory temp = new();
        Dictionary<string, string?> environment = new()
        {
            [TokenKeys.EnvironmentKeyVariable] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16)),
        };
        FakeNativeTokenStore native = new();
        TokenKeys keys = NewTokenKeys(temp, environment, () => native);
        FileTokenKey fileKey = NewFileTokenKey(temp);

        Assert.Throws<InvalidEncryptionKeyException>(() => keys.Select());

        // No fallback attempted: neither the native store nor a file key was touched.
        Assert.Equal(0, native.SetCount);
        Assert.False(File.Exists(fileKey.KeyFilePath));
    }

    [Fact]
    public void Select_MalformedBase64EnvironmentKey_HardFailsWithoutFallback()
    {
        using TempDirectory temp = new();
        Dictionary<string, string?> environment = new()
        {
            [TokenKeys.EnvironmentKeyVariable] = "not!valid base64",
        };
        TokenKeys keys = NewTokenKeys(temp, environment, () => new FakeNativeTokenStore());

        Assert.Throws<InvalidEncryptionKeyException>(() => keys.Select());
    }

    // ---- T007-TC05(c): no env + existing file key -> reuse ----

    [Fact]
    public void Select_ExistingFileKey_ReusesItWithoutNativeOrFallback()
    {
        using TempDirectory temp = new();
        FileTokenKey fileKey = NewFileTokenKey(temp);
        byte[] existingKey = fileKey.CreateNew();
        FakeNativeTokenStore native = new();
        TokenKeys keys = NewTokenKeys(temp, EmptyEnvironment(), () => native);

        KeySelection selection = keys.Select();

        Assert.Equal(KeyProvider.File, selection.Provider);
        Assert.Equal(existingKey, selection.Key);
        Assert.False(selection.UsedKeyFileFallback); // reuse is not a fallback
        Assert.Equal(0, native.SetCount); // the native store is never consulted
    }

    // ---- T007-TC05(d): no env + native unavailable/error -> File fallback with signal ----

    [Fact]
    public void Select_NativeStoreThrows_FallsBackToFileKeyWithSignal()
    {
        using TempDirectory temp = new();
        FakeNativeTokenStore native = new();
        native.ThrowOnSet = new InvalidOperationException("keyring locked");
        TokenKeys keys = NewTokenKeys(temp, EmptyEnvironment(), () => native);
        FileTokenKey fileKey = NewFileTokenKey(temp);

        KeySelection selection = keys.Select();

        Assert.Equal(KeyProvider.File, selection.Provider);
        Assert.True(selection.UsedKeyFileFallback);
        Assert.Equal(FileTokenKey.KeySizeInBytes, selection.Key.Length);
        Assert.NotNull(fileKey.TryLoad()); // the fallback key was written and is loadable
    }

    [Fact]
    public void Select_NativeStoreUnavailable_FallsBackToFileKeyWithSignal()
    {
        using TempDirectory temp = new();
        TokenKeys keys = NewTokenKeys(
            temp,
            EmptyEnvironment(),
            static () => throw new LatchkeyBackendUnavailableException("no usable OS credential store"));

        KeySelection selection = keys.Select();

        Assert.Equal(KeyProvider.File, selection.Provider);
        Assert.True(selection.UsedKeyFileFallback);
    }

    [Fact]
    public void Select_NativeReadBackMismatch_FallsBackToFileKeyAndCleansOrphan()
    {
        // Added case: the D011 write/read-back/fixed-time-compare protocol rejects a store that
        // does not return what it was given, and does not leave a corrupt orphan entry behind.
        using TempDirectory temp = new();
        FakeNativeTokenStore native = new();
        native.CorruptReadBack = true;
        TokenKeys keys = NewTokenKeys(temp, EmptyEnvironment(), () => native);

        KeySelection selection = keys.Select();

        Assert.Equal(KeyProvider.File, selection.Provider);
        Assert.True(selection.UsedKeyFileFallback);
        Assert.Equal(0, native.EntryCount); // the mismatched orphan entry was removed
    }

    // ---- T007-TC06: recorded provider load never infers or migrates ----

    [Fact]
    public async Task Load_RecordedNativeProvider_LoadsNativeKeyWithoutInference()
    {
        using TempDirectory temp = new();

        using LocalStore store = new(temp.Combine("data"));
        await store.OpenAsync();
        await using StateLock held = await store.LockAsync();

        FileTokenKey fileKey = new(store.DatabasePath, temp.Combine("config"));
        string entry = "token-encryption-v1-" + fileKey.StoreId;
        byte[] nativeKey = RandomNumberGenerator.GetBytes(32);
        FakeNativeTokenStore native = new();
        native.Set(entry, nativeKey);
        store.SaveCredentials([1], KeyProvider.Native);

        // Both competitors outrank Native on new login, but neither may override a recorded row.
        byte[] environmentKey = RandomNumberGenerator.GetBytes(32);
        byte[] fileKeyValue = fileKey.CreateNew();
        TokenKeys keys = new(fileKey, () => Convert.ToBase64String(environmentKey), () => native);

        CredentialRow? recorded = store.GetCredentials();
        Assert.NotNull(recorded);
        Assert.Equal((int)KeyProvider.Native, recorded.KeyProvider);
        byte[] loaded = keys.Load((KeyProvider)recorded.KeyProvider);

        Assert.Equal(nativeKey, loaded);
        Assert.NotEqual(fileKeyValue, loaded);
        Assert.NotEqual(environmentKey, loaded);
        CredentialRow? reread = store.GetCredentials();
        Assert.NotNull(reread);
        Assert.Equal(recorded.KeyProvider, reread.KeyProvider);
        Assert.Equal(nativeKey, keys.Load((KeyProvider)reread.KeyProvider));
        Assert.Equal(nativeKey, native.GetBytes(entry));
    }

    // ---- F9/D020: store-scoped native entries ----

    [Fact]
    public void Select_NativeProvider_StoresUnderTheStoreScopedEntry()
    {
        using TempDirectory temp = new();
        FakeNativeTokenStore native = new();
        TokenKeys keys = NewTokenKeys(temp, EmptyEnvironment(), () => native);

        KeySelection selection = keys.Select();

        Assert.Equal(KeyProvider.Native, selection.Provider);
        Assert.NotNull(native.GetBytes(NativeEntry(temp)));
    }

    [Fact]
    public void Delete_NativeProvider_DeletesOnlyThisStoresEntry()
    {
        // D020: two stores share one fake native store; store A's logout must not touch B.
        using TempDirectory temp = new();
        FakeNativeTokenStore native = new();
        string entryA = "token-encryption-v1-" + FileTokenKey.ComputeStoreId(temp.Combine("data-a", "garmin.db"));
        string entryB = "token-encryption-v1-" + FileTokenKey.ComputeStoreId(temp.Combine("data-b", "garmin.db"));
        native.Set(entryA, RandomNumberGenerator.GetBytes(32));
        native.Set(entryB, RandomNumberGenerator.GetBytes(32));

        TokenKeys keysA = NewTokenKeysForDb(temp, "data-a", () => native);

        keysA.Delete(KeyProvider.Native);

        Assert.Null(native.GetBytes(entryA));
        Assert.NotNull(native.GetBytes(entryB));
    }

    [Fact]
    public void Select_NativeProvider_TwoStores_GetDistinctEntriesWithoutOverwrite()
    {
        // D020: a second store's Native login must not overwrite the first store's key.
        using TempDirectory temp = new();
        FakeNativeTokenStore native = new();
        TokenKeys keysA = NewTokenKeysForDb(temp, "data-a", () => native);
        TokenKeys keysB = NewTokenKeysForDb(temp, "data-b", () => native);

        KeySelection selectionA = keysA.Select();
        KeySelection selectionB = keysB.Select();

        Assert.Equal(KeyProvider.Native, selectionA.Provider);
        Assert.Equal(KeyProvider.Native, selectionB.Provider);

        string entryA = "token-encryption-v1-" + FileTokenKey.ComputeStoreId(temp.Combine("data-a", "garmin.db"));
        string entryB = "token-encryption-v1-" + FileTokenKey.ComputeStoreId(temp.Combine("data-b", "garmin.db"));
        Assert.Equal(selectionA.Key, native.GetBytes(entryA));
        Assert.Equal(selectionB.Key, native.GetBytes(entryB));
        Assert.NotEqual(selectionA.Key, selectionB.Key);
    }

    [Fact]
    public void Load_RecordedExternalProvider_ReadsTheEnvironment()
    {
        using TempDirectory temp = new();
        byte[] environmentKey = RandomNumberGenerator.GetBytes(32);
        Dictionary<string, string?> environment = new()
        {
            [TokenKeys.EnvironmentKeyVariable] = Convert.ToBase64String(environmentKey),
        };
        TokenKeys keys = NewTokenKeys(temp, environment, () => new FakeNativeTokenStore());

        Assert.Equal(environmentKey, keys.Load(KeyProvider.External));
    }

    [Fact]
    public void Load_RecordedExternalProviderWithoutEnvironment_HardFails()
    {
        using TempDirectory temp = new();
        TokenKeys keys = NewTokenKeys(temp, EmptyEnvironment(), () => new FakeNativeTokenStore());

        Assert.Throws<InvalidEncryptionKeyException>(() => keys.Load(KeyProvider.External));
    }

    [Fact]
    public void Load_RecordedFileProvider_ReadsTheKeyFile()
    {
        using TempDirectory temp = new();
        FileTokenKey fileKey = NewFileTokenKey(temp);
        byte[] fileKeyValue = fileKey.CreateNew();
        TokenKeys keys = NewTokenKeys(temp, EmptyEnvironment(), () => new FakeNativeTokenStore());

        Assert.Equal(fileKeyValue, keys.Load(KeyProvider.File));
    }

    [Fact]
    public void Load_RecordedFileProviderWithoutKeyFile_Throws()
    {
        using TempDirectory temp = new();
        TokenKeys keys = NewTokenKeys(temp, EmptyEnvironment(), () => new FakeNativeTokenStore());

        Assert.Throws<InvalidOperationException>(() => keys.Load(KeyProvider.File));
    }

    // ---- Logout key deletion (supports T007-TC08's fake-store failure path) ----

    [Fact]
    public void Delete_NativeProvider_RemovesTheEntry()
    {
        using TempDirectory temp = new();
        FakeNativeTokenStore native = new();
        native.Set(NativeEntry(temp), RandomNumberGenerator.GetBytes(32));
        TokenKeys keys = NewTokenKeys(temp, EmptyEnvironment(), () => native);

        keys.Delete(KeyProvider.Native);

        Assert.Null(native.GetBytes(NativeEntry(temp)));
    }

    [Fact]
    public void Delete_FileProvider_RemovesTheKeyFile()
    {
        using TempDirectory temp = new();
        FileTokenKey fileKey = NewFileTokenKey(temp);
        fileKey.CreateNew();
        TokenKeys keys = NewTokenKeys(temp, EmptyEnvironment(), () => new FakeNativeTokenStore());

        keys.Delete(KeyProvider.File);

        Assert.False(File.Exists(fileKey.KeyFilePath));
    }

    [Fact]
    public void Delete_NativeProviderWhenStoreUnavailable_PropagatesForCleanupRetry()
    {
        // The exception must propagate so T008 keeps the KeyCleanup row pending (D009 retryability).
        using TempDirectory temp = new();
        TokenKeys keys = NewTokenKeys(
            temp,
            EmptyEnvironment(),
            static () => throw new LatchkeyBackendUnavailableException("no usable OS credential store"));

        Assert.Throws<LatchkeyBackendUnavailableException>(() => keys.Delete(KeyProvider.Native));
    }
}
