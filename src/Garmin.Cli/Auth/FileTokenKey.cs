using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Garmin.Cli.Storage;

namespace Garmin.Cli.Auth;

/// <summary>
/// File-backed encryption keys (D011): CLI-generated private key files kept outside the data
/// directory, under the configuration tree at
/// <c>&lt;config-root&gt;/garmin-cli/keys/&lt;store-id&gt;.key</c>. The store-id is the
/// lowercase-hex SHA-256 of the canonicalized (symlink-resolved, case-normalized on Windows)
/// database path, so separate data stores never share or delete each other's keys.
/// Hardening: directories 0700, key file 0600, exclusive creation with flush, symlink/hard-link
/// rejection and owner/mode/link-count validation on Unix; current-user-only protected ACLs on
/// Windows. Linux/macOS/Windows only.
/// </summary>
internal sealed class FileTokenKey
{
    internal const int KeySizeInBytes = 32;

    private const string AppDirectoryName = "garmin-cli";
    private const string KeysDirectoryName = "keys";
    private const string KeyFileExtension = ".key";
    private const int SymlinkResolutionLimit = 64;

    private readonly string _keyFilePath;
    private readonly string _storeId;

    public FileTokenKey(string databasePath)
        : this(databasePath, ResolveConfigRoot())
    {
    }

    internal FileTokenKey(string databasePath, string configRoot)
    {
        ArgumentException.ThrowIfNullOrEmpty(databasePath);
        ArgumentException.ThrowIfNullOrEmpty(configRoot);
        _storeId = ComputeStoreId(databasePath);
        _keyFilePath = Path.Combine(
            configRoot,
            AppDirectoryName,
            KeysDirectoryName,
            _storeId + KeyFileExtension);
    }

    /// <summary>Absolute path of the key file for this database.</summary>
    public string KeyFilePath => _keyFilePath;

    /// <summary>
    /// The store-id: lowercase-hex SHA-256 of the canonicalized database path (D011). Used for the
    /// key file name and, per D020, as the suffix of this store's native key entry.
    /// </summary>
    public string StoreId => _storeId;

    /// <summary>
    /// The store-id: lowercase-hex SHA-256 of the canonicalized database path (D011).
    /// </summary>
    public static string ComputeStoreId(string databasePath)
    {
        ArgumentException.ThrowIfNullOrEmpty(databasePath);
        string canonical = Canonicalize(databasePath);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    /// <summary>
    /// Loads and validates the existing key file, or returns null when none exists. Throws
    /// <see cref="KeySecurityException"/> when the file exists but violates the D011 policy.
    /// </summary>
    public byte[]? TryLoad()
    {
        if (!File.Exists(_keyFilePath))
        {
            return null;
        }

        // F4: the keys/ directory is re-validated on EVERY load — a valid 0600 key inside a
        // world-writable directory is not safe to trust. ReadKey then binds the file validation to
        // the inode actually opened (no-follow open), closing the validate-then-open TOCTOU window.
        ValidateKeysDirectories();
        return ReadKey();
    }

    /// <summary>
    /// Generates a new 32-byte key and writes it to a newly created, hardened key file. Fails
    /// when the key file already exists (exclusive creation — orphans are never clobbered).
    /// The caller owns the returned key and should zeroize it after use.
    /// </summary>
    public byte[] CreateNew()
    {
        byte[] key = RandomNumberGenerator.GetBytes(KeySizeInBytes);
        try
        {
            EnsureKeysDirectory();
            WriteKeyFile(key);
            Validate();
            return key;
        }
        catch
        {
            CryptographicOperations.ZeroMemory(key);
            throw;
        }
    }

    /// <summary>
    /// Deletes the key file on logout (Native/File providers). Idempotent: logout retries must
    /// not fail on an already-deleted key. External keys never reach this method (D011).
    /// </summary>
    public void Delete()
    {
        // F4: consistent with load — reject redirected ancestors and validate the keys directory
        // before deleting, so a symlinked config root cannot make logout delete a different store's
        // key. Idempotent: an already-absent key is a no-op once the path is unredirected.
        PrivateFiles.RejectLink(_keyFilePath);
        if (!File.Exists(_keyFilePath))
        {
            return;
        }

        ValidateKeysDirectories();
        File.Delete(_keyFilePath);
    }

    private static string ResolveConfigRoot()
    {
        if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS())
        {
            // %APPDATA% on Windows; ~/Library/Application Support on macOS.
            return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        }

        if (OperatingSystem.IsLinux())
        {
            return ResolveLinuxConfigRoot();
        }

        throw new PlatformNotSupportedException(
            $"File-backed keys are not supported on {RuntimeInformation.OSDescription}.");
    }

    private static string ResolveLinuxConfigRoot()
    {
        // XDG_CONFIG_HOME is honored only when absolute (D012).
        string? xdgConfigHome = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        if (!string.IsNullOrEmpty(xdgConfigHome) && Path.IsPathRooted(xdgConfigHome))
        {
            return xdgConfigHome;
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".config");
    }

    private void EnsureKeysDirectory()
    {
        string keysDirectory = Path.GetDirectoryName(_keyFilePath)!;
        string appDirectory = Path.GetDirectoryName(keysDirectory)!;
        PrivateFiles.EnsurePrivateDirectory(appDirectory);
        PrivateFiles.EnsurePrivateDirectory(keysDirectory);
    }

    private void ValidateKeysDirectories()
    {
        string keysDirectory = Path.GetDirectoryName(_keyFilePath)!;
        string appDirectory = Path.GetDirectoryName(keysDirectory)!;

        if (OperatingSystem.IsWindows())
        {
            PrivateFiles.ValidateWindowsOwnerOnlyDirectory(appDirectory);
            PrivateFiles.ValidateWindowsOwnerOnlyDirectory(keysDirectory);
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            UnixKeySecurity.ValidatePrivateDirectory(appDirectory);
            UnixKeySecurity.ValidatePrivateDirectory(keysDirectory);
        }
        else
        {
            throw new PlatformNotSupportedException(
                $"File-backed keys are not supported on {RuntimeInformation.OSDescription}.");
        }
    }

    private void WriteKeyFile(byte[] key)
    {
        // PrivateFiles.CreatePrivateFileExclusively: open(O_WRONLY|O_CREAT|O_EXCL|O_NOFOLLOW|O_NONBLOCK, 0600)
        // plus fchmod on Unix; FileMode.CreateNew plus an owner-only FileSecurity on Windows.
        using FileStream stream = PrivateFiles.CreatePrivateFileExclusively(_keyFilePath);
        stream.Write(key);
        stream.Flush();
        stream.Flush(true); // Flush to disk before use (D011).
    }

    private byte[] ReadKey()
    {
        // OpenPrivateFileForRead: O_NOFOLLOW|O_NONBLOCK on Unix (a planted link or FIFO cannot
        // hang or redirect the CLI); a managed read-only open on Windows.
        using FileStream stream = PrivateFiles.OpenPrivateFileForRead(_keyFilePath);

        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            // F4: bind validation to the inode actually opened, not just the path.
            UnixKeySecurity.ValidateOpenFileDescriptor(stream.SafeFileHandle.DangerousGetHandle(), _keyFilePath);
        }

        byte[] key = new byte[KeySizeInBytes];
        try
        {
            stream.ReadExactly(key);
            return key;
        }
        catch (EndOfStreamException exception)
        {
            // F8: a partially-populated key buffer must never escape; zeroize it before surfacing.
            CryptographicOperations.ZeroMemory(key);
            throw new InvalidDataException(
                $"Key file '{_keyFilePath}' is truncated; expected {KeySizeInBytes} bytes.",
                exception);
        }
        catch
        {
            CryptographicOperations.ZeroMemory(key);
            throw;
        }
    }

    private void Validate()
    {
        if (OperatingSystem.IsWindows())
        {
            ValidateWindowsKeyFile();
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            UnixKeySecurity.ValidateKeyFile(_keyFilePath);
        }
        else
        {
            throw new PlatformNotSupportedException(
                $"File-backed keys are not supported on {RuntimeInformation.OSDescription}.");
        }
    }

    [SupportedOSPlatform("windows")]
    private void ValidateWindowsKeyFile()
    {
        // F3: validate with the Owner|Access sections (not All) via the shared owner-only validator.
        PrivateFiles.ValidateWindowsOwnerOnlyFile(_keyFilePath, "Key file");
    }

    private static string Canonicalize(string path)
    {
        string fullPath = Path.GetFullPath(path);

        // F3: resolve symlinked components on every platform (the store-id must not change when a
        // path reaches the same file through a link), then case-normalize on Windows (D011).
        string resolved = ResolveSymlinkedComponents(fullPath, depth: 0);
        return OperatingSystem.IsWindows() ? resolved.ToLowerInvariant() : resolved;
    }

    private static string ResolveSymlinkedComponents(string fullPath, int depth)
    {
        if (depth > SymlinkResolutionLimit)
        {
            throw new IOException($"Symlink resolution for '{fullPath}' did not converge.");
        }

        // Resolve components from the root. LinkTarget is lstat-based (returns the target only
        // when the component itself is a link) and verified on the test host.
        string root = Path.GetPathRoot(fullPath)!;
        string[] segments = fullPath[root.Length..]
            .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        string resolved = root;

        for (int index = 0; index < segments.Length; index++)
        {
            string candidate = Path.Combine(resolved, segments[index]);
            string? target = GetLinkTarget(candidate);
            if (target == null)
            {
                resolved = candidate;
                continue;
            }

            // The link replaces this component; resolve its target (absolute, or relative to the
            // link's directory) together with the unprocessed segments. Path.Combine with an empty
            // remainder yields a trailing separator, which GetFullPath normalizes away. The target
            // may itself be a link, so re-enter this resolution with a depth guard.
            string targetPath = Path.IsPathRooted(target) ? target : Path.Combine(resolved, target);
            string remainder = string.Join(Path.DirectorySeparatorChar.ToString(), segments[(index + 1)..]);
            return ResolveSymlinkedComponents(
                Path.GetFullPath(Path.Combine(targetPath, remainder)),
                depth + 1);
        }

        return Path.GetFullPath(resolved);
    }

    private static string? GetLinkTarget(string path)
    {
        FileAttributes attributes;
        try
        {
            attributes = File.GetAttributes(path);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return null; // The component does not exist; it cannot be a link.
        }

        if ((attributes & FileAttributes.ReparsePoint) == 0)
        {
            return null;
        }

        return (attributes & FileAttributes.Directory) != 0
            ? new DirectoryInfo(path).LinkTarget
            : new FileInfo(path).LinkTarget;
    }
}
