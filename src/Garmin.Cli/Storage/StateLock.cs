namespace Garmin.Cli.Storage;

/// <summary>
/// Handle for the CLI state lock (<c>state.lock</c>). Disposing releases the lock; the lock is
/// held for as long as the handle lives (D009: all key/DB operations happen under it).
/// </summary>
internal sealed class StateLock : IAsyncDisposable
{
    private readonly FileStream _stream;

    internal StateLock(FileStream stream)
    {
        _stream = stream;
    }

    public ValueTask DisposeAsync()
    {
        _stream.Dispose();
        return ValueTask.CompletedTask;
    }
}
