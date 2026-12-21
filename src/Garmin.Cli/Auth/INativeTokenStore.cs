namespace Garmin.Cli.Auth;

/// <summary>
/// Seam for the OS credential store backing the Native key provider (D011). Production uses
/// <see cref="LatchkeyNativeTokenStore"/> (Latchkey: Credential Manager / Keychain / Secret
/// Service); tests inject fakes so no real OS keyring is required.
/// </summary>
internal interface INativeTokenStore
{
    /// <summary>Stores (upserts) the key bytes for <paramref name="entry"/>.</summary>
    void Set(string entry, ReadOnlySpan<byte> key);

    /// <summary>Returns the stored bytes, or null when the entry does not exist. The caller owns the array.</summary>
    byte[]? GetBytes(string entry);

    /// <summary>Deletes the entry. Returns false when it did not exist; idempotent.</summary>
    bool Delete(string entry);
}
