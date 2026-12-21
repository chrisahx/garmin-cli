#!/usr/bin/env bash
#
# smoke-pack.sh — local proof of the standalone release path (task T003; RD03/RD07).
#
# Publishes Garmin.Cli for the host RID with the Standalone publish profile at a
# smoke version, packages it with scripts/release.py (which enforces the RD03
# member list — executable + LICENSE + THIRD-PARTY-NOTICES.txt — and rejects
# unexpected sidecars), writes SHA256SUMS, extracts the archive, and runs
# release.py smoke against the extracted executable (RD07: --version match,
# help lists the command surface, signed_out status, auth_required exit 3).
#
# Finally it exercises the SQLite path (risk R1): with an isolated
# GARMIN_DATA_DIR, `auth status --json` reports signed_out AND creates
# garmin.db — proving the native e_sqlite3 library was bundled into the
# single file, extracted at runtime, and works.
#
# Usage: bash scripts/smoke-pack.sh
# Requires: bash, dotnet SDK pinned by global.json, python3, standard coreutils.
# Portable to Linux and macOS (no GNU-only tools; bash 3.2 compatible).

set -euo pipefail

root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
temp=$(mktemp -d)
trap 'rm -rf -- "$temp"' EXIT

version=0.1.0-smoke

case "$(uname -s)" in
  Linux) os=linux ;;
  Darwin) os=osx ;;
  *) echo "Unsupported OS: $(uname -s). This local smoke covers Linux/macOS; package win RIDs in CI." >&2; exit 1 ;;
esac
case "$(uname -m)" in
  x86_64|amd64) arch=x64 ;;
  arm64|aarch64) arch=arm64 ;;
  *) echo "Unsupported architecture: $(uname -m)." >&2; exit 1 ;;
esac
rid="$os-$arch"

echo "== smoke-pack: rid=$rid version=$version =="

# Run from the repository root so the repository's global.json pins the SDK,
# matching the convention of scripts/smoke-core.sh.
cd "$root"

# 1. Standalone single-file self-contained publish. -warnaserror:NETSDK1198
#    guards against packable-tool surprises (mounta's exact invocation shape).
echo "-- publishing src/Garmin.Cli (Standalone profile)"
dotnet publish src/Garmin.Cli -c Release -r "$rid" \
  -p:PublishProfile=Standalone -warnaserror:NETSDK1198 -p:Version="$version" \
  -o "$temp/publish"

# 2. Package + checksums. release.py owns the RD03 member-list enforcement and
#    builds THIRD-PARTY-NOTICES.txt from the restored package graph.
echo "-- packaging (release.py enforces the RD03 member list)"
python3 scripts/release.py package-cli --tag "v$version" --rid "$rid" \
  --publish "$temp/publish" --output "$temp/release"
echo "-- checksums"
python3 scripts/release.py checksums "$temp/release"

# 3. Extract and smoke (RD07 probes in release.py's isolated environment).
mkdir "$temp/extracted"
tar -xzf "$temp/release/garmin-v$version-$rid.tar.gz" -C "$temp/extracted"
echo "-- smoke (RD07: version, help, signed_out, auth_required)"
python3 scripts/release.py smoke "$temp/extracted/garmin" --version "$version"

# 4. SQLite path (R1): e_sqlite3 must extract from the single file and create
#    the database under an isolated GARMIN_DATA_DIR. Same stderr-strict policy
#    as release.py smoke: any stderr output fails the check.
echo "-- sqlite path (isolated GARMIN_DATA_DIR)"
mkdir -p "$temp/sqlite/data"
code=0
env -i PATH="$PATH" HOME="$temp/sqlite" XDG_DATA_HOME="$temp/sqlite/data" \
  GARMIN_DATA_DIR="$temp/sqlite/state" \
  "$temp/extracted/garmin" auth status --json \
  >"$temp/sqlite/status.json" 2>"$temp/sqlite/status.stderr" || code=$?
if [ "$code" -ne 0 ] || [ -s "$temp/sqlite/status.stderr" ]; then
  echo "FAIL: 'auth status --json' under an isolated data dir failed (exit $code):" >&2
  cat "$temp/sqlite/status.stderr" >&2
  cat "$temp/sqlite/status.json" >&2
  exit 1
fi
if ! grep -q '"state":"signed_out"' "$temp/sqlite/status.json"; then
  echo "FAIL: expected signed_out status from the isolated data dir." >&2
  cat "$temp/sqlite/status.json" >&2
  exit 1
fi
if [ ! -s "$temp/sqlite/state/garmin.db" ]; then
  echo "FAIL: garmin.db was not created under the isolated data dir (e_sqlite3 extraction broken?)." >&2
  exit 1
fi

echo "PASS: smoke-pack complete (rid=$rid, version=$version): published, packaged,"
echo "      checksummed, extracted; RD07 smoke and the SQLite path (R1) verified."