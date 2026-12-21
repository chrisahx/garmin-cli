using System.Linq;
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
    // open(2) flags and modes. These are architecture-specific ABI constants; each value is
    // sourced from the authoritative header for its target (F1/F2):
    //   Linux x86_64 — /usr/include/asm-generic/fcntl.h (verified on this host): O_CREAT 0x40,
    //                  O_EXCL 0x80, O_NONBLOCK 0x800, O_NOFOLLOW 0x20000 (octal 00400000).
    //   Linux arm64  — arch/arm64/include/uapi/asm/fcntl.h overrides O_NOFOLLOW to (1<<15)
    //                  = 0x8000 (the asm-generic 0x20000 is arm64's O_LARGEFILE); O_CREAT,
    //                  O_EXCL and O_NONBLOCK come from asm-generic and match x86_64.
    //   macOS        — XNU bsd/sys/fcntl.h: O_CREAT 0x200, O_EXCL 0x800, O_NONBLOCK 0x4,
    //                  O_NOFOLLOW 0x100 (review-only on this Linux host).
    // Other Linux architectures are refused fail-closed: their UAPI flag values are not verified
    // here, and guessing O_NOFOLLOW would silently disable the no-follow guarantee.
    private const int O_RDONLY = 0x0;
    private const int O_WRONLY = 0x1;
    private const int O_RDWR = 0x2;
    private const int ModeOwnerReadWrite = 0x180; // 0600
    private const int EEXIST = 17;

    private static int O_CREAT => OperatingSystem.IsMacOS() ? 0x200 : RequireVerifiedLinuxAbi(0x40);
    private static int O_EXCL => OperatingSystem.IsMacOS() ? 0x800 : RequireVerifiedLinuxAbi(0x80);
    private static int O_NONBLOCK => OperatingSystem.IsMacOS() ? 0x4 : RequireVerifiedLinuxAbi(0x800);

    private static int O_NOFOLLOW =>
        OperatingSystem.IsMacOS()
            ? 0x100
            : RuntimeInformation.OSArchitecture switch
            {
                Architecture.X64 => 0x20000,
                Architecture.Arm64 => 0x8000,
                _ => throw new PlatformNotSupportedException(
                    $"O_NOFOLLOW is not verified for architecture {RuntimeInformation.OSArchitecture}; refusing to open private files without it."
                ),
            };

    private static int RequireVerifiedLinuxAbi(int value)
    {
        if (
            !OperatingSystem.IsLinux()
            || RuntimeInformation.OSArchitecture is not (Architecture.X64 or Architecture.Arm64)
        )
        {
            throw new PlatformNotSupportedException(
                $"Linux open(2) flags are not verified for {RuntimeInformation.OSDescription} on {RuntimeInformation.OSArchitecture}."
            );
        }

        return value;
    }

    internal static string AbsolutePath(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        // GetFullPath would erase a symlink immediately before '..', while open(2) follows it.
        if (path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Contains(".."))
        {
            throw new KeySecurityException("Parent traversal is not allowed in private storage paths.");
        }

        return Path.GetFullPath(path);
    }

    /// <summary>
    /// Ensures <paramref name="path"/> exists as a private directory: 0700 on Unix (validated
    /// afterwards), current-user-only protected ACLs on Windows. Only the CLI-owned leaf of an
    /// existing tree is tightened.
    /// </summary>
    public static void EnsurePrivateDirectory(string path)
    {
        path = AbsolutePath(path);
        RejectLink(path);

        if (OperatingSystem.IsWindows())
        {
            EnsureWindowsPrivateDirectory(path);
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            const UnixFileMode ownerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
            // .NET Directory.CreateDirectory(string, UnixFileMode) supplies the mode to mkdir.
            Directory.CreateDirectory(path, ownerOnly);
            File.SetUnixFileMode(path, ownerOnly); // Existing directories and restrictive umasks.
            UnixKeySecurity.ValidatePrivateDirectory(path);
        }
        else
        {
            throw new PlatformNotSupportedException(
                $"Private directories are not supported on {RuntimeInformation.OSDescription}."
            );
        }
    }

    /// <summary>
    /// Ensures <paramref name="path"/> exists as a private state file (F6): rejects a symlinked
    /// leaf, creates it 0600 from the outset when missing (raw <c>open(O_CREAT|O_EXCL|O_NOFOLLOW)</c>
    /// plus <c>fchmod</c> on Unix so a restrictive umask cannot widen it), tightens an existing
    /// file, and validates the result. Permission failures propagate — never ignored.
    /// </summary>
    public static void EnsurePrivateStateFile(string path)
    {
        path = AbsolutePath(path);
        RejectLink(path);

        if (OperatingSystem.IsWindows())
        {
            using FileStream state = OpenWindowsStateFile(path);
            return;
        }

        RequireUnix("Private state files");

        if (!File.Exists(path))
        {
            // SQLite treats a zero-length file as a fresh database, so an empty 0600 file is a
            // valid private starting point.
            using FileStream _ = CreateUnixFileExclusively(path);
        }
        else
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        UnixKeySecurity.ValidatePrivateFile(path);
    }

    /// <summary>
    /// Opens the CLI state lock with the owner-only creation policy (F6): <c>FileShare.None</c>
    /// exclusivity is preserved, an owner-only create mode is applied at creation, permissions are
    /// tightened to 0600 (Unix) / an owner-only ACL (Windows), and permission failures propagate.
    /// </summary>
    public static FileStream OpenLockFile(string path)
    {
        path = AbsolutePath(path);
        RejectLink(path);

        return OperatingSystem.IsWindows() ? OpenWindowsStateFile(path) : OpenUnixLockFile(path);
    }

    [UnsupportedOSPlatform("windows")]
    private static FileStream OpenUnixLockFile(string path)
    {
        RequireUnix("The state lock");

        FileStream stream = new(
            path,
            new FileStreamOptions
            {
                Mode = FileMode.OpenOrCreate,
                Access = FileAccess.ReadWrite,
                Share = FileShare.None,
                // Owner-only from creation (F6); the chmod below defeats any restrictive umask.
                UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
            }
        );

        try
        {
            // chmod is not subject to umask, so this guarantees exactly 0600; failures propagate.
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    [SupportedOSPlatform("windows")]
    private static FileStream OpenWindowsStateFile(string path)
    {
        // .NET FileSystemAclExtensions.Create accepts explicit desired rights and an initial
        // descriptor. OpenOrCreate applies the descriptor only on creation. Keep FileShare.None
        // throughout inspection and any repair; ordinary ReadWrite does not include WRITE_DAC.
        const FileSystemRights rights =
            FileSystemRights.Read | FileSystemRights.Write | FileSystemRights.ChangePermissions;
        FileStream stream = new FileInfo(path).Create(
            FileMode.OpenOrCreate,
            rights,
            FileShare.None,
            4096,
            FileOptions.None,
            CurrentUserOnlyFileSecurity()
        );
        try
        {
            if (!IsWindowsOwnerOnly(stream.GetAccessControl(), path))
            {
                stream.SetAccessControl(CurrentUserOnlyFileSecurity());
                ValidateWindowsOwnerOnly(stream.GetAccessControl(), path);
            }

            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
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
            $"Link rejection is not supported on {RuntimeInformation.OSDescription}."
        );
    }

    /// <summary>
    /// Creates a new file exclusively (fails if it already exists) with owner-only permissions
    /// from the outset: 0600 via raw <c>open(O_CREAT|O_EXCL|O_NOFOLLOW|O_NONBLOCK)</c> plus
    /// <c>fchmod</c> on Unix, <c>FileMode.CreateNew</c> plus a current-user-only
    /// <c>FileSecurity</c> on Windows.
    /// </summary>
    public static FileStream CreatePrivateFileExclusively(string path)
    {
        path = AbsolutePath(path);
        RejectLink(path);

        return OperatingSystem.IsWindows() ? CreateWindowsFileExclusively(path) : CreateUnixFileExclusively(path);
    }

    private static FileStream CreateUnixFileExclusively(string path)
    {
        RequireUnix("Private files");

        int fd = OpenUnix(path, ExclusiveCreateFlagsUnix, ModeOwnerReadWrite);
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
        path = AbsolutePath(path);
        RejectLink(path);

        FileStream stream = OperatingSystem.IsWindows()
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)
            : OpenUnixFileForRead(path);
        try
        {
            // Validate the open object before the caller can consume even one byte. The .NET
            // FileSystemAclExtensions.GetAccessControl(FileStream) overload uses the handle.
            if (OperatingSystem.IsWindows())
            {
                ValidateWindowsOwnerOnly(stream.GetAccessControl(), path);
            }
            else
            {
                UnixKeySecurity.ValidateOpenFileDescriptor(stream.SafeFileHandle.DangerousGetHandle(), path);
            }

            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    private static FileStream OpenUnixFileForRead(string path)
    {
        RequireUnix("Private files");

        int fd = OpenUnix(path, ReadFlagsUnix, mode: 0);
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
                $"{feature} are not supported on {RuntimeInformation.OSDescription}."
            );
        }
    }

    /// <summary>
    /// The production Unix exclusive-creation flag set, exposed for regression coverage of the
    /// open(2) no-follow/exclusive semantics at the syscall layer (tests/Garmin.Tests).
    /// </summary>
    internal static int ExclusiveCreateFlagsUnix => O_WRONLY | O_CREAT | O_EXCL | O_NOFOLLOW | O_NONBLOCK;

    /// <summary>The production Unix read-open flag set (see <see cref="ExclusiveCreateFlagsUnix"/>).</summary>
    internal static int ReadFlagsUnix => O_RDONLY | O_NOFOLLOW | O_NONBLOCK;

    /// <summary>
    /// Test seam: performs the raw <c>open(2)</c> used by the production paths, returning the
    /// fd (or -1 with errno set). Exists so tests can demonstrate O_NOFOLLOW/O_EXCL behavior
    /// without the managed pre-validation layers.
    /// </summary>
    internal static int OpenUnixRawForTests(string path, int flags, int mode) => OpenUnix(path, flags, mode);

    private static int OpenUnix(string path, int flags, int mode)
    {
        // macOS resolves open through libSystem explicitly; "libc" is the glibc/musl name.
        if (OperatingSystem.IsLinux())
        {
            return Open(path, flags, mode);
        }

        return UnixKeySecurity.UsesDarwinArm64Abi(RuntimeInformation.ProcessArchitecture)
            ? OpenMacOsArm64(path, flags, 0, 0, 0, 0, 0, 0, mode)
            : OpenMacOsX64(path, flags, mode);
    }

    private static int FchmodUnix(int fd, int mode)
    {
        return OperatingSystem.IsLinux() ? Fchmod(fd, mode) : FchmodMacOs(fd, mode);
    }

    [SupportedOSPlatform("windows")]
    private static void EnsureWindowsPrivateDirectory(string path)
    {
        DirectoryInfo directory = new(path);
        if (!directory.Exists)
        {
            // FileSystemAclExtensions.Create(DirectoryInfo, DirectorySecurity) sets the ACL at creation.
            directory.Create(CurrentUserOnlyDirectorySecurity());
        }
        else if (!IsWindowsOwnerOnly(directory.GetAccessControl(OwnerAndAccess), path))
        {
            directory.SetAccessControl(CurrentUserOnlyDirectorySecurity());
        }

        ValidateWindowsOwnerOnlyDirectory(path);
    }

    [SupportedOSPlatform("windows")]
    private const AccessControlSections OwnerAndAccess = AccessControlSections.Owner | AccessControlSections.Access;

    [SupportedOSPlatform("windows")]
    internal static void ValidateWindowsOwnerOnlyDirectory(string path)
    {
        ValidateWindowsOwnerOnly(new DirectoryInfo(path).GetAccessControl(OwnerAndAccess), path);
    }

    [SupportedOSPlatform("windows")]
    private static void ValidateWindowsOwnerOnly(FileSystemSecurity security, string path)
    {
        if (!IsWindowsOwnerOnly(security, path))
        {
            throw new KeySecurityException($"'{path}' must have a protected, owner-only ACL.");
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool IsWindowsOwnerOnly(FileSystemSecurity security, string path)
    {
        SecurityIdentifier currentUser = CurrentUserSid();
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        SecurityIdentifier? owner = security.GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
        if (
            !OwnerIsCurrentUserOrOneOfItsGroups(
                currentUser.Value,
                owner?.Value,
                identity.Groups.Select(group => group.Value)
            )
        )
        {
            // Never attempt to repair another user's file or directory. A group owner the user
            // belongs to is acceptable (e.g. BUILTIN\Administrators on GitHub Actions Windows
            // runners): the protected, current-user-only ACL below still restricts access, and
            // only members of the owning group — which include this user — hold owner rights.
            throw new KeySecurityException(
                $"'{path}' is not owned by the current user or one of the groups the user belongs to."
            );
        }

        if (!security.AreAccessRulesProtected)
        {
            return false;
        }

        return security
            .GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .All(rule =>
                rule.AccessControlType != AccessControlType.Allow || currentUser.Equals(rule.IdentityReference)
            );
    }

    [SupportedOSPlatform("windows")]
    private static FileSecurity CurrentUserOnlyFileSecurity()
    {
        FileSecurity security = new();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(
            new FileSystemAccessRule(CurrentUserSid(), FileSystemRights.FullControl, AccessControlType.Allow)
        );
        return security;
    }

    [SupportedOSPlatform("windows")]
    private static DirectorySecurity CurrentUserOnlyDirectorySecurity()
    {
        DirectorySecurity security = new();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(
            new FileSystemAccessRule(CurrentUserSid(), FileSystemRights.FullControl, AccessControlType.Allow)
        );
        return security;
    }

    [SupportedOSPlatform("windows")]
    private static FileStream CreateWindowsFileExclusively(string path)
    {
        // F3: apply the owner-only security descriptor atomically at creation via the
        // FileSystemAcl.Create overload (no create-then-restrict). Review-only on this Linux host.
        return new FileInfo(path).Create(
            FileMode.CreateNew,
            FileSystemRights.Read | FileSystemRights.Write,
            FileShare.None,
            bufferSize: 4096,
            FileOptions.None,
            CurrentUserOnlyFileSecurity()
        );
    }

    [SupportedOSPlatform("windows")]
    private static void RejectWindowsReparsePoints(string path)
    {
        string fullPath = Path.GetFullPath(path);
        string root = Path.GetPathRoot(fullPath)!;
        string current = root;

        foreach (
            string segment in fullPath[root.Length..]
                .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries)
        )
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
                throw new KeySecurityException($"Refusing to use symlinked or reparse path component '{current}'.");
            }
        }
    }

    /// <summary>
    /// Pure SID-membership logic behind the ownership check (no platform-specific calls, so it is
    /// covered on any OS): the owner must be the current user or one of the groups the user belongs
    /// to. Hosts such as GitHub Actions Windows runners create objects owned by BUILTIN\Administrators
    /// rather than the job user; a group owner the user belongs to is acceptable because the caller
    /// still enforces a protected, current-user-only ACL, and only members of the owning group —
    /// which include this user — can exercise owner rights on the object.
    /// </summary>
    internal static bool OwnerIsCurrentUserOrOneOfItsGroups(
        string currentUserSid,
        string? ownerSid,
        IEnumerable<string> groupSids
    )
    {
        if (ownerSid is null)
        {
            return false;
        }

        if (string.Equals(currentUserSid, ownerSid, StringComparison.Ordinal))
        {
            return true;
        }

        foreach (string groupSid in groupSids)
        {
            if (string.Equals(groupSid, ownerSid, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    [SupportedOSPlatform("windows")]
    private static SecurityIdentifier CurrentUserSid()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        return identity.User ?? throw new KeySecurityException("Cannot determine the current Windows user.");
    }

    private static IOException PInvokeFailed(string path, string operation)
    {
        int errno = Marshal.GetLastPInvokeError();
        return new IOException($"{operation}('{path}') failed with errno {errno}.");
    }

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    private static extern int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, int mode);

    [DllImport("libSystem.dylib", EntryPoint = "open", SetLastError = true)]
    private static extern int OpenMacOsX64([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, int mode);

    // XNU fcntl.h:734 declares open(path, flags, ...). Apple's ARM64 ABI passes variadic
    // arguments in 8-byte stack slots, not in w2 as a fixed third argument would. Occupy
    // x2-x7 so the fixed P/Invoke puts mode at [sp] (verified with LLVM's arm64-apple target).
    [DllImport("libSystem.dylib", EntryPoint = "open", SetLastError = true)]
    private static extern int OpenMacOsArm64(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        int flags,
        int x2,
        int x3,
        int x4,
        int x5,
        int x6,
        int x7,
        long mode
    );

    [DllImport("libc", EntryPoint = "fchmod", SetLastError = true)]
    private static extern int Fchmod(int fd, int mode);

    [DllImport("libSystem.dylib", EntryPoint = "fchmod", SetLastError = true)]
    private static extern int FchmodMacOs(int fd, int mode);
}
