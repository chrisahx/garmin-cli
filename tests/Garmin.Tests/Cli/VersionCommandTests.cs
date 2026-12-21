using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Garmin.Cli;

namespace Garmin.Tests.Cli;

/// <summary>
/// Process-level coverage for the global <c>--version</c> option (T001, RD02): the built
/// <c>garmin</c> executable prints the assembly informational version without any
/// <c>+sourceRevision</c> suffix, exits 0 and creates no state files. The apphost and
/// <c>garmin.dll</c> sit next to the test assembly (project reference), so the probe runs with an
/// isolated <c>GARMIN_DATA_DIR</c> and cleared <c>GARMIN_*</c> environment. The network-free
/// guarantee is structural: Spectre answers <c>--version</c> before any command — and therefore
/// before any HTTP path — executes, and the services <see cref="CliApplication"/> builds for a
/// run stay inert until a command uses them.
/// </summary>
public sealed class VersionCommandTests
{
    private static readonly TimeSpan ProcessTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The informational version of the assembly under test, without the <c>+suffix</c> part.</summary>
    private static string ExpectedVersion
    {
        get
        {
            string informationalVersion = typeof(CliApplication)
                .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
                .InformationalVersion;
            int separator = informationalVersion.IndexOf('+');
            return separator < 0 ? informationalVersion : informationalVersion[..separator];
        }
    }

    // T001-TC01/TC02: `garmin --version` exits 0, prints exactly the informational version
    // (single line, no suffix, no ANSI) on stdout with nothing on stderr, and creates no state
    // in the isolated data directory.
    [Fact]
    public void Version_PrintsInformationalVersionAndCreatesNoState()
    {
        using TempDirectory temp = new();
        string dataDirectory = temp.Combine("data");

        (int exitCode, string stdout, string stderr) = RunGarmin(["--version"], dataDirectory);

        Assert.Equal(0, exitCode);
        Assert.Equal(ExpectedVersion, stdout.Trim());
        Assert.Equal(string.Empty, stderr.Trim());
        Assert.False(Directory.Exists(dataDirectory), "--version must not create the state directory.");
    }

    // T001-TC01 (unit level): the reported version is the assembly's informational version
    // without the +suffix — the same string the process probe above verifies end to end.
    [Fact]
    public void ResolveApplicationVersion_MatchesAssemblyInformationalVersionWithoutSuffix()
    {
        Assert.Equal(ExpectedVersion, CliApplication.ResolveApplicationVersion());
        Assert.DoesNotContain("+", CliApplication.ResolveApplicationVersion(), StringComparison.Ordinal);
    }

    // T001-TC04: the +sourceRevision suffix is stripped from the reported version. The process
    // fixture cannot vary the assembly metadata, so the boundary logic is pinned directly here.
    [Theory]
    [InlineData("1.2.3+deadbeef", "1.2.3")]
    [InlineData("1.2.3", "1.2.3")]
    [InlineData("1.2.3-beta.1+deadbeef", "1.2.3-beta.1")]
    [InlineData("1.2.3+", "1.2.3")]
    public void VersionWithoutSourceRevision_StripsSourceRevisionSuffix(string informationalVersion, string expected)
    {
        Assert.Equal(expected, CliApplication.VersionWithoutSourceRevision(informationalVersion));
    }

    // Documented degradation (T001 constraint): a broken build without version metadata fails
    // through the D013 contract (mapped to exit 1) with an actionable message — never a stack
    // trace and never a silently version-less CLI.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void VersionWithoutSourceRevision_MissingVersion_FailsWithActionableMessage(string? informationalVersion)
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            CliApplication.VersionWithoutSourceRevision(informationalVersion)
        );
        Assert.Contains("-p:Version", exception.Message, StringComparison.Ordinal);
    }

    private static (int ExitCode, string StdOut, string StdErr) RunGarmin(string[] arguments, string dataDirectory)
    {
        string executable = Path.Combine(
            AppContext.BaseDirectory,
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "garmin.exe" : "garmin"
        );
        Assert.True(
            File.Exists(executable),
            $"The garmin apphost was not found next to the test assembly: {executable}"
        );

        ProcessStartInfo startInfo = new(executable)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        // Isolation (RD07 posture): a private data directory and no inherited GARMIN_* seams.
        List<string> inheritedGarminVariables =
        [
            .. startInfo
                .EnvironmentVariables.Keys.Cast<string>()
                .Where(name => name.StartsWith("GARMIN_", StringComparison.Ordinal)),
        ];
        foreach (string name in inheritedGarminVariables)
        {
            startInfo.EnvironmentVariables.Remove(name);
        }

        startInfo.EnvironmentVariables["GARMIN_DATA_DIR"] = dataDirectory;

        using Process process = new() { StartInfo = startInfo };
        process.Start();
        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
        Task<string> stderrTask = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(ProcessTimeout))
        {
            process.Kill(entireProcessTree: true);
            Assert.Fail($"garmin {string.Join(' ', arguments)} did not exit within {ProcessTimeout}.");
        }

        return (process.ExitCode, stdoutTask.Result, stderrTask.Result);
    }
}
