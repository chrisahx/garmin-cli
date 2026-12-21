"""Offline behavioral tests for scripts/release.py (task T002; required cases
TC01-TC09, plus added TC10-TC11 CLI-wiring and namespace-guard coverage, plus
the T003 standalone-publish-profile committed case, T003-TC05).

The suite loads scripts/release.py by path (no package install) and exercises every
subcommand against synthetic fixtures only: no network, no Garmin credentials, no
real executable required.
"""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import subprocess
import sys
import tarfile
import tempfile
import unittest
import xml.etree.ElementTree as ET
import zipfile

spec = importlib.util.spec_from_file_location(
    "release", Path(__file__).resolve().parents[1] / "scripts/release.py")
release = importlib.util.module_from_spec(spec)
spec.loader.exec_module(release)

# A realistic restored-package fixture: one package with an embedded MIT license
# expression plus a license file, referenced through a minimal project.assets.json.
NUSPEC = """<?xml version="1.0" encoding="utf-8"?>
<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">
  <metadata>
    <id>Fixture.Package</id>
    <version>1.0.0</version>
    <authors>Fixture Author</authors>
    <copyright>Copyright (c) Fixture</copyright>
    <license>MIT</license>
    <licenseUrl>https://example.invalid/license</licenseUrl>
    <projectUrl>https://example.invalid/project</projectUrl>
  </metadata>
</package>
"""
FIXTURE_LICENSE_TEXT = "Fixture license text for third-party notices.\n"


def make_assets_fixture(root):
    """Create a minimal restored-package tree plus project.assets.json; return the assets path."""
    package = root / "pkgs" / "fixture.package" / "1.0.0"
    package.mkdir(parents=True)
    (package / "fixture.package.nuspec").write_text(NUSPEC, encoding="utf-8")
    (package / "license.txt").write_text(FIXTURE_LICENSE_TEXT, encoding="utf-8")
    assets = root / "project.assets.json"
    assets.write_text(json.dumps({
        "version": 3,
        "packageFolders": [str(root / "pkgs")],
        "project": {"frameworks": {"net10.0": {"targetAlias": "net10.0",
                                                 "downloadDependencies": []}}},
        "libraries": {"Fixture.Package/1.0.0": {"type": "package",
                                                  "path": "fixture.package/1.0.0"}},
    }), encoding="utf-8")
    return assets


def make_publish_dir(root, rid, with_pdb=True):
    """Create a synthetic publish directory for the given RID; return its path."""
    publish = root / "publish"
    publish.mkdir()
    executable = "garmin.exe" if rid.startswith("win-") else "garmin"
    (publish / executable).write_bytes(b"#!/garmin-fixture\nnot a real binary\n")
    if with_pdb:
        (publish / (executable + ".pdb")).write_bytes(b"fixture pdb")
    return publish


def archive_members(archive):
    """Return (member names, THIRD-PARTY-NOTICES.txt text) for a .tar.gz or .zip archive."""
    if archive.suffix == ".zip":
        with zipfile.ZipFile(archive) as bundle:
            return set(bundle.namelist()), bundle.read("THIRD-PARTY-NOTICES.txt").decode("utf-8")
    with tarfile.open(archive) as bundle:
        notices = bundle.extractfile("THIRD-PARTY-NOTICES.txt").read().decode("utf-8")
        return {member.name for member in bundle.getmembers()}, notices


def write_fake_garmin(root, version="9.9.9", state="signed_out", data_exit=3,
                      refuse_symlinked_data_dir=False):
    """Write a fake `garmin` executable emulating the release contract (offline fixture).

    The fixture also enforces the RD07 isolation contract: it refuses to run when
    any GARMIN_* variable other than the intentional GARMIN_DATA_DIR leaks in. With
    ``refuse_symlinked_data_dir`` it additionally mirrors the CLI's link rejection
    (UnixKeySecurity.RejectAncestorLinks): it refuses any GARMIN_DATA_DIR that carries
    a symlinked path component, the exact macOS /var -> /private/var failure mode.
    """
    symlink_guard = ""
    if refuse_symlinked_data_dir:
        symlink_guard = """
# Mirror UnixKeySecurity.RejectAncestorLinks: refuse any symlinked path component
# (macOS /var is a symlink to /private/var). Lstat-walk every ancestor of
# GARMIN_DATA_DIR; a symlinked component is the failure the smoke() temp-dir
# resolution must eliminate.
_component = os.environ['GARMIN_DATA_DIR']
while True:
    if os.path.islink(_component):
        sys.exit('refusing symlinked path component: ' + _component)
    _parent = os.path.dirname(_component)
    if _parent == _component:
        break
    _component = _parent
"""
    fixture = root / "garmin"
    fixture.write_text(f"""\
#!/usr/bin/env python3
import json, os, sys

version = {version!r}
state = {state!r}
data_exit = {data_exit!r}
{symlink_guard}
leaked = [key for key in os.environ if key.startswith("GARMIN_") and key != "GARMIN_DATA_DIR"]
if leaked:
    sys.exit("isolation leak: " + ",".join(sorted(leaked)))

args = sys.argv[1:]
if args == ["--version"]:
    print(version)
elif args == ["--help"]:
    print("Usage: garmin [OPTIONS] COMMAND [ARGS]...")
    print("  activities  Search activities; only the filter options you set are sent.")
elif args == ["auth", "status", "--json"]:
    print(json.dumps({{"data": {{"state": state, "keyProvider": None,
                     "cachedTokenExpiresAt": None, "warnings": []}}}}))
elif args == ["activities", "list", "--json"]:
    print(json.dumps({{"error": {{"code": "auth_required", "message": "not signed in"}}}}))
    sys.exit(data_exit)
else:
    sys.exit("unexpected invocation: %s" % (args,))
""", encoding="utf-8")
    fixture.chmod(0o755)
    return fixture


class VersionTests(unittest.TestCase):
    def test_valid_tags_yield_the_bare_version(self):
        # T002-TC01 (AC1): explicit components and auto-detected namespace.
        cases = (
            ("v1.2.3", "cli", "1.2.3"),
            ("v1.2.3-rc.1", "cli", "1.2.3-rc.1"),
            ("core-v1.2.3", "core", "1.2.3"),
            ("core-v0.0.1-alpha.1", "core", "0.0.1-alpha.1"),
            ("v1.2.3-rc.1", None, "1.2.3-rc.1"),
            ("core-v0.0.1-alpha", None, "0.0.1-alpha"),
        )
        for tag, component, expected in cases:
            with self.subTest(tag=tag, component=component):
                self.assertEqual(expected, release.release_version(tag, component))

    def test_invalid_tags_raise_value_error(self):
        # T002-TC02 (AC1)
        for tag in ("v01.2.3", "v1.2", "v1.2.3-01", "v1.2.3-rc..1",
                    "v1.2.3/path", "core-v1.2", "garmin-v1.2.3", ""):
            with self.subTest(tag=tag), self.assertRaises(ValueError):
                release.release_version(tag)

    def test_tag_namespace_is_component_bound(self):
        # RD04 separation: an explicit --component restricts the namespace; with no
        # component the namespace is auto-detected (approved T002 decision).
        with self.assertRaises(ValueError):
            release.release_version("core-v1.2.3", "cli")
        with self.assertRaises(ValueError):
            release.release_version("v1.2.3", "core")


class PackageCliTests(unittest.TestCase):
    def test_archive_contains_exactly_executable_notices_and_license(self):
        # T002-TC03 (AC2): tar.gz for linux, zip for win; .pdb sidecar tolerated.
        for rid, suffix in (("linux-x64", ".tar.gz"), ("win-x64", ".zip")):
            with self.subTest(rid=rid), tempfile.TemporaryDirectory() as directory:
                root = Path(directory)
                assets = make_assets_fixture(root)
                publish = make_publish_dir(root, rid)
                output = root / "dist"
                release.package_cli(argparse.Namespace(
                    tag="v1.2.3", rid=rid, publish=publish, output=output, assets=assets))
                archive = output / f"garmin-v1.2.3-{rid}{suffix}"
                self.assertTrue(archive.is_file(), f"missing archive {archive}")
                executable = "garmin.exe" if rid.startswith("win-") else "garmin"
                members, notices = archive_members(archive)
                self.assertEqual({executable, "THIRD-PARTY-NOTICES.txt", "LICENSE"}, members)
                self.assertIn(FIXTURE_LICENSE_TEXT, notices)
                self.assertIn("fixture.package/1.0.0", notices)
                self.assertIn("license: MIT", notices)
                self.assertIn("development-only dependencies", notices)

    def test_rejects_unexpected_sidecar_and_missing_executable(self):
        # T002-TC04 (AC2): loud failure, no archive written.
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            assets = make_assets_fixture(root)
            publish = make_publish_dir(root, "linux-x64", with_pdb=False)
            (publish / "extra.so").write_bytes(b"unexpected native library")
            with self.assertRaises(ValueError) as caught:
                release.package_cli(argparse.Namespace(
                    tag="v1.2.3", rid="linux-x64", publish=publish,
                    output=root / "dist", assets=assets))
            self.assertIn("extra.so", str(caught.exception))
            self.assertFalse((root / "dist" / "garmin-v1.2.3-linux-x64.tar.gz").exists())

            empty_publish = root / "publish-empty"
            empty_publish.mkdir()
            with self.assertRaises(ValueError) as caught:
                release.package_cli(argparse.Namespace(
                    tag="v1.2.3", rid="linux-x64", publish=empty_publish,
                    output=root / "dist2", assets=assets))
            self.assertIn("garmin", str(caught.exception))
            self.assertFalse((root / "dist2" / "garmin-v1.2.3-linux-x64.tar.gz").exists())


    def test_package_cli_rejects_core_namespace_tag(self):
        # T002-TC11 (added): CLI packaging stays on the v namespace (RD04 separation);
        # a core-v tag must never produce a CLI archive.
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            assets = make_assets_fixture(root)
            publish = make_publish_dir(root, "linux-x64", with_pdb=False)
            with self.assertRaises(ValueError):
                release.package_cli(argparse.Namespace(
                    tag="core-v1.2.3", rid="linux-x64", publish=publish,
                    output=root / "dist", assets=assets))
            self.assertFalse((root / "dist").exists())


class ChecksumTests(unittest.TestCase):
    def test_sha256sums_lists_only_release_artifacts(self):
        # T002-TC05 (AC3)
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory)
            payloads = {
                "garmin-v1.2.3-linux-x64.tar.gz": b"tar payload",
                "garmin-v1.2.3-win-x64.zip": b"zip payload",
                "Garmin.Core.1.2.3.nupkg": b"nupkg payload",
            }
            for name, payload in payloads.items():
                (path / name).write_bytes(payload)
            (path / "unrelated.txt").write_text("not shipped")
            release.checksums(path)
            content = (path / "SHA256SUMS").read_bytes()
            self.assertNotIn(b"\r", content, "SHA256SUMS must use LF endings")
            lines = content.decode("ascii").splitlines()
            self.assertEqual(3, len(lines))
            listed = {}
            for line in lines:
                digest, name = line.split("  ", 1)
                listed[name] = digest
            self.assertEqual(set(payloads), set(listed))
            for name, digest in listed.items():
                self.assertEqual(hashlib.sha256(payloads[name]).hexdigest(), digest)

    def test_empty_directory_fails(self):
        # T002-TC06 (AC3)
        with tempfile.TemporaryDirectory() as directory:
            with self.assertRaises(ValueError):
                release.checksums(Path(directory))


class SmokeTests(unittest.TestCase):
    def test_smoke_passes_against_conforming_fixture(self):
        # T002-TC07 (AC4): the isolated env strips inherited GARMIN_* variables;
        # the fixture fails loudly if one leaks through.
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            fixture = write_fake_garmin(root, version="1.2.3")
            os.environ["GARMIN_ACCESS_TOKEN"] = "must-be-stripped"
            self.addCleanup(os.environ.pop, "GARMIN_ACCESS_TOKEN", None)
            release.smoke(fixture, "1.2.3")

    def test_smoke_reports_misbehaving_fixtures(self):
        # T002-TC08 (AC4): wrong --version output, signed_in state, wrong exit code.
        misbehaving = (
            ("wrong version", dict(version="0.0.0"), "does not match"),
            ("signed-in state", dict(version="1.2.3", state="local"), "signed-out"),
            ("wrong exit code", dict(version="1.2.3", data_exit=2), "activities"),
        )
        for label, options, expected in misbehaving:
            with self.subTest(case=label), tempfile.TemporaryDirectory() as directory:
                fixture = write_fake_garmin(Path(directory), **options)
                with self.assertRaises(ValueError) as caught:
                    release.smoke(fixture, "1.2.3")
                self.assertIn(expected, str(caught.exception).lower())

    def test_smoke_resolves_symlinked_temp_dir(self):
        # T008 (AC1): smoke() must resolve the isolated temp dir to its canonical,
        # symlink-free path before using it as the base of the env, so GARMIN_DATA_DIR
        # never carries a symlinked component. On macOS $TMPDIR is under /var, a symlink
        # to /private/var, which UnixKeySecurity.RejectAncestorLinks refuses — the real
        # CLI would reject the data dir and the probe would fail. The fixture mirrors
        # that check and this test points tempfile at a symlinked directory: an
        # unresolved temp dir is refused, so only the resolved path passes. No real
        # executable is involved (offline fixture, RD07).
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            real = root / "real"
            real.mkdir()
            link = root / "link"
            link.symlink_to(real, target_is_directory=True)
            fixture = write_fake_garmin(root, version="1.2.3",
                                        refuse_symlinked_data_dir=True)
            original = tempfile.tempdir
            tempfile.tempdir = str(link)
            try:
                release.smoke(fixture, "1.2.3")
            finally:
                tempfile.tempdir = original


class CommandLineTests(unittest.TestCase):
    def test_version_subcommand_prints_the_bare_version(self):
        # T002-TC10 (added): the CLI entry point is wired to release_version, and the
        # core-v namespace is auto-detected without --component.
        script = Path(__file__).resolve().parents[1] / "scripts/release.py"
        for tag, expected in (("v1.2.3-rc.1", "1.2.3-rc.1"),
                              ("core-v0.0.1-alpha", "0.0.1-alpha")):
            with self.subTest(tag=tag):
                result = subprocess.run([sys.executable, str(script), "version", tag],
                                        capture_output=True, text=True, timeout=60)
                self.assertEqual(0, result.returncode, result.stderr)
                self.assertEqual(expected, result.stdout.strip())

    def test_invalid_tag_exits_nonzero_with_a_message(self):
        script = Path(__file__).resolve().parents[1] / "scripts/release.py"
        result = subprocess.run([sys.executable, str(script), "version", "v01.2.3"],
                                capture_output=True, text=True, timeout=60)
        self.assertNotEqual(0, result.returncode)
        self.assertIn("Expected vMAJOR.MINOR.PATCH", result.stderr)


class PublishProfileTests(unittest.TestCase):
    def test_standalone_publish_profile_is_committed(self):
        # T003-TC05 (AC3): the standalone publish profile must be committed with the
        # required properties — a missing or altered profile silently breaks the
        # single-file self-contained contract the release pipeline relies on (RD03, R1).
        profile = release.ROOT / "src/Garmin.Cli/Properties/PublishProfiles/Standalone.pubxml"
        self.assertTrue(profile.is_file(), "The standalone publish profile must be committed, not ignored.")
        properties = ET.parse(profile).getroot().find("PropertyGroup")
        for name in ("SelfContained", "PublishSingleFile", "IncludeNativeLibrariesForSelfExtract"):
            with self.subTest(property=name):
                self.assertEqual("true", properties.findtext(name))
        for name in ("PublishTrimmed", "PublishAot", "PublishDocumentationFiles"):
            with self.subTest(property=name):
                self.assertEqual("false", properties.findtext(name))
        with self.subTest(property="DebugType"):
            self.assertEqual("embedded", properties.findtext("DebugType"))


if __name__ == "__main__":
    unittest.main()
