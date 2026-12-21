namespace Garmin.Cli.Auth;

/// <summary>
/// Thrown when an operation needs stored credentials but none exist and no
/// <c>GARMIN_ACCESS_TOKEN</c> is set. Maps to exit code 3 with actionable guidance (D013).
/// </summary>
internal sealed class LoginRequiredException : Exception
{
    /// <summary>The guidance text shared by every login-required failure.</summary>
    internal const string GuidanceMessage =
        "Not signed in. Run `garmin auth login` or set GARMIN_ACCESS_TOKEN.";

    /// <summary>Creates a new instance with the standard guidance message.</summary>
    public LoginRequiredException()
        : base(GuidanceMessage)
    {
    }

    /// <summary>Creates a new instance with a custom message.</summary>
    public LoginRequiredException(string message)
        : base(message)
    {
    }
}
