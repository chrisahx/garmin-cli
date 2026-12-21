namespace Garmin.Cli;

/// <summary>
/// Thrown for invalid or missing command input: malformed arguments, a missing noninteractive
/// API key, or a conflicting invocation mode. Maps to exit code 2 (D013).
/// </summary>
internal sealed class InvalidArgumentsException : Exception
{
    /// <summary>Creates a new instance.</summary>
    /// <param name="message">Actionable guidance shown to the user.</param>
    /// <param name="errorCode">
    /// Optional stable JSON error code overriding the default <c>invalid_argument</c>
    /// (see <see cref="Output.CliErrorCodes"/>).
    /// </param>
    public InvalidArgumentsException(string message, string? errorCode = null)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    /// <summary>The stable JSON error code, or null for the default <c>invalid_argument</c>.</summary>
    public string? ErrorCode { get; }
}
