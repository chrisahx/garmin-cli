using Garmin.Cli.Auth;

namespace Garmin.Tests.Cli;

/// <summary>
/// In-memory fake for the <see cref="Auth.INativeTokenStore"/> seam, so tests never require a
/// real OS keyring. Individual operations can be made to throw to simulate an unavailable or
/// misbehaving vault, and read-backs can be corrupted to exercise the fixed-time compare path.
/// </summary>
internal sealed class FakeNativeTokenStore : INativeTokenStore
{
    private readonly Dictionary<string, byte[]> _entries = new();

    public Exception? ThrowOnSet { get; set; }

    public Exception? ThrowOnGet { get; set; }

    public Exception? ThrowOnDelete { get; set; }

    /// <summary>When true, GetBytes returns different bytes than were stored (read-back corruption).</summary>
    public bool CorruptReadBack { get; set; }

    public int SetCount { get; private set; }

    public int EntryCount => _entries.Count;

    public void Set(string entry, ReadOnlySpan<byte> key)
    {
        if (ThrowOnSet != null)
        {
            throw ThrowOnSet;
        }

        _entries[entry] = key.ToArray();
        SetCount++;
    }

    public byte[]? GetBytes(string entry)
    {
        if (ThrowOnGet != null)
        {
            throw ThrowOnGet;
        }

        if (!_entries.TryGetValue(entry, out byte[]? value))
        {
            return null;
        }

        if (CorruptReadBack && value.Length > 0)
        {
            byte[] corrupted = new byte[value.Length];
            corrupted[0] = value[0] == 0 ? (byte)1 : (byte)0;
            return corrupted;
        }

        // Hand out a fresh copy, mirroring the real stores (Latchkey marshals, file reads allocate):
        // TokenKeys documents that ownership of a returned key transfers to the caller, which may
        // zeroize it after use. Returning the internal array would let a caller's zeroization
        // corrupt the fake's own storage.
        return (byte[])value.Clone();
    }

    public string? LastDeleteAttempt { get; private set; }

    public bool Delete(string entry)
    {
        LastDeleteAttempt = entry;
        if (ThrowOnDelete != null)
        {
            throw ThrowOnDelete;
        }

        return _entries.Remove(entry);
    }
}
