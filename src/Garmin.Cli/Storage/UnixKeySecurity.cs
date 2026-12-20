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

    private const uint STATX_MODE = 0x2;
    private const uint STATX_NLINK = 0x4;
    private const uint STATX_UID = 0x8;
    private const uint STATX_REQUESTED = STATX_MODE | STATX_NLINK | STATX_UID;

    /// <summary>
    /// Validates a key file per D011: regular file, exact mode 0100600, owner == effective UID,
    /// link count == 1, and no symlinked path component (including the file itself).
    /// </summary>
    public static void ValidateKeyFile(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        RejectAncestorLinks(path);
        FileStat stat = Stat(path);
        uint effectiveUid = GetEffectiveUserId();

        if ((stat.Mode & S_IFMT) != S_IFREG)
        {
            throw new KeySecurityException($"Key file '{path}' is not a regular file.");
        }

        if (stat.Mode != KeyFileMode)
        {
            throw new KeySecurityException(
                $"Key file '{path}' has mode {Convert.ToString(stat.Mode, 8)}; expected 0600 (owner read/write only).");
        }

        if (stat.Uid != effectiveUid)
        {
            throw new KeySecurityException(
                $"Key file '{path}' is owned by uid {stat.Uid}; expected effective uid {effectiveUid}.");
        }

        if (stat.Nlink != 1)
        {
            throw new KeySecurityException(
                $"Key file '{path}' has link count {stat.Nlink}; expected 1 (hard links are not allowed).");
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
                $"Directory '{path}' has mode {Convert.ToString(stat.Mode, 8)}; expected 0700 (owner-only).");
        }

        if (stat.Uid != effectiveUid)
        {
            throw new KeySecurityException(
                $"Directory '{path}' is owned by uid {stat.Uid}; expected effective uid {effectiveUid}.");
        }
    }

    /// <summary>
    /// Rejects any symlinked path component from the root down (including the final component
    /// when it exists). Missing trailing components end the walk.
    /// </summary>
    public static void RejectAncestorLinks(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        string fullPath = Path.GetFullPath(path);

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

        return OperatingSystem.IsLinux()
            ? TryStatLinux(path, noFollow, out stat)
            : TryStatMacOs(path, out stat);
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

        // macOS: lstat never follows symlinks, so noFollow is implicit. Only reachable on macOS
        // (review-only on this Linux host).
        DarwinStat macBuffer = default;
        if (Lstat(path, ref macBuffer) != 0)
        {
            return false;
        }

        stat = new FileStat(macBuffer.StMode, macBuffer.StUid, macBuffer.StNlink);
        return true;
    }

    private static IEnumerable<string> EnumerateComponents(string fullPath)
    {
        string root = Path.GetPathRoot(fullPath)!;
        yield return root;

        string current = root;
        foreach (string segment in fullPath[root.Length..]
                     .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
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
        // Field order/offsets verified empirically against stat(1) on Linux x86_64
        // (glibc struct statx): mask@0, blksize@8, attributes@12, nlink@16, uid@20,
        // gid@24, mode@28. Size = 256 covers the full kernel struct so the call can never
        // write past the buffer.
        public ulong StxMask;
        public uint StxBlksize;
        public uint StxAttributes;
        public uint StxNlink;
        public uint StxUid;
        public uint StxGid;
        public ushort StxMode;
        public ushort Spare0;
    }

    [StructLayout(LayoutKind.Sequential, Size = 256)]
    private struct DarwinStat
    {
        // Leading fields of the macOS struct stat (offsets: dev@0, ino@8, mode@16,
        // nlink@18, uid@20, gid@24). Size = 256 covers the full struct so the call can
        // never write past the buffer. Only reachable on macOS (review-only on this host).
        public long StDev;
        public ulong StIno;
        public ushort StMode;
        public ushort StNlink;
        public uint StUid;
        public uint StGid;
    }

    [DllImport("libc", EntryPoint = "statx", SetLastError = true)]
    private static extern int Statx(int dirfd, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, uint mask, ref StatxBuffer buffer);

    [DllImport("libc", EntryPoint = "lstat", SetLastError = true)]
    private static extern int Lstat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, ref DarwinStat buffer);

    [DllImport("libc", EntryPoint = "geteuid", SetLastError = true)]
    private static extern uint GetEuid();

    [DllImport("libSystem.dylib", EntryPoint = "geteuid")]
    private static extern uint GetEuidMacOs();
}
