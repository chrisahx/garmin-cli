namespace Garmin.Cli.Output;

/// <summary>
/// A structured warning carried alongside a successful result: rendered as a human line in
/// human mode and as a <c>warnings</c> array inside the JSON <c>data</c> payload (D013).
/// </summary>
/// <param name="Code">Stable warning identifier (see the constants below).</param>
/// <param name="Message">Human-readable explanation.</param>
internal sealed record CliWarning(string Code, string Message)
{
    /// <summary>The encryption key fell back to a permission-protected file (D011).</summary>
    internal const string FileKeyStorage = "file_key_storage";

    /// <summary>A logout key deletion failed and its cleanup row is still pending (D009).</summary>
    internal const string KeyCleanupPending = "key_cleanup_pending";

    /// <summary>The stored credentials record could not be decrypted for reading.</summary>
    internal const string CredentialsUnreadable = "credentials_unreadable";
}
