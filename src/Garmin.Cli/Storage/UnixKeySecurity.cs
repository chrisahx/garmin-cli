using System.Runtime.InteropServices;

namespace Garmin.Cli.Storage;

/// <summary>
/// Unix hardening validation for CLI-owned key files and private directories (D011):
/// owner == effective UID, exact mode bits (key file <c>0100600</c>, private directory
/// <c>040700</c>), regular-file type, link count == 1, and rejection of symlinked path
/// components. Uses <c>statx</c> on Linux and <c>lstat</c> on macOS. Windows validates ACLs
/// instead (see <c>FileTokenKey</c>); this class is never called there.
/// </summary>
internal static class UnixKeySecurity
{
    // XNU stat.h:563-567 uses __DARWIN_INODE64. cdefs.h:757-771,885-890,927 expands it
    // to the unsuffixed symbol on arm64 and $INODE64 on x64 (including Rosetta processes).
    internal static bool UsesDarwinArm64Abi(Architecture process) =>
        process switch
        {
            Architecture.Arm64 => true,
            Architecture.X64 => false,
            _ => throw new PlatformNotSupportedException($"Unsupported Darwin ABI: {process}."),
        };

    // st_mode type bits and the exact D011-required mode values (type bits + permission bits).
    private const ushort S_IFMT = 0xF000;
    private const ushort S_IFDIR = 0x4000;
    private const ushort S_IFLNK = 0xA000;
    private const ushort S_IFREG = 0x8000;
    private const ushort KeyFileMode = (ushort)(S_IFREG | 0x180); // 0100600
    private const ushort PrivateDirectoryMode = (ushort)(S_IFDIR | 0x1C0); // 040700

    // errno values (same on Linux and macOS).
    private const int ENOENT = 2;

    private const int AT_FDCWD = -100;
    private const int AT_SYMLINK_NOFOLLOW = 0x100;

    // statx request mask (per /usr/include/linux/stat.h): STATX_TYPE 0x1, STATX_MODE 0x2,
    // STATX_NLINK 0x4, STATX_UID 0x8. Requesting and verifying STATX_TYPE (F2) ensures the
    // kernel actually returned the file-type bits checked below.
    private const uint STATX_TYPE = 0x1;
    private const uint STATX_MODE = 0x2;
    private const uint STATX_NLINK = 0x4;
    private const uint STATX_UID = 0x8;
    private const uint STATX_REQUESTED = STATX_TYPE | STATX_MODE | STATX_NLINK | STATX_UID;

    /// <summary>
    /// Validates a key file per D011: regular file, exact mode 0100600, owner == effective UID,
    /// link count == 1, and no symlinked path component (including the file itself).
    /// </summary>
    public static void ValidateKeyFile(string path)
    {
        ValidatePrivateFileCore(path, "Key file");
    }

    /// <summary>
    /// Validates a CLI private state file (e.g. <c>garmin.db</c>) under the same D011 policy as a
    /// key file: regular file, exact mode 0600, owner == effective UID, link count == 1, and no
    /// symlinked path component.
    /// </summary>
    public static void ValidatePrivateFile(string path)
    {
        ValidatePrivateFileCore(path, "Private file");
    }

    /// <summary>
    /// Validates the file behind an already-opened descriptor (F4), binding the D011 checks to the
    /// inode actually opened rather than the path: on Linux <c>statx</c> through the kernel's
    /// <c>/proc/self/fd</c> link stats the open file; on macOS <c>fstat</c> does. This
    /// closes the validate-then-open TOCTOU window a path-based check leaves.
    /// </summary>
    public static void ValidateOpenFileDescriptor(IntPtr fileDescriptor, string path)
    {
        FileStat stat = OperatingSystem.IsLinux()
            ? StatLinuxProcFd(fileDescriptor, path)
            : FstatMacOs(fileDescriptor, path);

        CheckPrivateFileAttributes(stat, path, "Key file");
    }

    private static void ValidatePrivateFileCore(string path, string description)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        RejectAncestorLinks(path);
        CheckPrivateFileAttributes(Stat(path), path, description);
    }

    private static void CheckPrivateFileAttributes(FileStat stat, string path, string description)
    {
        uint effectiveUid = GetEffectiveUserId();

        if ((stat.Mode & S_IFMT) != S_IFREG)
        {
            throw new KeySecurityException($"{description} '{path}' is not a regular file.");
        }

        if (stat.Mode != KeyFileMode)
        {
            throw new KeySecurityException(
                $"{description} '{path}' has mode {Convert.ToString(stat.Mode, 8)}; expected 0600 (owner read/write only)."
            );
        }

        if (stat.Uid != effectiveUid)
        {
            throw new KeySecurityException(
                $"{description} '{path}' is owned by uid {stat.Uid}; expected effective uid {effectiveUid}."
            );
        }

        if (stat.Nlink != 1)
        {
            throw new KeySecurityException(
                $"{description} '{path}' has link count {stat.Nlink}; expected 1 (hard links are not allowed)."
            );
        }
    }

    /// <summary>
    /// Validates a CLI private directory per D011: directory, exact mode 040700, owner ==
    /// effective UID, and no symlinked path component. Link count is not constrained for
    /// directories (a directory's nlink grows with its subdirectories).
    /// </summary>
    public static void ValidatePrivateDirectory(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        RejectAncestorLinks(path);
        FileStat stat = Stat(path);
        uint effectiveUid = GetEffectiveUserId();

        if ((stat.Mode & S_IFMT) != S_IFDIR)
        {
            throw new KeySecurityException($"'{path}' is not a directory.");
        }

        if (stat.Mode != PrivateDirectoryMode)
        {
            throw new KeySecurityException(
                $"Directory '{path}' has mode {Convert.ToString(stat.Mode, 8)}; expected 0700 (owner-only)."
            );
        }

        if (stat.Uid != effectiveUid)
        {
            throw new KeySecurityException(
                $"Directory '{path}' is owned by uid {stat.Uid}; expected effective uid {effectiveUid}."
            );
        }
    }

    /// <summary>
    /// Rejects any symlinked path component from the root down (including the final component
    /// when it exists). Missing trailing components end the walk.
    /// </summary>
    public static void RejectAncestorLinks(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        string fullPath = PrivateFiles.AbsolutePath(path);

        foreach (string component in EnumerateComponents(fullPath))
        {
            if (TryStat(component, noFollow: true, out FileStat stat))
            {
                if ((stat.Mode & S_IFMT) == S_IFLNK)
                {
                    throw new KeySecurityException($"Refusing to use symlinked path component '{component}'.");
                }

                continue;
            }

            if (Marshal.GetLastPInvokeError() == ENOENT)
            {
                break; // The component does not exist; deeper components cannot exist either.
            }

            throw StatFailedException(component);
        }
    }

    private static FileStat Stat(string path)
    {
        if (!TryStat(path, noFollow: false, out FileStat stat))
        {
            throw StatFailedException(path);
        }

        return stat;
    }

    private static bool TryStat(string path, bool noFollow, out FileStat stat)
    {
        stat = default;

        return OperatingSystem.IsLinux() ? TryStatLinux(path, noFollow, out stat) : TryStatMacOs(path, out stat);
    }

    private static bool TryStatLinux(string path, bool noFollow, out FileStat stat)
    {
        stat = default;
        StatxBuffer buffer = default;
        int flags = noFollow ? AT_SYMLINK_NOFOLLOW : 0;
        if (Statx(AT_FDCWD, path, flags, STATX_REQUESTED, ref buffer) != 0)
        {
            return false;
        }

        if ((buffer.StxMask & STATX_REQUESTED) != STATX_REQUESTED)
        {
            throw new KeySecurityException($"statx did not return all requested fields for '{path}'.");
        }

        stat = new FileStat(buffer.StxMode, buffer.StxUid, buffer.StxNlink);
        return true;
    }

    private static bool TryStatMacOs(string path, out FileStat stat)
    {
        stat = default;

        DarwinStat64 macBuffer = default;
        int result = UsesDarwinArm64Abi(RuntimeInformation.ProcessArchitecture)
            ? LstatArm64(path, ref macBuffer)
            : LstatX64(path, ref macBuffer);
        if (result != 0)
        {
            return false;
        }

        stat = new FileStat(macBuffer.StMode, macBuffer.StUid, macBuffer.StNlink);
        return true;
    }

    private static FileStat StatLinuxProcFd(IntPtr fileDescriptor, string path)
    {
        // /proc/self/fd/<n> is a symlink to the open file; statx with flags=0 follows it and
        // stats the inode behind the descriptor — the file actually opened (F4).
        string procPath = $"/proc/self/fd/{fileDescriptor.ToInt32()}";
        StatxBuffer buffer = default;
        if (Statx(AT_FDCWD, procPath, flags: 0, STATX_REQUESTED, ref buffer) != 0)
        {
            throw StatFailedException(path);
        }

        if ((buffer.StxMask & STATX_REQUESTED) != STATX_REQUESTED)
        {
            throw new KeySecurityException($"statx did not return all requested fields for '{path}'.");
        }

        return new FileStat(buffer.StxMode, buffer.StxUid, buffer.StxNlink);
    }

    private static FileStat FstatMacOs(IntPtr fileDescriptor, string path)
    {
        DarwinStat64 buffer = default;
        int result = UsesDarwinArm64Abi(RuntimeInformation.ProcessArchitecture)
            ? FstatArm64(fileDescriptor.ToInt32(), ref buffer)
            : FstatX64(fileDescriptor.ToInt32(), ref buffer);
        if (result != 0)
        {
            throw StatFailedException(path);
        }

        return new FileStat(buffer.StMode, buffer.StUid, buffer.StNlink);
    }

    private static IEnumerable<string> EnumerateComponents(string fullPath)
    {
        string root = Path.GetPathRoot(fullPath)!;
        yield return root;

        string current = root;
        foreach (
            string segment in fullPath[root.Length..]
                .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries)
        )
        {
            current = Path.Combine(current, segment);
            yield return current;
        }
    }

    private static uint GetEffectiveUserId()
    {
        // macOS resolves geteuid through libSystem explicitly; "libc" is the glibc/musl name.
        return OperatingSystem.IsLinux() ? GetEuid() : GetEuidMacOs();
    }

    private static KeySecurityException StatFailedException(string path)
    {
        int errno = Marshal.GetLastPInvokeError();
        return new KeySecurityException($"Cannot stat '{path}' (errno {errno}).");
    }

    private readonly record struct FileStat(ushort Mode, uint Uid, uint Nlink);

    [StructLayout(LayoutKind.Sequential, Size = 256)]
    private struct StatxBuffer
    {
        // Field order/offsets per /usr/include/linux/stat.h (struct statx): stx_mask u32@0,
        // stx_blksize u32@4, stx_attributes u64@8, stx_nlink u32@16, stx_uid u32@20,
        // stx_gid u32@24, stx_mode u16@28. Verified on the x86_64 test host. Size = 256 covers
        // the full kernel struct so the call can never write past the buffer.
        public uint StxMask;
        public uint StxBlksize;
        public ulong StxAttributes;
        public uint StxNlink;
        public uint StxUid;
        public uint StxGid;
        public ushort StxMode;
        public ushort Spare0;
    }

    [StructLayout(LayoutKind.Sequential, Size = 256)]
    private struct DarwinStat64
    {
        // __DARWIN_STRUCT_STAT64 (XNU bsd/sys/stat.h), the struct lstat/fstat
        // fill when __DARWIN_64_BIT_INO_T is set. Field widths per XNU bsd/sys/_types.h:
        // dev_t st_dev@0 (__int32_t), mode_t st_mode@4 (__uint16_t), nlink_t st_nlink@6
        // (__uint16_t), __darwin_ino64_t st_ino@8 (__uint64_t), uid_t st_uid@16 (__uint32_t),
        // gid_t st_gid@20 (__uint32_t). Size = 256 covers the full struct so the call can never
        // write past the buffer. Only reachable on macOS (review-only on this host).
        public int StDev;
        public ushort StMode;
        public ushort StNlink;
        public ulong StIno;
        public uint StUid;
        public uint StGid;
    }

    [DllImport("libc", EntryPoint = "statx", SetLastError = true)]
    private static extern int Statx(
        int dirfd,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        int flags,
        uint mask,
        ref StatxBuffer buffer
    );

    // macOS resolves lstat/fstat through libSystem explicitly ("libc" is the glibc/musl name).
    [DllImport("libSystem.dylib", EntryPoint = "lstat", SetLastError = true)]
    private static extern int LstatArm64([MarshalAs(UnmanagedType.LPUTF8Str)] string path, ref DarwinStat64 buffer);

    [DllImport("libSystem.dylib", EntryPoint = "fstat", SetLastError = true)]
    private static extern int FstatArm64(int fileDescriptor, ref DarwinStat64 buffer);

    [DllImport("libSystem.dylib", EntryPoint = "lstat$INODE64", SetLastError = true)]
    private static extern int LstatX64([MarshalAs(UnmanagedType.LPUTF8Str)] string path, ref DarwinStat64 buffer);

    [DllImport("libSystem.dylib", EntryPoint = "fstat$INODE64", SetLastError = true)]
    private static extern int FstatX64(int fileDescriptor, ref DarwinStat64 buffer);

    [DllImport("libc", EntryPoint = "geteuid", SetLastError = true)]
    private static extern uint GetEuid();

    [DllImport("libSystem.dylib", EntryPoint = "geteuid")]
    private static extern uint GetEuidMacOs();
}
