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

    private static int O_NOFOLLOW => OperatingSystem.IsMacOS()
        ? 0x100
        : RuntimeInformation.OSArchitecture switch
        {
            Architecture.X64 => 0x20000,
            Architecture.Arm64 => 0x8000,
            _ => throw new PlatformNotSupportedException(
                $"O_NOFOLLOW is not verified for architecture {RuntimeInformation.OSArchitecture}; refusing to open private files without it."),
        };

    private static int RequireVerifiedLinuxAbi(int value)
    {
        if (!OperatingSystem.IsLinux() || RuntimeInformation.OSArchitecture is not (Architecture.X64 or Architecture.Arm64))
        {
            throw new PlatformNotSupportedException(
                $"Linux open(2) flags are not verified for {RuntimeInformation.OSDescription} on {RuntimeInformation.OSArchitecture}.");
        }

        return value;
    }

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
            EnsureWindowsPrivateDirectory(path);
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
    /// Ensures <paramref name="path"/> exists as a private state file (F6): rejects a symlinked
    /// leaf, creates it 0600 from the outset when missing (raw <c>open(O_CREAT|O_EXCL|O_NOFOLLOW)</c>
    /// plus <c>fchmod</c> on Unix so a restrictive umask cannot widen it), tightens an existing
    /// file, and validates the result. Permission failures propagate — never ignored.
    /// </summary>
    public static void EnsurePrivateStateFile(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        RejectLink(path);

        if (OperatingSystem.IsWindows())
        {
            EnsureWindowsStateFile(path);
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
        ArgumentException.ThrowIfNullOrEmpty(path);
        RejectLink(path);

        return OperatingSystem.IsWindows()
            ? OpenWindowsLockFile(path)
            : OpenUnixLockFile(path);
    }

    [UnsupportedOSPlatform("windows")]
    private static FileStream OpenUnixLockFile(string path)
    {
        RequireUnix("The state lock");

        FileStream stream = new(path, new FileStreamOptions
        {
            Mode = FileMode.OpenOrCreate,
            Access = FileAccess.ReadWrite,
            Share = FileShare.None,
            // Owner-only from creation (F6); the chmod below defeats any restrictive umask.
            UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
        });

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
    private static FileStream OpenWindowsLockFile(string path)
    {
        // F3/F6: owner-only ACL applied at creation for a new lock; an existing lock is tightened.
        // Failures propagate (never ignored). Review-only on this Linux host.
        FileInfo fileInfo = new(path);
        FileSecurity security = CurrentUserOnlyFileSecurity();
        return fileInfo.Exists
            ? TightenExistingWindowsLockFile(fileInfo, security)
            : fileInfo.Create(FileMode.CreateNew, FileSystemRights.Read | FileSystemRights.Write, FileShare.None, 4096, FileOptions.None, security);
    }

    [SupportedOSPlatform("windows")]
    private static FileStream TightenExistingWindowsLockFile(FileInfo fileInfo, FileSecurity security)
    {
        FileStream stream = new(fileInfo.FullName, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        try
        {
            stream.SetAccessControl(security);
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
    private static void EnsureWindowsPrivateDirectory(string path)
    {
        // F3: a new CLI-owned directory is created with an owner-only ACL from the outset (no
        // create-then-restrict). An existing directory is tightened. Failures propagate (F6).
        // Review-only on this Linux host.
        DirectoryInfo directory = new(path);
        DirectorySecurity security = CurrentUserOnlyDirectorySecurity();
        if (!directory.Exists)
        {
            directory.Create(security);
        }
        else
        {
            directory.SetAccessControl(security);
        }

        ValidateWindowsOwnerOnlyDirectory(path);
    }

    /// <summary>
    /// Validates a CLI private directory on Windows (F3/F4): a protected ACL owned by the current
    /// user with no Allow grants to any other principal. Throws <see cref="KeySecurityException"/>
    /// on violation. Review-only on this Linux host.
    /// </summary>
    [SupportedOSPlatform("windows")]
    internal static void ValidateWindowsOwnerOnlyDirectory(string path)
    {
        DirectorySecurity security = new DirectoryInfo(path).GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access);
        SecurityIdentifier currentUser = CurrentUserSid();

        if (!security.AreAccessRulesProtected)
        {
            throw new KeySecurityException(
                $"Directory '{path}' has inherited access rules; expected an owner-only protected ACL.");
        }

        if (security.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || !owner.Equals(currentUser))
        {
            throw new KeySecurityException($"Directory '{path}' is not owned by the current user.");
        }

        string target = $"Directory '{path}'";
        foreach (AuthorizationRule rule in security.GetAccessRules(includeExplicit: true, includeInherited: false, typeof(SecurityIdentifier)))
        {
            ValidateWindowsAccessRule(rule, target, currentUser);
        }
    }

    /// <summary>
    /// Validates a CLI private file on Windows (F3/F4) under the owner-only policy. Review-only on
    /// this Linux host.
    /// </summary>
    [SupportedOSPlatform("windows")]
    internal static void ValidateWindowsOwnerOnlyFile(string path, string description)
    {
        FileSecurity security = new FileInfo(path).GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access);
        SecurityIdentifier currentUser = CurrentUserSid();

        if (!security.AreAccessRulesProtected)
        {
            throw new KeySecurityException(
                $"{description} '{path}' has inherited access rules; expected an owner-only protected ACL.");
        }

        if (security.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || !owner.Equals(currentUser))
        {
            throw new KeySecurityException($"{description} '{path}' is not owned by the current user.");
        }

        string target = $"{description} '{path}'";
        foreach (AuthorizationRule rule in security.GetAccessRules(includeExplicit: true, includeInherited: false, typeof(SecurityIdentifier)))
        {
            ValidateWindowsAccessRule(rule, target, currentUser);
        }
    }

    [SupportedOSPlatform("windows")]
    private static void ValidateWindowsAccessRule(AuthorizationRule rule, string target, SecurityIdentifier currentUser)
    {
        if (rule is not AccessRule accessRule)
        {
            throw new KeySecurityException($"{target} has an unexpected access rule type ('{rule.GetType().Name}').");
        }

        if (accessRule.AccessControlType != AccessControlType.Allow)
        {
            return; // Deny and audit rules are not grants; only Allow rules can leak access.
        }

        if (accessRule.IdentityReference is SecurityIdentifier ruleSid && ruleSid.Equals(currentUser))
        {
            return; // The owner's own entry is expected in an owner-only ACL.
        }

        throw new KeySecurityException(
            $"{target} grants access to another principal ('{accessRule.IdentityReference}'); expected an owner-only ACL.");
    }

    [SupportedOSPlatform("windows")]
    private static FileSecurity CurrentUserOnlyFileSecurity()
    {
        FileSecurity security = new();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(
            CurrentUserSid(),
            FileSystemRights.FullControl,
            AccessControlType.Allow));
        return security;
    }

    [SupportedOSPlatform("windows")]
    private static DirectorySecurity CurrentUserOnlyDirectorySecurity()
    {
        DirectorySecurity security = new();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(
            CurrentUserSid(),
            FileSystemRights.FullControl,
            AccessControlType.Allow));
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
            CurrentUserOnlyFileSecurity());
    }

    [SupportedOSPlatform("windows")]
    private static void EnsureWindowsStateFile(string path)
    {
        // F3/F6: owner-only ACL applied at creation for a new state file; an existing file is
        // tightened. Failures propagate (never ignored). Review-only on this Linux host.
        FileInfo fileInfo = new(path);
        FileSecurity security = CurrentUserOnlyFileSecurity();
        if (!fileInfo.Exists)
        {
            using (fileInfo.Create(FileMode.CreateNew, FileSystemRights.Read | FileSystemRights.Write, FileShare.None, 4096, FileOptions.None, security))
            {
            }
        }
        else
        {
            using FileStream stream = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            stream.SetAccessControl(security);
        }

        ValidateWindowsOwnerOnlyFile(path, "Private file");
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
