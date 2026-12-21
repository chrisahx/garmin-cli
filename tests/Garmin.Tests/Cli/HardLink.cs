using System.Runtime.InteropServices;

namespace Garmin.Tests.Cli;

/// <summary>
/// Hard-link helper for the D011 link-count tests (link(2)). .NET has no managed hard-link API;
/// Linux/macOS only, which matches the Unix hardening tests that use it.
/// </summary>
internal static class HardLink
{
    public static void Create(string existingPath, string newPath)
    {
        if (Link(existingPath, newPath) != 0)
        {
            throw new IOException($"link('{existingPath}', '{newPath}') failed.");
        }
    }

    [DllImport("libc", EntryPoint = "link")]
    private static extern int Link(string oldPath, string newPath);
}
