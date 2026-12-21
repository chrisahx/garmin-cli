namespace Garmin.Cli.Storage;

/// <summary>
/// Thrown when a CLI-owned private file or directory violates the D011 hardening policy:
/// wrong owner, wrong mode bits, unexpected link count, non-regular file type, symlinked
/// path components, or (on Windows) ACL problems.
/// </summary>
internal sealed class KeySecurityException : Exception
{
    public KeySecurityException(string message)
        : base(message)
    {
    }

    public KeySecurityException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
