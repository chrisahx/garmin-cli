namespace Garmin.Cli.Storage;

/// <summary>
/// Thrown when the CLI state lock (<c>state.lock</c>) cannot be acquired within the configured
/// timeout (D009: 100 ms retry, default 20 s cap). Another CLI invocation is presumably active.
/// </summary>
internal sealed class LockTimeoutException : Exception
{
    public LockTimeoutException(string message)
        : base(message)
    {
    }
}
