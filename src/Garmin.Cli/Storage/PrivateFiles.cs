using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace Garmin.Cli.Storage;

/// <summary>
/// Shared creation policy for all CLI-owned state (D011, architecture §4.8): directories 0700 on
/// Unix / current-user-only protected ACLs on Windows; files 0600/owner-only; symlinked path
/// components rejected; exclusive creation with private permissions from the outset. Callers own
/// the returned <see cref="FileStream"/> and are responsible for flushing it to disk.
/// </summary>
internal static class PrivateFiles
{
    // open(2) flags and modes. Linux values verified on the test host; macOS BSD values per
    // <sys/fcntl.h> (review-only on this host). O_EXCL and 0600 agree on both platforms.
    private const int O_RDONLY = 0x0;
    private const int O_WRONLY = 0x1;
    private const int O_EXCL = 0x80;
    private const int ModeOwnerReadWrite = 0x180; // 0600
    private const int EEXIST = 17;

    private static int O_CREAT => OperatingSystem.IsLinux() ? 0x40 : 0x200;
    private static int O_NONBLOCK => OperatingSystem.IsLinux() ? 0x800 : 0x4;
    private static int O_NOFOLLOW => OperatingSystem.IsLinux() ? 0x20000 : 0x100;

    /// <summary>
    /// Ensures <paramref name="path"/> exists as a private directory: 0700 on Unix (validated
    /// afterwards), current-user-only protected ACLs on Windows. Missing parents are created with
    /// default permissions; only the CLI-owned leaf is tightened.
    /// </summary>
    public static void EnsurePrivateDirectory(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        RejectLink(path);
        Directory.CreateDirectory(path);

        if (OperatingSystem.IsWindows())
        {
            RestrictWindowsDirectory(path);
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            UnixKeySecurity.ValidatePrivateDirectory(path);
        }
        else
        {
            throw new PlatformNotSupportedException(
                $"Private directories are not supported on {RuntimeInformation.OSDescription}.");
        }
    }

    /// <summary>
    /// Rejects symlinked (Unix) or reparse-point (Windows) path components for
    /// <paramref name="path"/>, so private state is never created or validated through a link.
    /// </summary>
    public static void RejectLink(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            UnixKeySecurity.RejectAncestorLinks(path);
            return;
        }

        if (OperatingSystem.IsWindows())
        {
            RejectWindowsReparsePoints(path);
            return;
        }

        throw new PlatformNotSupportedException(
            $"Link rejection is not supported on {RuntimeInformation.OSDescription}.");
    }

    /// <summary>
    /// Creates a new file exclusively (fails if it already exists) with owner-only permissions
    /// from the outset: 0600 via raw <c>open(O_CREAT|O_EXCL|O_NOFOLLOW|O_NONBLOCK)</c> plus
    /// <c>fchmod</c> on Unix, <c>FileMode.CreateNew</c> plus a current-user-only
    /// <c>FileSecurity</c> on Windows.
    /// </summary>
    public static FileStream CreatePrivateFileExclusively(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        RejectLink(path);

        return OperatingSystem.IsWindows()
            ? CreateWindowsFileExclusively(path)
            : CreateUnixFileExclusively(path);
    }

    private static FileStream CreateUnixFileExclusively(string path)
    {
        RequireUnix("Private files");

        int flags = O_WRONLY | O_CREAT | O_EXCL | O_NOFOLLOW | O_NONBLOCK;
        int fd = OpenUnix(path, flags, ModeOwnerReadWrite);
        if (fd < 0)
        {
            if (Marshal.GetLastPInvokeError() == EEXIST)
            {
                throw new IOException($"File already exists (exclusive creation refused): '{path}'.");
            }

            throw PInvokeFailed(path, "open");
        }

        // FileStream takes ownership of the handle on success; CA2000 cannot model that transfer.
#pragma warning disable CA2000
        SafeFileHandle handle = new(fd, ownsHandle: true);
#pragma warning restore CA2000
        try
        {
            // fchmod defeats a restrictive umask so the mode is exactly 0600 from the outset.
            if (FchmodUnix(fd, ModeOwnerReadWrite) != 0)
            {
                throw PInvokeFailed(path, "fchmod");
            }

            return new FileStream(handle, FileAccess.Write);
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Opens an existing file for reading with <c>O_NOFOLLOW|O_NONBLOCK</c> on Unix (the stricter
    /// variant used for key loads: a planted link or FIFO cannot hang or redirect the CLI), or
    /// with a managed read-only open on Windows.
    /// </summary>
    public static FileStream OpenPrivateFileForRead(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        RejectLink(path);

        return OperatingSystem.IsWindows()
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)
            : OpenUnixFileForRead(path);
    }

    private static FileStream OpenUnixFileForRead(string path)
    {
        RequireUnix("Private files");

        int fd = OpenUnix(path, O_RDONLY | O_NOFOLLOW | O_NONBLOCK, mode: 0);
        if (fd < 0)
        {
            throw PInvokeFailed(path, "open");
        }

        // FileStream takes ownership of the handle on success; CA2000 cannot model that transfer.
#pragma warning disable CA2000
        SafeFileHandle handle = new(fd, ownsHandle: true);
#pragma warning restore CA2000
        try
        {
            return new FileStream(handle, FileAccess.Read);
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    private static void RequireUnix(string feature)
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            throw new PlatformNotSupportedException(
                $"{feature} are not supported on {RuntimeInformation.OSDescription}.");
        }
    }

    private static int OpenUnix(string path, int flags, int mode)
    {
        // macOS resolves open through libSystem explicitly; "libc" is the glibc/musl name.
        return OperatingSystem.IsLinux()
            ? Open(path, flags, mode)
            : OpenMacOs(path, flags, mode);
    }

    private static int FchmodUnix(int fd, int mode)
    {
        return OperatingSystem.IsLinux()
            ? Fchmod(fd, mode)
            : FchmodMacOs(fd, mode);
    }

    [SupportedOSPlatform("windows")]
    private static void RestrictWindowsDirectory(string path)
    {
        DirectorySecurity security = new();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(
            CurrentUserSid(),
            FileSystemRights.FullControl,
            AccessControlType.Allow));
        new DirectoryInfo(path).SetAccessControl(security);
    }

    [SupportedOSPlatform("windows")]
    private static FileStream CreateWindowsFileExclusively(string path)
    {
        FileStream stream = new(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        try
        {
            // FileStream cannot take a security descriptor at creation; restrict immediately so
            // the file is owner-only from the first observable state onwards.
            FileSecurity security = new();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            security.AddAccessRule(new FileSystemAccessRule(
                CurrentUserSid(),
                FileSystemRights.FullControl,
                AccessControlType.Allow));
            stream.SetAccessControl(security);
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    [SupportedOSPlatform("windows")]
    private static void RejectWindowsReparsePoints(string path)
    {
        string fullPath = Path.GetFullPath(path);
        string root = Path.GetPathRoot(fullPath)!;
        string current = root;

        foreach (string segment in fullPath[root.Length..]
                     .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            FileAttributes attributes;
            try
            {
                attributes = File.GetAttributes(current);
            }
            catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
            {
                break; // The component does not exist; deeper components cannot exist either.
            }

            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new KeySecurityException(
                    $"Refusing to use symlinked or reparse path component '{current}'.");
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static SecurityIdentifier CurrentUserSid()
    {
        return WindowsIdentity.GetCurrent().User
            ?? throw new KeySecurityException("Cannot determine the current Windows user.");
    }

    private static IOException PInvokeFailed(string path, string operation)
    {
        int errno = Marshal.GetLastPInvokeError();
        return new IOException($"{operation}('{path}') failed with errno {errno}.");
    }

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    private static extern int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, int mode);

    [DllImport("libSystem.dylib", EntryPoint = "open", SetLastError = true)]
    private static extern int OpenMacOs([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, int mode);

    [DllImport("libc", EntryPoint = "fchmod", SetLastError = true)]
    private static extern int Fchmod(int fd, int mode);

    [DllImport("libSystem.dylib", EntryPoint = "fchmod", SetLastError = true)]
    private static extern int FchmodMacOs(int fd, int mode);
}
