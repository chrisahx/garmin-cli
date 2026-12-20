using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Garmin.Cli.Auth;

/// <summary>
/// AES-GCM 256 encryption of the JSON secret record (D010): fresh 12-byte nonce per encryption,
/// 16-byte tag, blob layout <c>nonce(12) | tag(16) | ciphertext</c>, and the AAD purpose binding
/// literal so blobs cannot be transplanted into other contexts. Plaintext buffers are zeroized
/// after use; key material is never printed.
/// </summary>
internal sealed class TokenCipher : IDisposable
{
    internal const string PurposeAad = "Garmin.Cli tokens v1";

    private const int KeySizeInBytes = 32;
    private const int NonceSizeInBytes = 12;
    private const int TagSizeInBytes = 16;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly byte[] PurposeAadBytes = Encoding.UTF8.GetBytes(PurposeAad);

    private readonly AesGcm _aesGcm;
    private readonly byte[] _key;
    private bool _disposed;

    public TokenCipher(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != KeySizeInBytes)
        {
            throw new ArgumentException($"Encryption key must be {KeySizeInBytes} bytes.", nameof(key));
        }

        _key = (byte[])key.Clone();
        try
        {
            _aesGcm = new AesGcm(_key, TagSizeInBytes);
        }
        catch
        {
            // F8: never leave an internally-owned key clone behind if construction fails.
            CryptographicOperations.ZeroMemory(_key);
            throw;
        }
    }

    public byte[] Encrypt(EncryptedSecretRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        byte[] plaintext = JsonSerializer.SerializeToUtf8Bytes(record, JsonOptions);
        try
        {
            byte[] nonce = RandomNumberGenerator.GetBytes(NonceSizeInBytes);
            byte[] tag = new byte[TagSizeInBytes];
            byte[] ciphertext = new byte[plaintext.Length];
            _aesGcm.Encrypt(nonce, plaintext, ciphertext, tag, PurposeAadBytes);

            byte[] blob = new byte[NonceSizeInBytes + TagSizeInBytes + ciphertext.Length];
            nonce.CopyTo(blob, 0);
            tag.CopyTo(blob, NonceSizeInBytes);
            ciphertext.CopyTo(blob, NonceSizeInBytes + TagSizeInBytes);
            return blob;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    public EncryptedSecretRecord Decrypt(byte[] blob)
    {
        return Decrypt(blob, additionalAuthenticatedData: null);
    }

    public EncryptedSecretRecord Decrypt(byte[] blob, byte[]? additionalAuthenticatedData)
    {
        ArgumentNullException.ThrowIfNull(blob);
        if (blob.Length < NonceSizeInBytes + TagSizeInBytes)
        {
            throw new CryptographicException("Encrypted blob is too short.");
        }

        byte[] aad = additionalAuthenticatedData ?? PurposeAadBytes;
        byte[] nonce = blob.AsSpan(0, NonceSizeInBytes).ToArray();
        byte[] tag = blob.AsSpan(NonceSizeInBytes, TagSizeInBytes).ToArray();
        byte[] ciphertext = blob[(NonceSizeInBytes + TagSizeInBytes)..];
        byte[] plaintext = new byte[ciphertext.Length];
        try
        {
            // Throws CryptographicException when the tag, key or AAD do not match.
            _aesGcm.Decrypt(nonce, ciphertext, tag, plaintext, aad);
            EncryptedSecretRecord? record = JsonSerializer.Deserialize<EncryptedSecretRecord>(plaintext, JsonOptions);
            return record ?? throw new CryptographicException("Decrypted blob is not a valid secret record.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        CryptographicOperations.ZeroMemory(_key);
        _aesGcm.Dispose();
    }
}
