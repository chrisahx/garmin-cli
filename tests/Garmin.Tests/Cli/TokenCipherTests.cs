using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Garmin.Cli.Auth;

namespace Garmin.Tests.Cli;

/// <summary>Covers T007-TC03 and T007-TC04 (AC2/D010): AES-GCM round-trip, tamper and AAD rejection, blob layout.</summary>
public sealed class TokenCipherTests
{
    private static readonly byte[] Key = RandomNumberGenerator.GetBytes(32);
    private static readonly byte[] OtherKey = RandomNumberGenerator.GetBytes(32);

    private static EncryptedSecretRecord SampleRecord() =>
        new()
        {
            ApiKey = "garmin-api-key-abc123",
            CachedAccessToken = "eyJhbGciOiJIUzI1NiJ9.cGF5bG9hZA.c2lnbmF0dXJl",
            CachedTokenExpiresAt = new DateTimeOffset(2026, 5, 21, 14, 30, 0, TimeSpan.Zero),
        };

    [Fact]
    public void EncryptThenDecrypt_RoundTripsTheRecord()
    {
        using var cipher = new TokenCipher(Key);
        EncryptedSecretRecord record = SampleRecord();

        byte[] blob = cipher.Encrypt(record);
        EncryptedSecretRecord decrypted = cipher.Decrypt(blob);

        Assert.Equal(record, decrypted);
    }

    [Fact]
    public void EncryptThenDecrypt_RoundTripsRecordWithoutCachedToken()
    {
        using var cipher = new TokenCipher(Key);
        EncryptedSecretRecord record = new() { ApiKey = "only-api-key" };

        byte[] blob = cipher.Encrypt(record);

        Assert.Equal(record, cipher.Decrypt(blob));
    }

    [Fact]
    public void Decrypt_WithWrongKey_Throws()
    {
        using var cipher = new TokenCipher(Key);
        byte[] blob = cipher.Encrypt(SampleRecord());
        using var wrongKeyCipher = new TokenCipher(OtherKey);

        Assert.ThrowsAny<CryptographicException>(() => wrongKeyCipher.Decrypt(blob));
    }

    [Fact]
    public void Decrypt_WithAnyTamperedByte_Throws()
    {
        using var cipher = new TokenCipher(Key);
        byte[] blob = cipher.Encrypt(SampleRecord());

        // Every byte position covers the nonce, the tag and the ciphertext regions.
        for (int i = 0; i < blob.Length; i++)
        {
            byte[] tampered = (byte[])blob.Clone();
            tampered[i] ^= 0xFF;
            Exception? exception = Record.Exception(() => cipher.Decrypt(tampered));
            Assert.True(
                exception is CryptographicException,
                $"Tampered byte {i} did not throw CryptographicException (got {exception?.GetType().Name})."
            );
        }
    }

    [Fact]
    public void Decrypt_WithDifferentAad_Throws()
    {
        using var cipher = new TokenCipher(Key);
        byte[] blob = cipher.Encrypt(SampleRecord());
        byte[] differentAad = Encoding.UTF8.GetBytes("Garmin.Cli tokens v2");

        Assert.ThrowsAny<CryptographicException>(() => cipher.Decrypt(blob, differentAad));
    }

    [Fact]
    public void Encrypt_BlobIsNonceThenTagThenCiphertextOfTheJsonRecord()
    {
        using var cipher = new TokenCipher(Key);
        EncryptedSecretRecord record = SampleRecord();
        byte[] expectedPlaintext = JsonSerializer.SerializeToUtf8Bytes(
            record,
            new JsonSerializerOptions(JsonSerializerDefaults.Web)
        );

        byte[] blob = cipher.Encrypt(record);

        Assert.Equal(12 + 16 + expectedPlaintext.Length, blob.Length);
    }

    [Fact]
    public void Encrypt_BlobSlices_AreIndependentlyDecryptableByTheBclCipher()
    {
        // F7/TC04 strengthening: decrypt the specified blob slices with BCL AesGcm and the
        // literal approved AAD, so a nonce/tag role swap in the cipher cannot pass.
        using var cipher = new TokenCipher(Key);
        EncryptedSecretRecord record = SampleRecord();
        byte[] expectedPlaintext = JsonSerializer.SerializeToUtf8Bytes(
            record,
            new JsonSerializerOptions(JsonSerializerDefaults.Web)
        );

        byte[] blob = cipher.Encrypt(record);

        byte[] nonce = blob[..12];
        byte[] tag = blob[12..28];
        byte[] ciphertext = blob[28..];
        Assert.Equal(expectedPlaintext.Length, ciphertext.Length);

        using AesGcm aes = new(Key, 16);
        byte[] plaintext = new byte[ciphertext.Length];
        aes.Decrypt(nonce, ciphertext, tag, plaintext, Encoding.UTF8.GetBytes("Garmin.Cli tokens v1"));
        Assert.Equal(expectedPlaintext, plaintext);

        // Swapped roles cannot work: the tag slice is not a valid nonce size, and a 12-byte
        // tag slice is not a valid tag size.
        Assert.Throws<ArgumentException>(() =>
            aes.Decrypt(
                tag,
                ciphertext,
                nonce,
                new byte[ciphertext.Length],
                Encoding.UTF8.GetBytes("Garmin.Cli tokens v1")
            )
        );
        Assert.Throws<ArgumentException>(() =>
            aes.Decrypt(
                nonce,
                ciphertext,
                tag[..12],
                new byte[ciphertext.Length],
                Encoding.UTF8.GetBytes("Garmin.Cli tokens v1")
            )
        );
    }

    [Fact]
    public void Encrypt_SamePlaintextTwice_ProducesDifferentBlobs()
    {
        using var cipher = new TokenCipher(Key);
        EncryptedSecretRecord record = SampleRecord();

        byte[] first = cipher.Encrypt(record);
        byte[] second = cipher.Encrypt(record);

        Assert.NotEqual(first, second);
        Assert.False(first.AsSpan(0, 12).SequenceEqual(second.AsSpan(0, 12)));
    }

    [Fact]
    public void Constructor_WithWrongKeySize_Throws()
    {
        Assert.Throws<ArgumentException>(() => new TokenCipher(RandomNumberGenerator.GetBytes(16)));
    }
}
