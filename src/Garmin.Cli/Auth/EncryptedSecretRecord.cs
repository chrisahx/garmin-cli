namespace Garmin.Cli.Auth;

/// <summary>
/// Plaintext secret record protected by <see cref="TokenCipher"/> (D009): the Garmin personal API
/// key is the root secret; the cached bearer token is an optimization only. Serialized as
/// camelCase JSON and encrypted as the cipher plaintext.
/// </summary>
internal sealed record EncryptedSecretRecord
{
    public required string ApiKey { get; init; }

    public string? CachedAccessToken { get; init; }

    public DateTimeOffset? CachedTokenExpiresAt { get; init; }
}
