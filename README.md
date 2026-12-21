# garmin-cli

A CLI application and standalone .NET library for fetching Garmin data through the
Garmin Connect Personal API.

The repository contains two projects with a strictly one-way dependency (CLI → Core → BCL):

- **`src/Garmin.Core`** — the standalone NuGet package: a typed client for the Garmin
  Connect Personal API with **zero NuGet dependencies** (BCL only, `net10.0`). It never
  touches disk, keyrings, or token caches; the host supplies the `HttpClient` and
  implements the `IGarminTokenProvider` auth seam.
- **`src/Garmin.Cli`** — the `garmin` executable (`IsPackable=false`). It consumes Core
  via project reference and owns everything "app-ish": the Spectre.Console.Cli command
  surface, local encrypted credential storage (SQLite + AES-GCM), and JSON/human output.

Design rationale and the full architecture live in [`project-architecture.md`](project-architecture.md).

## Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) **10.0.404**, pinned by
  [`global.json`](global.json) (`rollForward: latestPatch`). Verify with
  `dotnet --version`.
- No Garmin API credentials are needed to build or test; API calls in tests and the
  smoke check are served by fakes, never the network.

## Install

The `garmin` CLI ships as a standalone executable for Linux and macOS. Install the
latest stable release with:

```bash
curl -fsSL https://raw.githubusercontent.com/chrisahx/garmin-cli/main/install.sh -o install-garmin.sh && bash install-garmin.sh
```

The installer downloads the archive for your OS and architecture, verifies it
against the release's `SHA256SUMS`, and installs the executable to
`~/.local/bin/garmin`. No sudo is invoked and your shell profile is not modified.
Rerun the same command to update to a newer release.

Pass options to the downloaded script as needed (`bash install-garmin.sh --help`
lists them):

- `--version vMAJOR.MINOR.PATCH` — install a specific release instead of the latest
  stable one.
- `--install-dir PATH` — install into a different directory instead of `~/.local/bin`.

Two environment variables are honored:

| Variable | Effect |
| --- | --- |
| `GARMIN_INSTALL_DIR` | Install directory (default `~/.local/bin`) |
| `GARMIN_REPOSITORY_URL` | Repository to download releases from (default `https://github.com/chrisahx/garmin-cli`) |

If the install directory is not on your `PATH`, the installer prints a hint — add
it to your `PATH`, then run `garmin --version` to confirm the installation.

### Windows

No installer and no .NET runtime are required: download the Windows `.zip` archive
for your platform from the [releases page](https://github.com/chrisahx/garmin-cli/releases),
extract it, and run `garmin.exe` (see [Releases](#releases) for the asset naming).

## Build and test

Run from the repository root:

```bash
dotnet build GarminCLI.slnx   # build all projects
dotnet test                   # run the xUnit test suite
```

## Garmin.Core — standalone NuGet package

Garmin.Core packs as a standalone package with no dependencies beyond the BCL:

```bash
dotnet pack src/Garmin.Core -c Release
# → src/Garmin.Core/bin/Release/Garmin.Core.<version>.nupkg
```

Consumption model: add a package reference, construct the client with a host-owned
`HttpClient` (whose `BaseAddress` targets the Garmin API) and a token provider:

```xml
<PackageReference Include="Garmin.Core" Version="0.1.0" />
```

```csharp
var client = new GarminClient(httpClient, tokenProvider); // IGarminTokenProvider
var steps = await client.GetDailyStepsAsync(startDate, endDate);
```

### Standalone-package verification

`scripts/smoke-core.sh` mechanically proves the package is standalone:

```bash
bash scripts/smoke-core.sh            # packs Core, restores it into a fresh consumer
                                      # app from a single-package source dir with an
                                      # isolated NuGet cache, builds and runs it
bash scripts/smoke-core.sh --negative # isolation self-check: a reference to a package
                                      # outside the nupkg must fail restore (exits 1 by design)
```

The smoke check creates a fresh console app in a temp directory, clears all inherited
NuGet sources, and restores **only** from the directory containing the packed nupkg.
The consumer implements `IGarminTokenProvider` with a mock token and drives a typed
client call through a fake in-process `HttpMessageHandler` (no network), asserting the
`Authorization: Bearer <mock>` header and response deserialization. It also asserts the
isolated package cache received exactly one package — any leaked dependency fails the
check. See `project-architecture.md` §2.2 for the model.

## garmin CLI usage

> **Note:** the CLI command surface is being built out domain by domain. The exact
> command and flag names are authoritative via `garmin --help`; the groups below
> describe the planned interface. All commands honor the JSON contract and exit codes
> documented here.

### Authentication

1. Create a **personal API key** at
   <https://connect.garmin.com/app/settings/personalApiToken> (shown once — store it safely).
2. Sign in with the CLI (`garmin auth login`): the key is exchanged for a bearer JWT
   (refreshing means re-exchanging the key; there is no refresh token).
3. Credentials are stored locally, encrypted at rest: the API key and the cached
   bearer token live in an AES-GCM encrypted blob inside a SQLite database, protected
   by a key held in the OS keyring (Native), a `GARMIN_ENCRYPTION_KEY` environment
   variable (External), or a permission-restricted key file (File).

API calls carry `Authorization: Bearer <token>` and `Accept: application/json` against
the default base URL `https://personal.connectapi.garmin.com`.

### Command groups

- `auth` — `login`, `status`, `logout` (credential lifecycle)
- **activities** — list/search, get, workouts, types, file download, summary range
- **health stats** — steps, stress, hydration, daily summaries (v1/v2), weight, goals,
  HR zones, MaxMet, HRV
- **sleep / wellness** — sleep, body battery, SpO2 acclimation, heart rate, nutrition,
  FitNessage
- **women's health** — cycle day view / summary
- **profile** — user settings

Start with `garmin --help` for the commands available in your build.

### Environment variables

| Variable | Effect |
| --- | --- |
| `GARMIN_DATA_DIR` | Override the state directory (database + lock; the key file does not follow) |
| `GARMIN_ACCESS_TOKEN` | Stateless mode: use the token verbatim, never touch or refresh local state; blocks `auth login` |
| `GARMIN_PERSONAL_API_KEY` | Noninteractive login key (otherwise a hidden prompt; refused under `--json` without it) |
| `GARMIN_ENCRYPTION_KEY` | Base64 32-byte external encryption key for a **new** login; invalid = hard failure; never auto-deleted |
| `GARMIN_PERSONAL_API_BASE_URL` | Base URL override (default `https://personal.connectapi.garmin.com`) |
| `XDG_CONFIG_HOME` | Linux config root for the file-based key (only honored when absolute) |

`GARMIN_ENCRYPTION_KEY` and `XDG_CONFIG_HOME` are implemented in the current tree;
the remaining variables land with the CLI auth and data commands. `garmin --help`
reflects what your build supports.

### Output contract and exit codes

A global `--json` flag switches every command to machine-readable output:

- **Success** — one JSON object `{ "data": ... }` on stdout; no ANSI colors, no prompts.
- **Failure** — `{ "error": { "code", "message", ...optional } }`.

Exit codes:

| Code | Meaning |
| --- | --- |
| `0` | Success |
| `1` | Transport, local, or unexpected failure |
| `2` | Invalid arguments (malformed dates/ids, missing required noninteractive input, unconfirmed destructive op) |
| `3` | Authentication or permission failure (including login required) |

There is deliberately no exit code `4`: the API surface is read-only.

## Releases

Two tag namespaces drive the release automation:

- **`vX.Y.Z`** — Garmin CLI GitHub Releases. A stable tag publishes a release marked
  **latest**; a prerelease tag publishes a pre-release that never becomes latest.
  Assets: six platform archives named `garmin-<version>-<os>-<arch>.tar.gz`
  (Linux/macOS) and `garmin-<version>-<os>-<arch>.zip` (Windows) — `<version>` is
  the release tag (e.g. `vX.Y.Z`), `<os>` is `linux`/`osx`, `<arch>` is
  `x64`/`arm64` — plus a `SHA256SUMS` file. Each archive contains exactly the
  executable, `LICENSE`, and `THIRD-PARTY-NOTICES.txt`.
- **`core-vX.Y.Z`** — Garmin.Core NuGet package releases, also on GitHub: the
  `Garmin.Core.<version>.nupkg` plus `SHA256SUMS`. Core releases are always
  published as non-latest so they never change what the CLI installer downloads.
  Garmin.Core is distributed through this repository's GitHub Releases only; it is
  not published to NuGet.org.

Each release carries a `SHA256SUMS` file listing the SHA-256 digest of every
artifact. Checking a download against it confirms **integrity** — the file was not
corrupted or altered in transit — but a checksum is not a signature: it does not
prove who published the release.

Continuous integration runs the test suite and formatting checks on every push and
pull request.

## License

MIT — see [LICENSE](LICENSE).
