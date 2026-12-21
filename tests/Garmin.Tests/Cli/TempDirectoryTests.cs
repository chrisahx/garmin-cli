namespace Garmin.Tests.Cli;

/// <summary>
/// Coverage for the fixture's symlink-free temp-root resolution: macOS $TMPDIR lives under the
/// /var -> /private/var symlink, which UnixKeySecurity.RejectAncestorLinks correctly refuses, so
/// the fixture must land on a canonical path instead of weakening the check.
/// </summary>
public sealed class TempDirectoryTests
{
    [Fact]
    public void ResolveSymlinkFreePath_ReplacesSymlinkedComponentsWithTheirTargets()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string real = temp.Combine("real");
        Directory.CreateDirectory(real);
        string link = temp.Combine("link");
        Directory.CreateSymbolicLink(link, real);

        string resolved = TempDirectory.ResolveSymlinkFreePath(temp.Combine("link", "nested", "file"));

        Assert.Equal(Path.GetFullPath(Path.Combine(real, "nested", "file")), resolved);
    }

    [Fact]
    public void ResolveSymlinkFreePath_LeavesPathsUnchangedWhenNoComponentIsALink()
    {
        using TempDirectory temp = new();
        string path = temp.Combine("plain", "file");

        Assert.Equal(Path.GetFullPath(path), TempDirectory.ResolveSymlinkFreePath(path));
    }
}
