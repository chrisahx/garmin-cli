namespace Garmin.Tests.Cli;

/// <summary>
/// In-memory replacement for the environment seam (<c>Func&lt;string, string?&gt;</c>) used for the
/// D012 variables; tests never read or mutate the real process environment.
/// </summary>
internal sealed class FakeEnv
{
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    public FakeEnv Set(string name, string value)
    {
        _values[name] = value;
        return this;
    }

    public string? Read(string name) => _values.TryGetValue(name, out string? value) ? value : null;

    /// <summary>The seam function injected into the CLI services.</summary>
    public Func<string, string?> AsFunc() => Read;
}
