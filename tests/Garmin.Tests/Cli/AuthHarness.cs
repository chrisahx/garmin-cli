using System.Security.Cryptography;
using Garmin.Cli;
using Garmin.Cli.Auth;
using Garmin.Cli.Storage;
using Garmin.Core;

namespace Garmin.Tests.Cli;

/// <summary>
/// Shared fixture for the T008 auth tests: temp data/config directories, fake env/clock/native
/// store, a fake token endpoint and the <see cref="LocalAuth"/> under test. Noninteractive on
/// Linux by construction: no network, no real keyring, no wall-clock dependence, no real console.
/// </summary>
internal sealed class AuthHarness : IDisposable
{
    public TempDirectory Temp { get; } = new();

    public FakeEnv Env { get; } = new();

    public FakeTimeProvider Clock { get; } = new();

    public FakeHttpMessageHandler Handler { get; } = new();

    public FakeNativeTokenStore NativeStore { get; } = new();

    /// <summary>Captures the CLI's stdout (the <see cref="CliApplication"/> output seam).</summary>
    public StringWriter Output { get; } = new();

    public LocalStore Store { get; }

    public FileTokenKey FileTokenKey { get; }

    public TokenKeys TokenKeys { get; }

    public HttpClient HttpClient { get; }

    public LocalAuth Auth { get; }

    /// <param name="allowInteractivePrompt">Enables the hidden-prompt path in <see cref="LocalAuth"/>.</param>
    /// <param name="readSecret">The prompt seam; the default throws so an unexpected prompt fails the test loudly.</param>
    public AuthHarness(bool allowInteractivePrompt = false, Func<string, string>? readSecret = null)
    {
        Store = new LocalStore(Temp.Combine("data"));
        FileTokenKey = new FileTokenKey(Store.DatabasePath, Temp.Combine("config"));
        TokenKeys = new TokenKeys(FileTokenKey, () => Env.Read(TokenKeys.EnvironmentKeyVariable), () => NativeStore);
        HttpClient = Handler.CreateClient();
        Auth = new LocalAuth(
            Store,
            TokenKeys,
            new GarminAuthClient(HttpClient),
            Env.AsFunc(),
            Clock,
            allowInteractivePrompt,
            readSecret ?? (_ => throw new InvalidOperationException("No prompt was expected in this test."))
        );
    }

    /// <summary>This store's native key entry name (D020 store-scoped).</summary>
    public string NativeEntryName => TokenKeys.NativeEntryNamePrefix + FileTokenKey.StoreId;

    /// <summary>
    /// Builds a <see cref="CliApplication"/> wired to the harness fakes: temp data/config dirs,
    /// fake env/clock/native store, fake HTTP handler and a capturing stdout. Noninteractive by
    /// default; the prompt seam throws unless a test supplies one.
    /// </summary>
    public CliApplication CreateApp(bool interactive = false, Func<string, string>? readSecret = null) =>
        new(
            Store.DataDirectory,
            HttpClient,
            Env.AsFunc(),
            Clock,
            interactive,
            readSecret ?? (_ => throw new InvalidOperationException("No prompt was expected in this test.")),
            nativeTokenStore: NativeStore,
            configDirectory: Temp.Combine("config"),
            output: Output
        );

    public async Task InitializeAsync() => await Store.OpenAsync();

    /// <summary>
    /// Creates a deterministic 32-byte key and makes it loadable through
    /// <see cref="TokenKeys.Load"/> for the given provider (fake native entry, env var or file key).
    /// </summary>
    public byte[] SeedKey(KeyProvider provider)
    {
        byte[] key = [.. Enumerable.Range(0, 32).Select(index => (byte)(index + (int)provider))];
        switch (provider)
        {
            case KeyProvider.Native:
                NativeStore.Set(NativeEntryName, key);
                break;
            case KeyProvider.External:
                Env.Set(TokenKeys.EnvironmentKeyVariable, Convert.ToBase64String(key));
                break;
            case KeyProvider.File:
                FileTokenKey.CreateNew();
                key = FileTokenKey.TryLoad()
                    ?? throw new InvalidOperationException("The file key is missing immediately after creation.");
                break;
        }

        return key;
    }

    /// <summary>Persists an encrypted credentials row directly (seed for token-lifecycle tests).</summary>
    public void SeedCredentials(
        string apiKey,
        string? cachedToken,
        DateTimeOffset? cachedExpiresAt,
        KeyProvider provider
    )
    {
        byte[] key = SeedKey(provider);
        try
        {
            using TokenCipher cipher = new(key);
            Store.SaveCredentials(
                cipher.Encrypt(
                    new EncryptedSecretRecord
                    {
                        ApiKey = apiKey,
                        CachedAccessToken = cachedToken,
                        CachedTokenExpiresAt = cachedExpiresAt,
                    }
                ),
                provider
            );
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    /// <summary>Decrypts the stored credentials row through the recorded provider, or returns null when signed out.</summary>
    public EncryptedSecretRecord? ReadStoredRecord()
    {
        CredentialRow? row = Store.GetCredentials();
        if (row == null)
        {
            return null;
        }

        byte[] key = TokenKeys.Load((KeyProvider)row.KeyProvider);
        try
        {
            using TokenCipher cipher = new(key);
            return cipher.Decrypt(row.EncryptedSecrets);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public void Dispose()
    {
        HttpClient.Dispose();
        Handler.Dispose();
        Store.Dispose();
        Temp.Dispose();
    }
}
