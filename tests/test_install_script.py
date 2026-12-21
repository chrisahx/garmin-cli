"""Offline installer tests. Optionally exercise real release archives via GARMIN_TEST_RELEASE_DIR."""
import hashlib
import io
import os
from pathlib import Path
import platform
import shutil
import subprocess
import tarfile
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
TAG = "v1.2.3"


def fake_binary(version):
    """Stand-in CLI: --version prints the release version, --help succeeds."""
    return (
        "#!/usr/bin/env bash\n"
        'case "$1" in\n'
        f"  --version) echo {version} ;;\n"
        "  --help) echo 'garmin commands' ;;\n"
        "  *) exit 99 ;;\n"
        "esac\n"
    ).encode()


class InstallerTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.assets = self.root / "assets"
        self.assets.mkdir()
        self.tools = self.root / "tools"
        self.tools.mkdir()
        self.home = self.root / "home"
        self.home.mkdir()
        self.bin = self.home / "custom bin"
        self.env = {k: v for k, v in os.environ.items() if not k.startswith(("GARMIN_", "DOTNET_"))}
        self.env.update(HOME=str(self.home), PATH=str(self.tools) + os.pathsep + os.environ["PATH"],
                        FIXTURE_ASSETS=str(self.assets), FIXTURE_CURL_LOG=str(self.root / "curl.log"),
                        FIXTURE_TAG=TAG, FIXTURE_OS="Linux", FIXTURE_ARCH="x86_64")
        self.script("uname", """#!/usr/bin/env bash
case "$1" in
  -s) echo "$FIXTURE_OS" ;;
  -m) echo "$FIXTURE_ARCH" ;;
  *) exit 1 ;;
esac
""")
        self.script("curl", """#!/usr/bin/env bash
set -euo pipefail
out=
url=
while (($#)); do
  case "$1" in
    --output) out="$2"; shift 2 ;;
    --write-out) shift 2 ;;
    https://*) url="$1"; shift ;;
    *) shift ;;
  esac
done
printf '%s\\n' "$url" >> "$FIXTURE_CURL_LOG"
expected_repository="${GARMIN_REPOSITORY_URL:-https://github.com/chrisahx/garmin-cli}"
[[ "$url" == "${expected_repository%/}/releases/"* ]] || {
  echo "Unexpected release URL: $url" >&2
  exit 1
}
if [[ "$url" == */releases/latest ]]; then
  printf '%s' "https://github.com/chrisahx/garmin-cli/releases/tag/$FIXTURE_TAG"
else
  cp "$FIXTURE_ASSETS/${url##*/}" "$out"
fi
""")

    def script(self, name, content):
        path = self.tools / name
        path.write_text(content, encoding="utf-8")
        path.chmod(0o755)
        return path

    def archive(self, rid="linux-x64", entries=None, tag=TAG):
        asset = self.assets / f"garmin-{tag}-{rid}.tar.gz"
        if entries is None:
            entries = [
                ("garmin", fake_binary(tag[1:])),
                ("LICENSE", b"MIT fixture license"),
                ("THIRD-PARTY-NOTICES.txt", b"fixture notices"),
            ]
        with tarfile.open(asset, "w:gz") as archive_file:
            for name, value in entries:
                member = tarfile.TarInfo(name)
                member.mode = 0o755 if name == "garmin" else 0o644
                if isinstance(value, tarfile.TarInfo):
                    archive_file.addfile(value)
                else:
                    member.size = len(value)
                    archive_file.addfile(member, io.BytesIO(value))
        digest = hashlib.sha256(asset.read_bytes()).hexdigest()
        (self.assets / "SHA256SUMS").write_text(f"{digest}  {asset.name}\n", encoding="ascii")
        return asset

    def install(self, *args, success=True):
        result = subprocess.run(["bash", str(ROOT / "install.sh"), *args],
                                env=self.env, cwd=self.root, capture_output=True, text=True, timeout=90)
        if success:
            self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        else:
            self.assertNotEqual(0, result.returncode, result.stdout)
        return result

    def existing_install(self):
        self.bin.mkdir()
        old = self.bin / "garmin"
        old.write_text("old executable", encoding="utf-8")
        return old

    def test_latest_install_creates_symlinked_bundle(self):
        # T004-TC01: latest resolution, checksum verification, symlinked bundle, install message.
        self.archive()
        result = self.install("--install-dir", str(self.bin))
        command = self.bin / "garmin"
        self.assertTrue(command.is_symlink())
        bundle = command.resolve()
        # install.sh canonicalizes the install dir with pwd -P; on macOS $TMPDIR is under /var,
        # a symlink to /private/var, so compare resolved paths on both sides.
        self.assertEqual((self.bin / ".garmin-bundles").resolve(), bundle.parent.parent)
        self.assertTrue(bundle.parent.name.startswith(f"{TAG}-linux-x64."))
        self.assertEqual("1.2.3", subprocess.check_output([str(command), "--version"], text=True).strip())
        self.assertIn("Installed Garmin v1.2.3", result.stdout)

    def test_default_install_directory(self):
        # T004-TC11: default target is ~/.local/bin/garmin.
        self.archive()
        self.install()
        self.assertTrue((self.home / ".local/bin/garmin").is_symlink())

    def test_platform_selection(self):
        # T004-TC05: Darwin selects osx assets; the fixture curl only serves the requested rid.
        for os_name, rid_os in (("Linux", "linux"), ("Darwin", "osx")):
            for arch, rid_arch in (("amd64", "x64"), ("aarch64", "arm64")):
                with self.subTest(os=os_name, arch=arch):
                    self.env.update(FIXTURE_OS=os_name, FIXTURE_ARCH=arch)
                    self.archive(f"{rid_os}-{rid_arch}")
                    self.install("--install-dir", str(self.bin))

    def test_unsupported_platform(self):
        # T004-TC05: unsupported OS or architecture is rejected.
        for name, value in (("FIXTURE_OS", "Windows_NT"), ("FIXTURE_ARCH", "riscv64")):
            with self.subTest(name=name):
                original = self.env[name]
                self.env[name] = value
                self.install(success=False)
                self.env[name] = original

    def test_install_dir_with_spaces(self):
        # T004-TC06: a custom install directory containing spaces works end to end.
        self.archive()
        self.install("--install-dir", str(self.bin))
        command = self.bin / "garmin"
        self.assertTrue(command.is_symlink())
        self.assertEqual("1.2.3", subprocess.check_output([str(command), "--version"], text=True).strip())

    def test_path_hint_when_not_on_path(self):
        # T004-TC17: the PATH hint is printed when the install directory is not on PATH.
        self.archive()
        result = self.install("--install-dir", str(self.bin))
        self.assertIn("Add this directory to your PATH", result.stdout)

    def test_pinned_version_skips_latest_lookup(self):
        # T004-TC02: --version uses exactly that tag and never queries /releases/latest.
        self.archive()
        self.install("--version", TAG, "--install-dir", str(self.bin))
        urls = Path(self.env["FIXTURE_CURL_LOG"]).read_text().splitlines()
        self.assertFalse(any(url.endswith("/releases/latest") for url in urls))
        self.assertTrue(any(url.endswith(f"/download/{TAG}/garmin-{TAG}-linux-x64.tar.gz") for url in urls))
        self.assertTrue((self.bin / "garmin").is_symlink())

    def test_checksum_mismatch_preserves_old_command(self):
        # T004-TC03: a tampered archive aborts before extraction; the existing install is untouched.
        asset = self.archive()
        old = self.existing_install()
        asset.write_bytes(asset.read_bytes() + b"corruption")
        result = self.install("--install-dir", str(self.bin), success=False)
        self.assertIn("Checksum mismatch", result.stderr)
        self.assertEqual("old executable", old.read_text())
        self.assertFalse((self.bin / ".garmin-bundles").exists())

    def test_missing_and_duplicate_checksums_are_rejected(self):
        # T004-TC12: missing, duplicate, or invalid checksum entries are rejected.
        asset = self.archive()
        checksums = self.assets / "SHA256SUMS"
        line = checksums.read_text()
        for content in ("", line + line, f"invalid  {asset.name}\n"):
            with self.subTest(content=content):
                checksums.write_text(content)
                self.install(success=False)

    def test_shasum_fallback(self):
        # T004-TC14: verification falls back to shasum when sha256sum is unavailable (macOS default).
        if not shutil.which("shasum"):
            self.skipTest("shasum is not available on this test host")
        self.archive()
        isolated = self.root / "isolated-tools"
        isolated.mkdir()
        for tool in ("bash", "tar", "mktemp", "chmod", "mv", "mkdir", "ln", "rm", "rmdir", "cp", "shasum", "gzip"):
            (isolated / tool).symlink_to(shutil.which(tool))
        for tool in ("uname", "curl"):
            (isolated / tool).symlink_to(self.tools / tool)
        self.env["PATH"] = str(isolated)
        self.install("--install-dir", str(self.bin))
        self.assertTrue((self.bin / "garmin").is_symlink())

    def test_unsafe_archives_are_rejected(self):
        # T004-TC04: traversal, duplicates, symlinks, hardlinks, unexpected files, and
        # missing required members are rejected before any install-dir mutation.
        symlink = tarfile.TarInfo("garmin")
        symlink.type = tarfile.SYMTYPE
        symlink.linkname = "/bin/sh"
        hardlink = tarfile.TarInfo("garmin")
        hardlink.type = tarfile.LNKTYPE
        hardlink.linkname = "LICENSE"
        invalid = [
            [("../escaped", fake_binary("1.2.3"))],
            [("/tmp/escaped", fake_binary("1.2.3"))],
            [("garmin", fake_binary("1.2.3")), ("garmin", fake_binary("1.2.3"))],
            [("garmin", symlink)],
            [("garmin", hardlink), ("LICENSE", b"MIT"), ("THIRD-PARTY-NOTICES.txt", b"notices")],
            [("garmin", fake_binary("1.2.3")), ("unexpected.dll", b"extra")],
            [("garmin", fake_binary("1.2.3")), ("LICENSE", b"MIT")],
            [("LICENSE", b"MIT"), ("THIRD-PARTY-NOTICES.txt", b"notices")],
        ]
        for entries in invalid:
            with self.subTest(entries=[name for name, _ in entries]):
                self.archive(entries=entries)
                self.install("--install-dir", str(self.bin), success=False)
                self.assertFalse((self.bin / ".garmin-bundles").exists(),
                                 "member validation must fail before any install-dir mutation")
        self.assertFalse((self.root / "escaped").exists())

    def test_symlink_bundle_directory_is_rejected(self):
        # T004-TC13: a symlinked .garmin-bundles directory is refused.
        self.archive()
        self.bin.mkdir()
        (self.bin / ".garmin-bundles").symlink_to(self.assets, target_is_directory=True)
        self.install("--install-dir", str(self.bin), success=False)

    def test_rerun_updates_atomically_and_keeps_prior_bundles(self):
        # T004-TC07: a re-run swaps the symlink atomically and keeps the prior bundle.
        self.archive()
        self.install("--install-dir", str(self.bin))
        first = (self.bin / "garmin").resolve()
        self.archive(tag="v1.3.0")
        result = self.install("--version", "v1.3.0", "--install-dir", str(self.bin))
        second = (self.bin / "garmin").resolve()
        self.assertNotEqual(first, second)
        self.assertTrue(first.exists(), "prior bundles are kept for safe rollback")
        self.assertEqual("1.3.0", subprocess.check_output([str(self.bin / "garmin"), "--version"], text=True).strip())
        bundles = list((self.bin / ".garmin-bundles").iterdir())
        self.assertEqual(2, len(bundles))
        self.assertIn("Add this directory to your PATH", result.stdout)

    def test_failed_executable_check_preserves_existing_symlink(self):
        # T004-TC08: a staged binary failing --version/--help aborts; the previous install is untouched.
        self.archive()
        self.install("--install-dir", str(self.bin))
        previous = (self.bin / "garmin").resolve()
        for contents in (b"#!/usr/bin/env bash\nexit 1\n", fake_binary("9.9.9")):
            with self.subTest(binary=contents.splitlines()[1]):
                self.archive(entries=[("garmin", contents), ("LICENSE", b"MIT"),
                                      ("THIRD-PARTY-NOTICES.txt", b"notices")])
                self.install("--install-dir", str(self.bin), success=False)
                self.assertEqual(previous, (self.bin / "garmin").resolve())
                self.assertTrue(previous.exists())
        bundles = list((self.bin / ".garmin-bundles").iterdir())
        self.assertEqual(1, len(bundles), "failed updates must not leave stray bundles")

    def test_latest_must_be_a_cli_release(self):
        # T004-TC15: a core-v* tag is not a CLI release and is rejected during latest resolution.
        self.env["FIXTURE_TAG"] = "core-v1.2.3"
        self.install(success=False)
        self.assertFalse((self.home / ".local/bin/garmin").exists())

    def test_invalid_options_and_tags(self):
        # T004-TC16: malformed options and tags are rejected before any download.
        for args in (("--version",), ("--install-dir",), ("--unknown",),
                     ("--version", ""), ("--install-dir", ""),
                     ("--version", "core-v1.2.3"), ("--version", "1.2.3"), ("--version", "../other"),
                     ("--version", "v01.2.3"), ("--version", "v1.2.3-01"),
                     ("--version", "v1.2.3-rc..1")):
            with self.subTest(args=args):
                self.install(*args, success=False)

    def test_http_repository_url_is_rejected(self):
        # T004-TC18: only HTTPS release repositories are accepted.
        self.archive()
        self.env["GARMIN_REPOSITORY_URL"] = "http://github.com/chrisahx/garmin-cli"
        result = self.install(success=False)
        self.assertIn("HTTPS", result.stderr)

    @unittest.skipUnless(os.environ.get("GARMIN_TEST_RELEASE_DIR"),
                         "Set GARMIN_TEST_RELEASE_DIR (and optionally GARMIN_TEST_RELEASE_TAG) to test real archives")
    def test_real_release_install_and_update(self):
        # T004-TC09: install and update from a real packaged release archive.
        release = Path(os.environ["GARMIN_TEST_RELEASE_DIR"]).resolve()
        tag = os.environ.get("GARMIN_TEST_RELEASE_TAG", "v0.1.0-smoke")
        rid_os = "osx" if platform.system() == "Darwin" else "linux"
        rid_arch = "arm64" if platform.machine() in ("aarch64", "arm64") else "x64"
        asset = f"garmin-{tag}-{rid_os}-{rid_arch}.tar.gz"
        for name in (asset, "SHA256SUMS"):
            shutil.copyfile(release / name, self.assets / name)
        self.env.update(FIXTURE_TAG=tag, FIXTURE_OS=platform.system(), FIXTURE_ARCH=platform.machine())
        self.install("--version", tag, "--install-dir", str(self.bin))
        self.install("--install-dir", str(self.bin))
        command = self.bin / "garmin"
        self.assertTrue(command.is_symlink())
        self.assertEqual(tag[1:], subprocess.check_output([str(command), "--version"], text=True).strip())
        subprocess.run([str(command), "--help"], check=True, timeout=90)
        self.assertFalse((self.home / ".local/share/garmin-cli").exists(),
                         "installer checks must not create the CLI state directory")


if __name__ == "__main__":
    unittest.main()
