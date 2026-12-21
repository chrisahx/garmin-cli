#!/usr/bin/env bash
#
# smoke-no-dotnet.sh — prove the published garmin executable runs with NO .NET
# runtime present (RD07; risk R1: the native e_sqlite3 library must extract
# from the single file and work). The runtime-deps image contains the OS
# prerequisites, but no dotnet host/SDK/runtime; the container runs with
# --network none and an isolated HOME/XDG.
#
# Usage: bash scripts/smoke-no-dotnet.sh <executable> <version>
# Requires: bash, docker (Linux/macOS with the Docker daemon).
set -euo pipefail
executable=$(cd -- "$(dirname -- "${1:?executable required}")" && pwd)/$(basename -- "$1")
version=${2:?version required}
docker run --rm --network none \
  --mount "type=bind,src=$executable,dst=/bundle/garmin,readonly" \
  --env EXPECTED_VERSION="$version" \
  --entrypoint /bin/bash mcr.microsoft.com/dotnet/runtime-deps:10.0-noble -euc '
    ! command -v dotnet
    export HOME=/tmp/garmin-user XDG_DATA_HOME=/tmp/garmin-user/data
    mkdir -p "$XDG_DATA_HOME"
    cd "$HOME"
    test "$(/bundle/garmin --version)" = "$EXPECTED_VERSION"
    /bundle/garmin --help | grep -q activities
    /bundle/garmin auth status --json > status.json
    grep -q "\"state\":\"signed_out\"" status.json
    # R1: the database was created with no dotnet runtime present — e_sqlite3
    # was bundled into the single file and extracted at runtime.
    test -s "$XDG_DATA_HOME/garmin-cli/garmin.db"
    code=0
    /bundle/garmin activities list --json > error.json || code=$?
    test "$code" = 3
    grep -q "\"code\":\"auth_required\"" error.json
  '