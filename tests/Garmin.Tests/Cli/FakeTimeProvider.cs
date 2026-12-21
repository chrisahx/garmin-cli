namespace Garmin.Tests.Cli;

/// <summary>
/// Settable fake clock (D003): the one-hour cached-token reuse window is exercised by moving
/// <see cref="UtcNow"/>, never by wall-clock sleeps.
/// </summary>
internal sealed class FakeTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => UtcNow;
}
