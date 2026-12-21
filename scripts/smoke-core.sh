#!/usr/bin/env bash
#
# smoke-core.sh — mechanical proof that Garmin.Core is a standalone NuGet package
# (decision D015, mirroring the Monta smoke-core model; task T012).
#
# Positive mode (default, TC01):
#   1. dotnet pack src/Garmin.Core -c Release into a temp workspace.
#   2. Fresh console app (dotnet new console) in the temp workspace with an isolated
#      NUGET_PACKAGES cache, a NuGet.config that clears every inherited source and
#      adds ONLY the directory containing the produced nupkg, and a restore forced
#      to that single --source.
#   3. Restore/build/run a consumer program that implements IGarminTokenProvider
#      with a mock token and a fake in-process HttpMessageHandler (no network):
#      it drives GetDailyStepsAsync and asserts the request carried
#      `Authorization: Bearer <mock>` and the response deserialized.
#   4. Assert the isolated package cache received exactly one package (Garmin.Core);
#      any other entry means the package leaked dependencies (AC2).
#   Exit 0 with a PASS summary; any leak, wrong auth header, or deserialization
#   mismatch exits non-zero with diagnostics.
#
# Negative self-check mode (--negative, TC02):
#   The same pipeline, except the consumer additionally references
#   Garmin.Core.LeakProbe 9.9.9, a package that exists only OUTSIDE the single
#   local source. Restore must fail (NU1101, searched sources: the local dir only)
#   and the script exits non-zero with diagnostics — demonstrating that anything
#   outside the packed nupkg cannot be resolved. Non-zero exit is BY DESIGN in
#   this mode; it is the recorded evidence for TC02.
#
# Optional --version X.Y.Z packs Garmin.Core at that version instead of the csproj
# version (passed through to the internal dotnet pack), so release-core.yml can prove
# an independent consumer verifies the actual released package (RD08). Default and
# --negative behavior are unchanged.
#
# Usage: bash scripts/smoke-core.sh [--version X.Y.Z] [--negative]
# Requires: bash, dotnet SDK pinned by global.json, standard coreutils.
# Portable to Linux and macOS (no GNU-only tools; bash 3.2 compatible).

set -euo pipefail

MODE="positive"
PACK_VERSION=""
usage() {
    echo "usage: $0 [--version X.Y.Z] [--negative]" >&2
    exit 2
}
while [ "$#" -gt 0 ]; do
    case "$1" in
        --negative)
            MODE="negative"
            shift
            ;;
        --version)
            if [ "$#" -lt 2 ] || [ -z "$2" ]; then
                usage
            fi
            PACK_VERSION="$2"
            shift 2
            ;;
        *)
            usage
            ;;
    esac
done

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CORE_PROJECT="$REPO_ROOT/src/Garmin.Core/Garmin.Core.csproj"

WORKSPACE="$(mktemp -d "${TMPDIR:-/tmp}/garmin-smoke-core.XXXXXX")"
cleanup() {
    rm -rf "$WORKSPACE"
}
trap cleanup EXIT

# Isolated NuGet package cache for every dotnet invocation (pack, restore, build, run).
export NUGET_PACKAGES="$WORKSPACE/packages"
# Pin the consumer workspace to the repository's SDK (global.json), so the whole
# smoke check runs on one deterministic SDK regardless of the caller's cwd.
cp "$REPO_ROOT/global.json" "$WORKSPACE/global.json"

SOURCE_DIR="$WORKSPACE/nuget-source"
CONSUMER_DIR="$WORKSPACE/consumer"
CONSUMER_PROJECT="$CONSUMER_DIR/consumer.csproj"
# A package id that exists nowhere (not in the source dir, not on nuget.org). Used
# only by --negative to prove that resolution is confined to the single local source.
LEAK_PACKAGE_ID="Garmin.Core.LeakProbe"
LEAK_PACKAGE_VERSION="9.9.9"

fail() {
    echo "FAIL: $*" >&2
    exit 1
}

echo "== smoke-core: mode=$MODE =="

# ---------------------------------------------------------------------------
# 1. Pack Garmin.Core (Release) into the temp workspace. Run from the repo root
#    so the repository's global.json pins the SDK for this step.
# ---------------------------------------------------------------------------
echo "-- packing Garmin.Core"
cd "$REPO_ROOT"
if [ -n "$PACK_VERSION" ]; then
    dotnet pack "$CORE_PROJECT" -c Release -p:Version="$PACK_VERSION" -o "$WORKSPACE/pkg" >/dev/null
else
    dotnet pack "$CORE_PROJECT" -c Release -o "$WORKSPACE/pkg" >/dev/null
fi

shopt -s nullglob
packed_nupkgs=("$WORKSPACE"/pkg/Garmin.Core.*.nupkg)
shopt -u nullglob
[ "${#packed_nupkgs[@]}" -eq 1 ] || fail "expected exactly one Garmin.Core nupkg, found ${#packed_nupkgs[@]}"
NUPKG="${packed_nupkgs[0]}"

# Derive the packed version from the nupkg file name (Garmin.Core.<version>.nupkg).
PACKAGE_VERSION="${NUPKG##*/}"
PACKAGE_VERSION="${PACKAGE_VERSION#Garmin.Core.}"
PACKAGE_VERSION="${PACKAGE_VERSION%.nupkg}"
[ -n "$PACKAGE_VERSION" ] || fail "could not derive package version from $NUPKG"
echo "-- packed $(basename "$NUPKG")"

# ---------------------------------------------------------------------------
# 2. Single-package source directory containing ONLY the produced nupkg.
# ---------------------------------------------------------------------------
mkdir -p "$SOURCE_DIR"
cp "$NUPKG" "$SOURCE_DIR/"
shopt -s nullglob
source_files=("$SOURCE_DIR"/*)
shopt -u nullglob
[ "${#source_files[@]}" -eq 1 ] || fail "nuget-source must contain exactly one file, found ${#source_files[@]}"

# ---------------------------------------------------------------------------
# 3. Fresh console app wired to the single source and the isolated cache.
# ---------------------------------------------------------------------------
echo "-- creating fresh consumer app"
dotnet new console -o "$CONSUMER_DIR" --framework net10.0 >/dev/null
cd "$CONSUMER_DIR"

# NuGet.config at the consumer level clears every inherited source (user/machine
# level, e.g. nuget.org) and adds only the local single-package source. NuGet
# discovers config files from the project directory upward, so this file governs
# the restore regardless of the caller's cwd.
cat > "$CONSUMER_DIR/NuGet.config" <<EOF
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local-smoke" value="$SOURCE_DIR" />
  </packageSources>
</configuration>
EOF

# Reference the packed version of Garmin.Core (and, in negative mode, a probe
# package that exists only outside the source dir). Inserted before </Project>
# with awk (POSIX; portable across Linux and macOS).
package_references="  <ItemGroup>
    <PackageReference Include=\"Garmin.Core\" Version=\"$PACKAGE_VERSION\" />"
if [ "$MODE" = "negative" ]; then
    package_references="$package_references
    <PackageReference Include=\"$LEAK_PACKAGE_ID\" Version=\"$LEAK_PACKAGE_VERSION\" />"
fi
package_references="$package_references
  </ItemGroup>"
SMOKE_PACKAGE_REFERENCES="$package_references" awk '
    !inserted && /<\/Project>/ {
        print ENVIRON["SMOKE_PACKAGE_REFERENCES"]
        print ""
        inserted = 1
    }
    { print }
' "$CONSUMER_PROJECT" > "$CONSUMER_PROJECT.tmp"
mv "$CONSUMER_PROJECT.tmp" "$CONSUMER_PROJECT"

# Consumer program: mock IGarminTokenProvider + fake in-process HttpMessageHandler.
# No network I/O occurs: the handler intercepts every request.
cat > "$CONSUMER_DIR/Program.cs" <<'CSEOF'
using System.Net;
using System.Text;
using Garmin.Core;
using Garmin.Core.Models;

const string MockToken = "smoke-mock-bearer-token";
const int ExpectedSteps = 10234;
DateOnly Day = new(2026, 1, 5);

var handler = new RecordingHandler(
    """
    [
      { "calendarDate": "2026-01-05", "totalSteps": 10234, "totalDistance": 7810, "stepGoal": 10000 }
    ]
    """);
using var httpClient = new HttpClient(handler)
{
    BaseAddress = new Uri("https://personal.connectapi.garmin.com"),
};
var client = new GarminClient(httpClient, new MockTokenProvider(MockToken));

IReadOnlyList<StepsDailyStat> stats = await client.GetDailyStepsAsync(Day, Day);

if (stats.Count != 1
    || stats[0].CalendarDate != Day
    || stats[0].TotalSteps != ExpectedSteps
    || stats[0].TotalDistance != 7810
    || stats[0].StepGoal != 10000)
{
    Console.Error.WriteLine($"FAIL: steps response did not deserialize as expected (count={stats.Count}).");
    return 1;
}

if (handler.LastMethod != HttpMethod.Get
    || handler.LastPath != $"/usersummary-service/stats/steps/daily/{Day:yyyy-MM-dd}/{Day:yyyy-MM-dd}")
{
    Console.Error.WriteLine($"FAIL: unexpected request: {handler.LastMethod} {handler.LastPath}.");
    return 1;
}

if (handler.LastAuthorization != "Bearer " + MockToken)
{
    Console.Error.WriteLine($"FAIL: unexpected Authorization header: '{handler.LastAuthorization}' (expected 'Bearer {MockToken}').");
    return 1;
}

if (handler.LastAccept != "application/json")
{
    Console.Error.WriteLine($"FAIL: unexpected Accept header: '{handler.LastAccept}'.");
    return 1;
}

Console.WriteLine(
    $"consumer: GET {handler.LastPath} -> Authorization: {handler.LastAuthorization}, "
    + $"Accept: {handler.LastAccept}; deserialized totalSteps={stats[0].TotalSteps}");
return 0;

sealed class MockTokenProvider(string token) : IGarminTokenProvider
{
    public ValueTask<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
        => ValueTask.FromResult(token);
}

sealed class RecordingHandler(string responseJson) : HttpMessageHandler
{
    public HttpMethod? LastMethod { get; private set; }
    public string? LastPath { get; private set; }
    public string? LastAuthorization { get; private set; }
    public string? LastAccept { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        LastMethod = request.Method;
        LastPath = request.RequestUri?.AbsolutePath;
        LastAuthorization = request.Headers.Authorization?.ToString();
        LastAccept = string.Join(", ", request.Headers.Accept.Select(header => header.ToString()));
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseJson, Encoding.UTF8, "application/json"),
        });
    }
}
CSEOF

# ---------------------------------------------------------------------------
# 4. Restore from the single source only, then build and run. All consumer
#    commands run with cwd=$CONSUMER_DIR so the workspace global.json (copied
#    from the repo) pins the SDK.
# ---------------------------------------------------------------------------
echo "-- restoring (single source: $SOURCE_DIR)"
restore_log="$WORKSPACE/restore.log"
restore_status=0
dotnet restore "$CONSUMER_PROJECT" --source "$SOURCE_DIR" >"$restore_log" 2>&1 || restore_status=$?

if [ "$MODE" = "negative" ]; then
    # TC02: the leaky reference must NOT be resolvable; restore has to fail and
    # the only searched source must be the local dir.
    if [ "$restore_status" -eq 0 ]; then
        echo "FAIL: negative self-check did not fail — $LEAK_PACKAGE_ID resolved unexpectedly." >&2
        echo "Single-source isolation enforcement is BROKEN; inspect the restore output above." >&2
        cat "$restore_log" >&2
        exit 1
    fi
    if ! grep -q "NU1101" "$restore_log" || ! grep -q "$LEAK_PACKAGE_ID" "$restore_log"; then
        echo "FAIL: negative self-check failed for an unexpected reason (not NU1101 for $LEAK_PACKAGE_ID):" >&2
        cat "$restore_log" >&2
        exit 1
    fi
    {
        echo "NEGATIVE SELF-CHECK (--negative) — exit 1 is BY DESIGN (TC02 evidence)."
        echo "The consumer referenced $LEAK_PACKAGE_ID $LEAK_PACKAGE_VERSION, which exists only"
        echo "outside the single local source. Restore was confined to that source and failed:"
        grep "error NU1101" "$restore_log" | sed 's/^/  /'
        echo "Conclusion: anything outside the packed Garmin.Core nupkg cannot be resolved."
        echo "The positive mode (no probe reference) restores the same nupkg successfully."
    }
    exit 1
fi

if [ "$restore_status" -ne 0 ]; then
    echo "FAIL: restore from the single local source failed (isolation leak or packing defect):" >&2
    cat "$restore_log" >&2
    exit 1
fi

echo "-- building consumer"
build_log="$WORKSPACE/build.log"
if ! dotnet build "$CONSUMER_PROJECT" -c Release --no-restore >"$build_log" 2>&1; then
    echo "FAIL: consumer build failed:" >&2
    cat "$build_log" >&2
    exit 1
fi

echo "-- running consumer (mock token provider + fake handler, no network)"
run_log="$WORKSPACE/run.log"
run_status=0
dotnet run -c Release --no-build >"$run_log" 2>&1 || run_status=$?
cat "$run_log"
if [ "$run_status" -ne 0 ]; then
    echo "FAIL: consumer run failed (exit $run_status) — auth header, deserialization, or client contract mismatch." >&2
    exit 1
fi

# ---------------------------------------------------------------------------
# 5. Leak check: the isolated cache must contain exactly one package, Garmin.Core.
#    Garmin.Core has zero dependencies (D001), so anything else here means the
#    package pulled in something unexpected.
# ---------------------------------------------------------------------------
shopt -s nullglob
cache_entries=("$NUGET_PACKAGES"/*)
shopt -u nullglob
if [ "${#cache_entries[@]}" -ne 1 ] || [ "$(basename "${cache_entries[0]}")" != "garmin.core" ]; then
    echo "FAIL: isolated package cache contains unexpected entries (dependency leak?)." >&2
    echo "Expected exactly one: garmin.core" >&2
    if [ "${#cache_entries[@]}" -gt 0 ]; then
        for entry in "${cache_entries[@]}"; do
            echo "  $(basename "$entry")" >&2
        done
    fi
    exit 1
fi

# ---------------------------------------------------------------------------
# PASS summary.
# ---------------------------------------------------------------------------
cat <<EOF

============================================================
PASS: Garmin.Core standalone package smoke check (mode=$MODE)
  package        : Garmin.Core $PACKAGE_VERSION ($(basename "$NUPKG"))
  source dir     : $SOURCE_DIR (contains only the nupkg)
  package cache  : isolated; restored exactly one package (garmin.core)
  consumer       : fresh console app (net10.0), mock IGarminTokenProvider,
                   fake in-process HttpMessageHandler (no network)
  verified       : Authorization: Bearer <mock> on GET
                   /usersummary-service/stats/steps/daily/2026-01-05/2026-01-05;
                   steps response deserialized (totalSteps=10234)
  cleanup        : temp workspace $WORKSPACE removed
============================================================
EOF
