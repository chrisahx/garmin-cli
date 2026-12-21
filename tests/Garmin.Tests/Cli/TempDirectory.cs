namespace Garmin.Tests.Cli;

/// <summary>Isolated temporary directory fixture, deleted best-effort on dispose.</summary>
internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        // Resolve the temp root to a symlink-free path before use: on macOS $TMPDIR is under
        // /var, a symlink to /private/var, which UnixKeySecurity.RejectAncestorLinks correctly
        // refuses (mirrors the release.py smoke() fix; a no-op where no component is a link).
        string root = ResolveSymlinkFreePath(System.IO.Path.GetTempPath());
        Path = System.IO.Path.Combine(root, "garmin-cli-t007-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string Combine(params string[] parts)
    {
        return System.IO.Path.Combine([Path, .. parts]);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // Best effort; the OS reaps temp directories.
        }
    }

    /// <summary>
    /// Returns <paramref name="path"/> with every symlinked component replaced by its target.
    /// Test-harness only: keeps the fixture's path canonical so security checks that refuse
    /// symlinked ancestors do not fire on the fixture itself (macOS /var -> /private/var).
    /// </summary>
    internal static string ResolveSymlinkFreePath(string path)
    {
        string fullPath = System.IO.Path.GetFullPath(path);
        string root = System.IO.Path.GetPathRoot(fullPath)!;
        string current = root;
        foreach (
            string segment in fullPath[root.Length..]
                .Split(System.IO.Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries)
        )
        {
            current = ResolveComponent(current, segment);
        }

        return current;
    }

    /// <summary>
    /// Appends <paramref name="segment"/> to <paramref name="current"/> and follows any symlink
    /// target to a fixed point. The guard bounds pathological chains; ResolveLinkTarget returns
    /// the path itself when the component is not a link or does not exist, so the loop exits.
    /// </summary>
    private static string ResolveComponent(string current, string segment)
    {
        string resolved = System.IO.Path.Combine(current, segment);
        for (int guard = 0; guard < 64; guard++)
        {
            string next;
            try
            {
                System.IO.FileSystemInfo? target = System.IO.Directory.ResolveLinkTarget(
                    resolved,
                    returnFinalTarget: true
                );
                next = target?.FullName ?? resolved;
            }
            catch (DirectoryNotFoundException)
            {
                break; // The component does not exist, so it cannot be a symlink.
            }

            if (string.Equals(next, resolved, StringComparison.Ordinal))
            {
                break;
            }

            resolved = next;
        }

        return resolved;
    }
}
