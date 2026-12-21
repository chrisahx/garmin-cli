namespace Garmin.Cli.Auth;

/// <summary>
/// Thrown when the external encryption key is unusable (D011/D012): GARMIN_ENCRYPTION_KEY set
/// but not valid base64 of exactly 32 bytes, or recorded for a login but not set. Invalid
/// external keys fail hard with no fallback.
/// </summary>
internal sealed class InvalidEncryptionKeyException : Exception
{
    public InvalidEncryptionKeyException(string message)
        : base(message)
    {
    }
}
