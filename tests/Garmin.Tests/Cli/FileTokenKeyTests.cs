using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Garmin.Cli.Auth;
using Garmin.Cli.Storage;

namespace Garmin.Tests.Cli;

/// <summary>Covers T007-TC07 (AC4/D011) and the added store-id canonicalization case: file-key creation, exclusivity and Unix hardening validation.</summary>
public sealed class FileTokenKeyTests
{
    [Fact]
    public void TryLoad_WindowsRejectsOtherPrincipalGrantedAccessOnlyToKeyFile()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using TempDirectory temp = new();
        FileTokenKey key = new(temp.Combine("data", "garmin.db"), temp.Combine("config"));
        Assert.Equal(key.CreateNew(), key.TryLoad());
        FileInfo file = new(key.KeyFilePath);
        FileSecurity security = file.GetAccessControl(AccessControlSections.Access);
        security.AddAccessRule(
            new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                FileSystemRights.Read,
                AccessControlType.Allow
            )
        );
        file.SetAccessControl(security);

        Assert.Throws<KeySecurityException>(() => key.TryLoad());
    }

    [Fact]
    public void TryLoad_RejectsSymlinkBeforeParentTraversal_WithDistinctKeysAtBothDestinations()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using TempDirectory temp = new();
        string database = temp.Combine("data", "garmin.db");
        FileTokenKey local = new(database, temp.Combine("config"));
        FileTokenKey redirected = new(database, temp.Combine("other", "config"));
        byte[] localKey = local.CreateNew();
        byte[] redirectedKey = redirected.CreateNew();
        Assert.NotEqual(localKey, redirectedKey);
        Directory.CreateDirectory(temp.Combine("other", "child"));
        Directory.CreateSymbolicLink(temp.Combine("jump"), temp.Combine("other", "child"));

        string ambiguous = temp.Combine("jump", "..", "config");
        Assert.Throws<KeySecurityException>(() => new FileTokenKey(database, ambiguous).TryLoad());
        Assert.Throws<KeySecurityException>(() => new FileTokenKey(database, ambiguous).Delete());
        Assert.Equal(localKey, local.TryLoad());
        Assert.Equal(redirectedKey, redirected.TryLoad());
    }

    [Fact]
    public void CreateNew_CreatesPrivateDirectoryAndKeyFile_Exclusively()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string configRoot = temp.Combine("config");
        string databasePath = temp.Combine("data", "garmin.db");
        FileTokenKey key = new(databasePath, configRoot);

        byte[] created = key.CreateNew();

        Assert.Equal(FileTokenKey.KeySizeInBytes, created.Length);

        // The keys directory is 0700 and the key file 0600.
        string keysDirectory = Path.GetDirectoryName(key.KeyFilePath)!;
        Assert.Equal(
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
            File.GetUnixFileMode(keysDirectory)
        );
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(key.KeyFilePath));

        // The store-id equals the SHA-256 of the (canonicalized) database path, lowercase hex.
        string expectedStoreId = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(databasePath)));
        Assert.Equal(expectedStoreId + ".key", Path.GetFileName(key.KeyFilePath));

        // A second creation of the same store-id fails (exclusive creation).
        Assert.ThrowsAny<IOException>(() => key.CreateNew());
    }

    [Fact]
    public void TryLoad_AfterCreateNew_ReturnsTheSameKey()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        FileTokenKey key = new(temp.Combine("data", "garmin.db"), temp.Combine("config"));

        byte[] created = key.CreateNew();
        byte[]? loaded = key.TryLoad();

        Assert.Equal(created, loaded);
    }

    [Fact]
    public void TryLoad_WhenNoKeyFileExists_ReturnsNull()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        FileTokenKey key = new(temp.Combine("data", "garmin.db"), temp.Combine("config"));

        Assert.Null(key.TryLoad());
    }

    [Fact]
    public void TryLoad_RejectsWrongMode()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        FileTokenKey key = new(temp.Combine("data", "garmin.db"), temp.Combine("config"));
        key.CreateNew();
        File.SetUnixFileMode(
            key.KeyFilePath,
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead
        );

        Assert.Throws<KeySecurityException>(() => key.TryLoad());
    }

    [Fact]
    public void TryLoad_RejectsHardLink()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        FileTokenKey key = new(temp.Combine("data", "garmin.db"), temp.Combine("config"));
        key.CreateNew();
        HardLink.Create(key.KeyFilePath, temp.Combine("key-copy.bin"));

        Assert.Throws<KeySecurityException>(() => key.TryLoad());
    }

    [Fact]
    public void TryLoad_RejectsSymlinkedAncestorDirectory()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string realConfig = temp.Combine("real-config");
        string databasePath = temp.Combine("data", "garmin.db");
        FileTokenKey key = new(databasePath, realConfig);
        key.CreateNew();

        // Reach the very same key file through a symlinked ancestor directory.
        string linkConfig = temp.Combine("link-config");
        Directory.CreateSymbolicLink(linkConfig, realConfig);
        FileTokenKey viaLink = new(databasePath, linkConfig);

        Assert.Throws<KeySecurityException>(() => viaLink.TryLoad());
    }

    [Fact]
    public void TryLoad_RejectsInsecureKeysDirectory()
    {
        // F4 regression: the keys/ directory must be re-validated on EVERY load — a valid 0600
        // key inside a world-writable directory is not safe to trust.
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        FileTokenKey key = new(temp.Combine("data", "garmin.db"), temp.Combine("config"));
        key.CreateNew();

        string keysDirectory = Path.GetDirectoryName(key.KeyFilePath)!;
        File.SetUnixFileMode(
            keysDirectory,
            UnixFileMode.UserRead
                | UnixFileMode.UserWrite
                | UnixFileMode.UserExecute
                | UnixFileMode.GroupRead
                | UnixFileMode.GroupExecute
                | UnixFileMode.OtherRead
                | UnixFileMode.OtherExecute
        );

        Assert.Throws<KeySecurityException>(() => key.TryLoad());
    }

    [Fact]
    public void Delete_RejectsRedirectedAncestorAndPreservesTheRealKey()
    {
        // F4 regression: Delete must reject redirected ancestors consistently with load, so a
        // symlinked config root cannot make logout delete a different file.
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string realConfig = temp.Combine("real-config");
        string databasePath = temp.Combine("data", "garmin.db");
        FileTokenKey key = new(databasePath, realConfig);
        key.CreateNew();

        string linkConfig = temp.Combine("link-config");
        Directory.CreateSymbolicLink(linkConfig, realConfig);
        FileTokenKey viaLink = new(databasePath, linkConfig);

        Assert.Throws<KeySecurityException>(() => viaLink.Delete());
        Assert.True(File.Exists(key.KeyFilePath), "the real key file must survive a rejected redirected delete");
    }

    [Fact]
    public void TryLoad_TruncatedKeyFile_ThrowsAndZeroizes()
    {
        // F8 regression: a partially read key buffer must be zeroized on the exceptional path
        // (the zeroization itself is not externally observable; this pins the contract failure).
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        FileTokenKey key = new(temp.Combine("data", "garmin.db"), temp.Combine("config"));
        key.CreateNew();

        // Simulate a truncated key file: 16 readable bytes instead of 32.
        File.WriteAllBytes(key.KeyFilePath, new byte[16]);

        Assert.Throws<InvalidDataException>(() => key.TryLoad());
    }

    [Fact]
    public void CreateNew_RejectsSymlinkedAncestorDirectory()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string realConfig = temp.Combine("real-config");
        Directory.CreateDirectory(realConfig);
        string linkConfig = temp.Combine("link-config");
        Directory.CreateSymbolicLink(linkConfig, realConfig);

        FileTokenKey viaLink = new(temp.Combine("data", "garmin.db"), linkConfig);

        Assert.Throws<KeySecurityException>(() => viaLink.CreateNew());
    }

    [Fact]
    public void Delete_RemovesKeyFile_AndIsIdempotent()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        FileTokenKey key = new(temp.Combine("data", "garmin.db"), temp.Combine("config"));
        key.CreateNew();

        key.Delete();
        key.Delete(); // Idempotent: logout retries must not fail.

        Assert.False(File.Exists(key.KeyFilePath));
        Assert.Null(key.TryLoad());
    }

    [Fact]
    public void ComputeStoreId_ResolvesSymlinkedPathComponents()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string realData = temp.Combine("real-data");
        Directory.CreateDirectory(realData);
        string linkData = temp.Combine("link-data");
        Directory.CreateSymbolicLink(linkData, realData);

        string storeIdViaLink = FileTokenKey.ComputeStoreId(temp.Combine("link-data", "garmin.db"));
        string storeIdViaReal = FileTokenKey.ComputeStoreId(temp.Combine("real-data", "garmin.db"));

        Assert.Equal(storeIdViaReal, storeIdViaLink);
    }

    [Fact]
    public void ComputeStoreId_IsLowercaseHexSha256()
    {
        string storeId = FileTokenKey.ComputeStoreId("/some/data/garmin.db");

        Assert.Equal(64, storeId.Length);
        Assert.Matches("^[0-9a-f]{64}$", storeId);
    }
}
