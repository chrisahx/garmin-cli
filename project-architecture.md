# Project Architecture Reference: `monta-cli`

> This document describes the architecture of [`../monta-cli`](../monta-cli) (repository `chrisahx/monta-cli`) as the reference model for this repository (`garmin-cli`), which mirrors the same solution shape. It covers the two-project split (Core as a standalone NuGet package, CLI as a consumer), the packaging/release strategy, and in depth the authentication system: SQLite credential storage, encryption-key providers per operating system, and headless operation.
>
> Sources examined: `MontaCLI.slnx`, `src/Monta.Core`, `src/Monta.Cli`, `docs/headless-auth-plan.md`, `docs/releases.md`, `RELEASE-PLAN.md`, `README.md`, `scripts/`.

---

## 1. Solution layout

```
monta-cli/
├── MontaCLI.slnx                  # solution (folder groups: /src/, /tests/)
├── global.json                    # pins .NET SDK 10.0.4xx, rollForward: latestPatch
├── MontaCLI.sln
│
├── src/
│   ├── Monta.Core/                # standalone NuGet package (library, zero NuGet deps)
│   │   ├── Monta.Core.csproj      #   PackageId=Monta.Core, packs README + LICENSE
│   │   ├── IMontaTokenProvider.cs # the auth seam
│   │   ├── MontaClient.cs         # typed API client (read + control actions)
│   │   ├── MontaAuthClient.cs     # token exchange / refresh / auth/me
│   │   ├── MontaTransport.cs      # internal HttpClient plumbing
│   │   ├── ApiErrors.cs           # HTTP → MontaApiException mapping
│   │   ├── MontaApiException.cs
│   │   └── Models/                # DTOs: Charge, ChargePoint, Pages, WalletTransaction, Authentication
│   │
│   └── Monta.Cli/                 # executable `monta` (NOT packable)
│       ├── Monta.Cli.csproj       #   IsPackable=false, AssemblyName=monta
│       ├── Program.cs             # composition root: data dir, HttpClient, signals
│       ├── CliApplication.cs      # Spectre command tree + MS DI bridge
│       ├── CliHelpProvider.cs
│       ├── Auth/                  # LocalAuth, TokenKeys, TokenCipher, FileTokenKey  ← auth system
│       ├── Commands/              # AuthCommands, ReadCommands, ControlCommands, Settings
│       ├── Output/CommandOutput.cs# human/JSON output contract + exit codes
│       ├── Storage/               # LocalStore, LocalDatabase (EF Core/SQLite), PrivateFiles,
│       │   └── Migrations/        #   UnixKeySecurity, EF migrations
│       └── Properties/PublishProfiles/Standalone.pubxml   # self-contained single-file publish
│
├── tests/Monta.Tests/             # xUnit; Cli/ + Core/ subfolders, FakeHttp, Fixtures
├── docs/                          # api-contract, cli-help-plan, headless-auth-plan, releases
├── scripts/                       # release.py, smoke-pack.sh, smoke-core.sh, smoke-no-dotnet.sh
├── install.sh                     # user-local installer (Linux/macOS)
└── skills/, .github/workflows/
```

Dependency direction is strictly one-way:

```
Monta.Cli  ──project reference──▶  Monta.Core  ──▶  (BCL only)
```

`Monta.Core` has **no NuGet dependencies at all** (plain `Microsoft.NET.Sdk` library, `net10.0`, nullable + implicit usings). Every "app-ish" dependency — Spectre.Console, Spectre.Console.Cli, Microsoft.Extensions.DependencyInjection, Microsoft.EntityFrameworkCore.Sqlite, Microsoft.EntityFrameworkCore.Design, Latchkey — lives only in `Monta.Cli`. Tests reach CLI internals via `InternalsVisibleTo Include="Monta.Tests"`.

---

## 2. `Monta.Core` — the standalone NuGet package

### 2.1 Design contract

- **The host owns everything around HTTP.** `MontaClient` and `MontaAuthClient` are constructed with a caller-supplied `HttpClient`; Core never creates one, never manages its lifetime, and never sets `BaseAddress` itself (default `https://public-api.monta.com/api/v1/`, trailing slash matters for tests).
- **The host owns tokens and persistence.** The only auth abstraction is:

  ```csharp
  public interface IMontaTokenProvider
  {
      ValueTask<string> GetAccessTokenAsync(CancellationToken cancellationToken = default);
  }
  ```

  `MontaClient` calls it before every request. Core has no knowledge of SQLite, keyrings, refresh rotation, or files — all of that is a CLI (or consumer) concern implemented behind this interface. This is what keeps the package storage-free and independently releasable.
- **Typed surface only:** records/DTOs (`MontaTokens`, `MontaApplication`, `Charge`, `ChargePoint`, `MontaPage<T>`, `WalletTransaction`, `PageRequest`, filters), one exception type (`MontaApiException` with `StatusCode`, `ErrorCode`, `RequestId`, `RetryAfter`, and `OutcomeUnknown`), and the two clients.
- **Control actions are first-class but conservative.** `StartChargeAsync`/`StopChargeAsync` validate the returned charge ID against the request ("receipt check"); transport failures on control calls throw `MontaApiException { OutcomeUnknown = true }` because the API may still have acted. Read commands never set `OutcomeUnknown`.
- **Transport details:** `System.Text.Json` with `JsonSerializerDefaults.Web`, Bearer header via `AuthenticationHeaderValue`, per-request deadline linked from `HttpClient.Timeout`, no redirects/cookies assumed (the CLI configures `HttpClientHandler` accordingly).

### 2.2 Packaging

`Monta.Core.csproj` is packable by default (`PackageId=Monta.Core`, `Version`, `Description`, `RepositoryUrl`) and packs the repo `README.md` and `LICENSE` into the nupkg root. There is no CLI artifact in the package.

**Distribution model (deliberate):** Core is released as a GitHub Release asset (`core-vX.Y.Z` tag) containing `Monta.Core.X.Y.Z.nupkg`, **not** auto-pushed to NuGet.org. Consumers add it from a local folder:

```sh
dotnet add package Monta.Core --version <VERSION> --source ./packages
```

`scripts/smoke-core.sh` proves standalone-ness on every release: it `dotnet pack`s only Core, creates a fresh console app in a temp dir with an isolated `NUGET_PACKAGES` cache and a source dir containing *only* the nupkg, restores, and runs a program that implements `IMontaTokenProvider` with a mock token and a fake `HttpMessageHandler`. If Core accidentally pulled in CLI code or unexpected dependencies, this check fails.

Versioning is independent of the CLI: `vX.Y.Z` tags release the CLI, `core-vX.Y.Z` tags release the package, and Core releases are always marked `latest=false` so they never hijack the CLI installer's "latest".

---

## 3. `Monta.Cli` — the executable

### 3.1 Project setup

- `OutputType=Exe`, `AssemblyName=monta`, `IsPackable=false` — the CLI is **not** distributed as a NuGet tool. It ships as self-contained single-file binaries per RID (`Standalone.pubxml`: `SelfContained`, `PublishSingleFile`, `IncludeNativeLibrariesForSelfExtract`, no trimming, no AOT — EF Core, migrations, command binding and credential integration must stay intact). Six RIDs: linux/macos/windows × x64/arm64, installed via a bash `install.sh` (Linux/macOS) or ZIP (Windows); end users need no .NET runtime.
- Runtime dependencies: `Spectre.Console.Cli` (commands), `Microsoft.Extensions.DependencyInjection` (DI, bridged to Spectre by a tiny `ITypeRegistrar`/`ITypeResolver` in `CliApplication`), `Microsoft.EntityFrameworkCore.Sqlite` + `Design` (local credential store), `Latchkey` (OS credential-store access).

### 3.2 `Program.cs` — composition root

Everything platform/host-dependent is resolved here and injected; nothing below reads the environment implicitly:

1. **Data directory:** `MONTA_DATA_DIR` if set and non-empty; else `%LOCALAPPDATA%\monta-cli` / `~/Library/Application Support/monta-cli` (via `SpecialFolder.LocalApplicationData`, with a `~/.local/share` fallback on Unix).
2. **HttpClient:** shared singleton, `AllowAutoRedirect=false`, `UseCookies=false`, 15 s timeout.
3. **Interactivity:** `!Console.IsInputRedirected && !Console.IsOutputRedirected`.
4. **Injection style:** `Func<string,string?>` for environment lookups and `TimeProvider.System` for the clock, so tests substitute both. Ctrl+C maps to a cancellation token.

### 3.3 `CliApplication.RunAsync` — wiring and command tree

Builds a `ServiceCollection`:

| Service | Role |
| --- | --- |
| `HttpClient` | shared transport |
| `Func<string,string?>` | environment access seam |
| `TimeProvider` | clock seam |
| `LocalStore(storageDirectory)` | SQLite + lock owner |
| `CommandOutput` | human/JSON rendering + exit codes |
| `MontaAuthClient` | token exchange endpoints (from Core) |
| `LocalAuth` | **the token provider**; also registered as `IMontaTokenProvider` |
| `MontaClient` | typed API client (from Core) |
| `ControlAction` | confirm → execute → verify → save pointer for start/stop |

An optional `INativeTokenStore` constructor parameter exists solely so tests can inject a fake keyring; production uses the real Latchkey-backed store.

Commands: `auth login|status|me|logout`, `charge-points list|get`, `charges list|get|consumption|start|stop`, `wallet transactions`. A global `--json` flag (stripped before Spectre sees the args) switches the whole app to a machine contract:

- Success → one JSON object `{ "data": ... }` on stdout, no ANSI, no prompts.
- Failure → `{ "error": { code, message, ...optional fields } }`.
- Exit codes: `0` success, `1` transport/local/unexpected, `2` invalid arguments or unconfirmed action, `3` authentication/permission failure, `4` control action outcome unknown.

### 3.4 Control-action flow (why it matters to storage)

`start`/`stop` require explicit confirmation (`--yes` in JSON/noninteractive mode, interactive prompt otherwise). After a successful call the CLI saves a **recovery pointer** (`LatestCharges` table) and re-reads the charge to report observed state. The pointer is skipped in stateless mode (`MONTA_ACCESS_TOKEN`) — see §4.6.

---

## 4. The authentication system (the core of the design)

**Principle: Core provides endpoints; the CLI owns secret lifecycle.** `LocalAuth` (CLI-side) implements Core's `IMontaTokenProvider`, so `MontaClient` transparently gets fresh tokens on every call without knowing where they live.

### 4.1 Login flow (`monta auth login`)

1. Refuse if `MONTA_ACCESS_TOKEN` is set (must unset first — mixing modes is an error, not a silent override).
2. Take the **state lock** (`state.lock` file, see §4.7), open/migrate the SQLite DB.
3. Refuse if a `KeyCleanups` row exists (a previous logout removed credentials but failed to delete the key; that cleanup must finish first).
4. **Resolve the encryption key *before* touching the network** (so a local storage failure doesn't burn remote credentials):
   - Existing credential row → load the key **recorded for that row** and test-decrypt the stored blob. Never invent a new key, never fall back because a vault is locked.
   - New login → `TokenKeys.Select()` picks a provider (§4.3).
5. Exchange `clientId`/`clientSecret` via `MontaAuthClient.GetTokenAsync` (POST `auth/token`). Client ID/secret come from `MONTA_CLIENT_ID`/`MONTA_CLIENT_SECRET` env vars, or interactive hidden prompts — **noninteractive mode without those vars fails**; the CLI never prompts under `--json`.
6. Validate the token set is usable (both tokens present, both expiries in the future), encrypt it, upsert the single `Credentials` row **including the key provider** in the same `SaveChanges`, wipe stale `LatestCharges` pointers, save.
7. Zeroize the key buffer (`CryptographicOperations.ZeroMemory`) in `finally`; never print key material.

First login with file-backed keys emits a one-time structured warning (`file_key_storage`) — human text or JSON `data.warnings` — stating the weaker protection of permission-protected keys vs. an OS vault.

### 4.2 Encryption scheme (`TokenCipher`)

- **AES-GCM**, 256-bit key, fresh 12-byte random nonce per encryption, 16-byte tag.
- Blob layout: `nonce (12) | tag (16) | ciphertext` stored as a SQLite `BLOB`.
- **AAD/purpose binding:** the literal `"Monta.Cli tokens v1"` is passed as additional authenticated data, so blobs can't be transplanted into other contexts/formats.
- Plaintext is the JSON serialization of `MontaTokens` (`AccessToken`, `RefreshToken`, both expiration timestamps, optional app/user IDs) and is zeroized after use.
- SQLite itself is **not** encrypted — only the token blob is. The DB holds non-secret metadata (provider discriminator, expiry is inside the blob, refresh flag, recovery pointer).

### 4.3 Key providers (`TokenKeys`, `KeyProvider` enum)

| Provider | Value | Source | Deleted on logout? |
| --- | --- | --- | --- |
| `External` | 1 | `MONTA_ENCRYPTION_KEY` env var, base64 of a random 32-byte key | **Never** (CLI-managed keys only) |
| `Native` | 0 | OS credential store via **Latchkey** (`LatchkeyFactory.Create("com.github.chrisahx.monta-cli")`, entry `token-encryption-v1`): Windows Credential Manager, macOS Keychain, Linux Secret Service (D-Bus/libsecret) | Yes |
| `File` | 2 | Private key file generated by the CLI (see §4.4) | Yes |

Selection for a **new** login (`TokenKeys.Select()`), in order:

1. `MONTA_ENCRYPTION_KEY` set → must be valid (32 bytes after base64); invalid fails hard, **no fallback**.
2. A file key already exists (from an interrupted first login) → reuse it; never silently replace orphans.
3. Try **Native**: generate 32 random bytes, write to the OS store, **read back and compare** (fixed-time) before accepting.
4. Native store unavailable/erroring → **fall back to a File key** and warn.

An **existing** login always uses its recorded provider — the DB column `Credentials.KeyProvider` is the single source of truth (persisted together with the tokens; it was migrated from a boolean `ExternalKey` so pre-existing installs kept working). No automatic provider migration or rotation; switching requires logout/login.

### 4.4 File-backed keys (`FileTokenKey`) — the headless path

Location (key deliberately stored **outside** the data directory, in the *configuration* tree):

| OS | Database | Key file |
| --- | --- | --- |
| Linux | `$XDG_DATA_HOME`/`~/.local/share/monta-cli/monta.db` | `$XDG_CONFIG_HOME`/`~/.config/monta-cli/keys/<store-id>.key` (XDG vars honored only when absolute) |
| macOS | `~/Library/Application Support/monta-cli/monta.db` | `SpecialFolder.ApplicationData`/`monta-cli/keys/<store-id>.key` |
| Windows | `%LOCALAPPDATA%\monta-cli\monta.db` | `%APPDATA%\monta-cli\keys\<store-id>.key` |

`MONTA_DATA_DIR` overrides the database location. `<store-id>` is the lowercase hex SHA-256 of the **canonicalized** (symlink-resolved, case-normalized on Windows) database path — a non-secret namespacing so separate data stores never share or delete each other's keys, and moving the DB changes the expected filename (documented restore procedure).

Hardening applied on creation and on every load:

- Directory `0700` (`rwx` owner-only), key file `0600` (`rw` owner-only), created **exclusively** (`CreateNew`, no clobber) with private permissions from the outset and flushed to disk before use.
- **Symlink/reparse-point rejection at every path component** (`RejectAncestorLinks` + per-component `LinkTarget` checks) — the key path must not be linkable.
- Linux/macOS load opens via raw `libc open()` with **`O_NONBLOCK`** (a planted FIFO can't hang the CLI) **and `O_NOFOLLOW`** (no link swaps); on macOS the arch-appropriate `lstat`/`lstat$INODE64` entry point is chosen.
- `UnixKeySecurity.Validate` (P/Invoke into libc: `statx` on Linux, `lstat` on macOS, `geteuid`) requires: owner == effective UID, **exact** mode bits (dir `040700`, file `0100600`), regular-file type, and **link count == 1** (no hard links).
- Windows validates the ACL instead: access rules protected (no inheritance), owner == current user, and no `Allow` rule for any other principal (`ValidateWindows`); files/directories are created through `FileSecurity`/`DirectorySecurity` restricted to the current user (`PrivateFiles.RestrictWindows`).
- Only Linux, macOS and Windows are supported; anything else throws `PlatformNotSupportedException`.

### 4.5 How it behaves per OS and on headless systems

- **Desktop Windows / macOS:** Latchkey transparently uses Credential Manager / Keychain. Login just works; note the OS may still show a keyring-unlock dialog.
- **Desktop Linux with a Secret Service session:** Latchkey uses libsecret/Secret Service (GNOME Keyring, KWallet...).
- **Headless Linux (no D-Bus session, no Secret Service, containers, SSH-only hosts):** the native store throws → the CLI **automatically falls back to the generated 0600 file key** and emits the `file_key_storage` warning. This is the whole point of the design: *`monta auth login` works on a headless box with zero key setup, no exported environment variables and no libsecret requirement.* All later invocations just load the recorded file key. Trade-off (documented, warned): the key is protected only by filesystem permissions — anyone who obtains both the key file and the database can decrypt the tokens; same-user compromise defeats either provider (full-disk encryption recommended).
- **Secret-manager workflows:** `MONTA_ENCRYPTION_KEY` lets an external manager supply the key at login time (advanced; invalid values fail, and the original key must be kept for later commands). `MONTA_ACCESS_TOKEN` is fully stateless — no DB writes, no key file, no native-store access, no refresh (caller swaps tokens on expiry).

### 4.6 Token use and refresh (`GetAccessTokenAsync`)

Per API call, under the state lock:

1. `MONTA_ACCESS_TOKEN` set → return it verbatim (stateless short-circuit).
2. No `Credentials` row → `LoginRequiredException` (exit code 3, "run `monta auth login` or set `MONTA_ACCESS_TOKEN`").
3. Load recorded provider's key → decrypt → if access token valid for **> 1 more minute**, return it.
4. Otherwise **refresh** with a crash-safe protocol around single-use refresh tokens:
   - `RefreshPending` flag persisted **before** the network call. If the process dies or the response is lost, the next invocation sees the flag and demands re-login — **a potentially-consumed refresh token is never replayed**.
   - HTTP 429 during refresh → the token was *not* rotated: clear the flag and surface the rate limit.
   - Any other API failure → `LoginRequiredException` ("refresh was not replayed").
   - Success → re-encrypt the new token pair, clear the flag, save.

Key buffers are zeroized in `finally` on every path. `auth status` reports `state` ∈ {`environment`, `signed_out`, `local`, `refresh_required`, `login_required`}, expiries, `keyProvider`, and the saved recovery pointer — without calling the API.

### 4.7 SQLite storage layer (`LocalStore`, `LocalDatabase`)

- **One database file per data directory** (`monta.db`), accessed through EF Core with a design-time factory (migrations are compiled into the CLI; `MigrateAsync` runs on every open **under the state lock**, including first creation). Connection pooling disabled, 5 s command timeout — short-lived CLI process semantics.
- **Schema** (2 migrations: `InitialState`, `KeyProviders`):
  - `Credentials` (single row, Id=1): `EncryptedTokens BLOB`, `RefreshPending BOOL`, `KeyProvider INT`.
  - `LatestCharges` (single row, Id=1): recovery pointer `ChargeId`/`ChargePointId` from the last start.
  - `KeyCleanups` (optional row, Id=1): pending key-deletion intent, `KeyProvider`.
- **All key operations happen under the DB state lock**, so key creation/deletion is serialized across concurrent CLI invocations.
- **Logout protocol:** under the lock, delete the credential row *and* insert a `KeyCleanup` row for Native/File providers **in the same `SaveChanges`** (External keys are never deleted). Then attempt the key deletion; on success remove the cleanup row. If deletion fails, credentials are gone but the cleanup row persists → login is blocked ("retry `monta auth logout` to finish key cleanup") until the vault/directory issue is fixed. Nothing claims secure erasure or remote revocation.

### 4.8 File-locking and file-creation helpers

- `LocalStore.LockAsync`: opens `state.lock` with `FileShare.None` (an OS-level advisory lock that works cross-process on all three OSes), retrying every 100 ms for up to 20 s, cancellable.
- `PrivateFiles`: shared creation policy for all CLI-owned state — directories with owner-only modes (`0700` on Unix; current-user-only protected ACLs on Windows), files `0600`/owner-only, and `RejectLink` on every path. The lock, the DB, and (via dedicated code in `FileTokenKey`) the key file all go through these helpers or stricter variants.

---

## 5. Environment variables (complete list)

| Variable | Effect |
| --- | --- |
| `MONTA_DATA_DIR` | Override the state directory (DB + lock live here; key file does **not** follow it, it's derived from its path) |
| `MONTA_CLIENT_ID` / `MONTA_CLIENT_SECRET` | Noninteractive login credentials (otherwise hidden prompts; refused under `--json`) |
| `MONTA_ACCESS_TOKEN` | Stateless mode: use this token, never touch/refresh local state; blocks login |
| `MONTA_ENCRYPTION_KEY` | Base64 32-byte external key for a **new** login; invalid = hard failure; never auto-deleted |
| `XDG_CONFIG_HOME` | Linux config root for the file key (only when absolute) |

---

## 6. Key architectural takeaways (for building `GarminCLI` the same way)

1. **Two projects, one direction:** a zero-dependency Core NuGet with a typed client + `IMontaTokenProvider` seam; a packable=false CLI exe that owns tokens, storage and UX. The package stays independently testable/releaseable (`smoke-core.sh` restores it into an isolated consumer with a mock provider).
2. **Auth is CLI-only by design.** Core never touches SQLite/keyrings; the CLI implements the provider interface and can be swapped wholesale (stateless env token vs. local store) without the client knowing.
3. **Never store plaintext secrets; encrypt at rest with AES-GCM + AAD purpose binding**, and treat the DB as untrusted-by-default storage.
4. **Key providers are explicit and recorded** (`Native`/`External`/`File` in the schema) — no inference from availability; existing logins pin their provider; only *new* logins may fall back (Native → File, with a warning).
5. **Headless-friendliness is a first-class requirement:** automatic file-key fallback, no libsecret/D-Bus requirement, no prompts in JSON mode, env-var paths for automation, and precise failure guidance ("restore the original key or logout/login") instead of silent regeneration.
6. **Crash-safety everywhere:** state lock serializes key/DB access; `RefreshPending` prevents refresh-token replay; `KeyCleanups` makes logout's key deletion retryable; exclusive creation + flush-to-disk for keys; symlink/hard-link/permission validation on Unix and ACL validation on Windows.
7. **Distribution split:** CLI = self-contained single-file binaries + bash installer (no .NET prerequisite, no NuGet tool); Core = versioned `.nupkg` on separate `core-v*` GitHub releases, independent version lines.