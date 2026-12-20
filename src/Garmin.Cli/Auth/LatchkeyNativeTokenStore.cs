using Latchkey;

namespace Garmin.Cli.Auth;

/// <summary>
/// Production native token store backed by Latchkey (D011): Windows Credential Manager, macOS
/// Keychain or Linux Secret Service, scoped to the CLI service name. Construction throws
/// <see cref="LatchkeyBackendUnavailableException"/> when no usable OS store exists (headless
/// Linux, locked vault); <see cref="TokenKeys"/> treats that as Native unavailability.
/// Not directly unit-tested on this host: the Latchkey backend is environment-dependent, and
/// tests exercise the <see cref="INativeTokenStore"/> seam with fakes instead.
/// </summary>
internal sealed class LatchkeyNativeTokenStore : INativeTokenStore
{
    private readonly ILatchkey _latchkey;

    public LatchkeyNativeTokenStore(string serviceName)
    {
        _latchkey = LatchkeyFactory.Create(serviceName);
    }

    public void Set(string entry, ReadOnlySpan<byte> key)
    {
        _latchkey.Set(entry, key);
    }

    public byte[]? GetBytes(string entry)
    {
        return _latchkey.GetBytes(entry);
    }

    public bool Delete(string entry)
    {
        return _latchkey.Delete(entry);
    }
}
