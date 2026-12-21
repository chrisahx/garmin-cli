using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using Garmin.Cli.Storage;

namespace Garmin.Tests.Cli;

/// <summary>
/// Foundation-layer coverage supporting T007-TC07/AC4 (supplementary cases beyond the approved
/// T007-TC01..TC09 table): private directory/file creation policy and Unix hardening validation.
/// FileTokenKey (TC07) builds on these primitives.
/// </summary>
public sealed class PrivateFilesTests
{
    [Theory]
    [InlineData(Architecture.Arm64, true)]
    [InlineData(Architecture.X64, false)]
    public void DarwinAbi_UsesProcessSpecificStatAndOpenConventions(Architecture process, bool arm64)
    {
        Assert.Equal(arm64, UnixKeySecurity.UsesDarwinArm64Abi(process));
    }

    [Fact]
    public void RawOpen_RequestsOwnerOnlyModeBeforeFchmod()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string path = temp.Combine("raw.key");
        int fd = PrivateFiles.OpenUnixRawForTests(path, PrivateFiles.ExclusiveCreateFlagsUnix, 0x180);
        Assert.True(fd >= 0);
        using Microsoft.Win32.SafeHandles.SafeFileHandle handle = new(fd, ownsHandle: true);
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(handle));
    }

    [Fact]
    public void OpenPrivateFileForRead_RejectsInsecureFileBeforeReturningStream()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string path = temp.Combine("insecure.key");
        File.WriteAllBytes(path, []);
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.GroupRead);
        Assert.Throws<KeySecurityException>(() =>
        {
            using FileStream _ = PrivateFiles.OpenPrivateFileForRead(path);
        });
    }

    [Fact]
    public void WindowsStateFiles_PreservePrivateGrantsAndTightenOtherGrants()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using TempDirectory temp = new();
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        foreach (string name in new[] { LocalStore.LockFileName, LocalStore.DatabaseFileName })
        {
            FileInfo file = new(temp.Combine(name));
            FileSecurity security = new();
            security.SetAccessRuleProtection(true, false);
            security.AddAccessRule(
                new FileSystemAccessRule(identity.User!, FileSystemRights.Modify, AccessControlType.Allow)
            );
            using (
                file.Create(
                    FileMode.CreateNew,
                    FileSystemRights.Modify,
                    FileShare.None,
                    4096,
                    FileOptions.None,
                    security
                )
            ) { }

            const AccessControlSections access = AccessControlSections.Access;
            string original = file.GetAccessControl(access).GetSecurityDescriptorSddlForm(access);
            OpenStateFile();
            Assert.Equal(original, file.GetAccessControl(access).GetSecurityDescriptorSddlForm(access));

            security.AddAccessRule(
                new FileSystemAccessRule(
                    new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                    FileSystemRights.Read,
                    AccessControlType.Allow
                )
            );
            file.SetAccessControl(security);
            OpenStateFile();
            FileSecurity tightened = file.GetAccessControl(access);
            Assert.True(tightened.AreAccessRulesProtected);
            AuthorizationRuleCollection rules = tightened.GetAccessRules(true, true, typeof(SecurityIdentifier));
            Assert.Single(rules);
            Assert.Equal(identity.User, rules[0]!.IdentityReference);

            void OpenStateFile()
            {
                if (name == LocalStore.LockFileName)
                {
                    using FileStream held = PrivateFiles.OpenLockFile(file.FullName);
                    Assert.ThrowsAny<IOException>(() => PrivateFiles.OpenLockFile(file.FullName));
                }
                else
                {
                    PrivateFiles.EnsurePrivateStateFile(file.FullName);
                }
            }
        }
    }

    [Fact]
    public void OwnerIsCurrentUserOrOneOfItsGroups_AcceptsTheUserAndItsGroupsButRejectsForeignOwners()
    {
        // GitHub Actions Windows runners create state owned by BUILTIN\Administrators (S-1-5-32-544)
        // instead of the job user, so a group owner the user belongs to must be acceptable; an
        // unrelated owner (or no owner) must still be rejected fail-closed.
        const string user = "S-1-5-21-111111111-222222222-333333333-1000";
        const string administrators = "S-1-5-32-544";
        const string foreignUser = "S-1-5-21-111111111-222222222-333333333-1001";
        string[] groups = [administrators, "S-1-5-32-545", "S-1-1-0"];

        Assert.True(PrivateFiles.OwnerIsCurrentUserOrOneOfItsGroups(user, user, groups));
        Assert.True(PrivateFiles.OwnerIsCurrentUserOrOneOfItsGroups(user, administrators, groups));
        Assert.False(PrivateFiles.OwnerIsCurrentUserOrOneOfItsGroups(user, foreignUser, groups));
        Assert.False(PrivateFiles.OwnerIsCurrentUserOrOneOfItsGroups(user, null, groups));
    }

    [Fact]
    public void EnsurePrivateDirectory_CreatesDirectoryWithOwnerOnlyMode()
    {
        using TempDirectory temp = new();
        string path = temp.Combine("private-dir");

        PrivateFiles.EnsurePrivateDirectory(path);

        Assert.True(Directory.Exists(path));
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            Assert.Equal(
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                File.GetUnixFileMode(path)
            );
        }
    }

    [Fact]
    public void EnsurePrivateDirectory_CreatesMissingParentsAndIsIdempotent()
    {
        using TempDirectory temp = new();
        string path = temp.Combine("a", "b", "c");

        PrivateFiles.EnsurePrivateDirectory(path);
        PrivateFiles.EnsurePrivateDirectory(path);

        Assert.True(Directory.Exists(path));
    }

    [Fact]
    public void EnsurePrivateDirectory_RejectsSymlinkedAncestor()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string real = temp.Combine("real");
        string link = temp.Combine("link");
        Directory.CreateDirectory(real);
        Directory.CreateSymbolicLink(link, real);

        Assert.Throws<KeySecurityException>(() => PrivateFiles.EnsurePrivateDirectory(temp.Combine("link", "sub")));
    }

    [Fact]
    public void CreatePrivateFileExclusively_CreatesOwnerOnlyFileAndSecondCreationFails()
    {
        using TempDirectory temp = new();
        string path = temp.Combine("secret.key");

        using (FileStream stream = PrivateFiles.CreatePrivateFileExclusively(path))
        {
            stream.Write([1, 2, 3, 4]);
            stream.Flush();
            stream.Flush(true);
        }

        Assert.Equal(new byte[] { 1, 2, 3, 4 }, File.ReadAllBytes(path));
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
        }

        // Exclusive creation: a second creation of the same path must fail.
        Assert.ThrowsAny<IOException>(() =>
        {
            using FileStream _ = PrivateFiles.CreatePrivateFileExclusively(path);
        });
    }

    [Fact]
    public void CreatePrivateFileExclusively_RejectsSymlinkedPath()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string target = temp.Combine("target.bin");
        string link = temp.Combine("link.bin");
        File.WriteAllBytes(target, [0]);
        File.CreateSymbolicLink(link, target);

        Assert.Throws<KeySecurityException>(() =>
        {
            using FileStream _ = PrivateFiles.CreatePrivateFileExclusively(link);
        });
    }

    [Fact]
    public void ValidateKeyFile_AcceptsWellFormedKeyFile()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string path = temp.Combine("key.bin");
        using (FileStream stream = PrivateFiles.CreatePrivateFileExclusively(path))
        {
            stream.Write(new byte[32]);
            stream.Flush(true);
        }

        UnixKeySecurity.ValidateKeyFile(path); // must not throw
    }

    [Fact]
    public void ValidateKeyFile_RejectsWrongMode()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string path = temp.Combine("key.bin");
        File.WriteAllBytes(path, new byte[32]);
        File.SetUnixFileMode(
            path,
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead
        );

        Assert.Throws<KeySecurityException>(() => UnixKeySecurity.ValidateKeyFile(path));
    }

    [Fact]
    public void ValidateKeyFile_RejectsHardLink()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string path = temp.Combine("key.bin");
        string hardLink = temp.Combine("key-hardlink.bin");
        File.WriteAllBytes(path, new byte[32]);
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        HardLink.Create(path, hardLink);

        Assert.Throws<KeySecurityException>(() => UnixKeySecurity.ValidateKeyFile(path));
    }

    [Fact]
    public void ValidateKeyFile_RejectsSymlinkedAncestor()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string realDir = temp.Combine("real");
        string linkDir = temp.Combine("link");
        Directory.CreateDirectory(realDir);
        string keyPath = temp.Combine("real", "key.bin");
        File.WriteAllBytes(keyPath, new byte[32]);
        File.SetUnixFileMode(keyPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        Directory.CreateSymbolicLink(linkDir, realDir);

        // The same file reached through a symlinked ancestor must be rejected.
        Assert.Throws<KeySecurityException>(() => UnixKeySecurity.ValidateKeyFile(temp.Combine("link", "key.bin")));
    }

    [Fact]
    public void ValidateKeyFile_RejectsSymlinkedFinalComponent()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string target = temp.Combine("target.bin");
        string link = temp.Combine("link.bin");
        File.WriteAllBytes(target, new byte[32]);
        File.SetUnixFileMode(target, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        File.CreateSymbolicLink(link, target);

        Assert.Throws<KeySecurityException>(() => UnixKeySecurity.ValidateKeyFile(link));
    }

    [Fact]
    public void RawOpen_WithProductionCreateFlags_RejectsSymlinkedFinalComponent()
    {
        // F2 regression: demonstrate that O_NOFOLLOW engages at the open(2) layer itself,
        // bypassing the RejectLink pre-validation. The x86_64 constants are verified against
        // this host's UAPI headers; other architectures are source-verified only.
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using TempDirectory temp = new();
        string target = temp.Combine("target.bin");
        string link = temp.Combine("link.bin");
        File.WriteAllBytes(target, [0]);
        File.CreateSymbolicLink(link, target);

        int createFd = PrivateFiles.OpenUnixRawForTests(link, PrivateFiles.ExclusiveCreateFlagsUnix, 0x180);

        // The production create-flag set refuses the symlink. Linux reports EEXIST (not ELOOP)
        // for O_CREAT|O_EXCL|O_NOFOLLOW against a symlinked final component (verified on host).
        Assert.True(createFd < 0, "open with O_NOFOLLOW must not follow a symlinked final component");
        Assert.Equal(17, Marshal.GetLastPInvokeError()); // EEXIST on Linux

        // The read-path flag set refuses the symlink with the classic O_NOFOLLOW errno.
        int readFd = PrivateFiles.OpenUnixRawForTests(link, PrivateFiles.ReadFlagsUnix, 0);
        Assert.True(readFd < 0, "O_NOFOLLOW read-open must not follow a symlinked final component");
        Assert.Equal(40, Marshal.GetLastPInvokeError()); // ELOOP on Linux
    }

    [Fact]
    public void ValidatePrivateDirectory_RejectsWrongMode()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        using TempDirectory temp = new();
        string path = temp.Combine("dir");
        Directory.CreateDirectory(path);
        File.SetUnixFileMode(
            path,
            UnixFileMode.UserRead
                | UnixFileMode.UserWrite
                | UnixFileMode.UserExecute
                | UnixFileMode.GroupRead
                | UnixFileMode.GroupExecute
                | UnixFileMode.OtherRead
                | UnixFileMode.OtherExecute
        );

        Assert.Throws<KeySecurityException>(() => UnixKeySecurity.ValidatePrivateDirectory(path));
    }
}
