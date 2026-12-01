# SimBridge: working notes for Claude Code

SimBridge (internal name `AnoBossBridge`, repo `azazev/SimBridge`) is a Dalamud plugin (API 15) that connects AnoMech simulations with BossMod Reborn encounter modules by reflection. Maintainer: Natanael (`azazev`), Portuguese first, English for work. He is new to Git and uses GitHub Desktop, so explain Git steps plainly.

## What it must never do

- **Never publish without the maintainer's explicit approval.** Publishing means merging to `main`, creating a tag or GitHub release, uploading release assets, and changing the live `repo.json` (Dalamud serves it from `main`, so merging a `repo.json` change pushes an update to players). Prepare everything, open a pull request, say what is left, and stop.
- **Never auto-regenerate compatibility fingerprints.** `source/Contracts.json` is fail-closed on purpose: if a guarded BossMod/AnoMech method body changes, SimBridge reports "behavior changed; review required". Only update a hash after reading the upstream diff and deciding the new behavior is safe.
- Do not commit local outputs: `release-output/`, `tooling/PrintFingerprints.dll`, `tooling/PrintFingerprints.runtimeconfig.json`, `tooling/fingerprints-*.txt`, `VALIDATION.txt`, diagnostic logs.
- Do not edit installed plugins under `%APPDATA%\XIVLauncher\installedPlugins`.

## Layout

- `source/`: plugin code. `Contracts.json` is an embedded resource (`SimBridge.Contracts.json`) with 14 compatibility groups. Per member it holds `Shapes` (reflected signatures) and `Bodies` (SHA-256 of normalized IL for guarded methods). Static constructors count as `.ctor` shapes.
- `source/tests/`: ten offline test groups. Two of them (6 and 10) read the installed BossMod Reborn assemblies.
- `plugin/`: `AnoBossBridge.json` (manifest) and `AnoBossBridge.deps.json` are tracked. `AnoBossBridge.dll` is **not** tracked (git-ignored); the build produces it.
- `tooling/`: `compile.ps1` (pinned Roslyn build), `GenerateContracts.cs`, and `Print-Fingerprints.ps1` / `PrintFingerprints.cs` (read-only helper that prints the fingerprints and constructor shapes of the installed BossMod build for review).
- `release/`: `Prepare-Distribution.ps1`, `repo.template.json`, `SOURCE_FILES.txt`, and the distribution/verification/source notes. `repo.json` at the root is the live feed.

## Build and test (Windows PowerShell, no admin)

Needs .NET SDK 10.0.100 and the 10.0.0 reference pack under `%ProgramFiles%\dotnet`. The script keeps its historical name.

```powershell
.\Build-SimBridge-v0.8.0.ps1 -BossModVersions '<installed BossMod version>'              # build + all tests, then copies the DLL into plugin\
.\Build-SimBridge-v0.8.0.ps1 -Mode ValidateOnly -BossModVersions '<version>'            # tests only, needs an existing DLL
.\Build-SimBridge-v0.8.0.ps1 -Mode BuildOnly                                             # compile only
```

The installed-assembly tests read `%APPDATA%\XIVLauncher\installedPlugins\BossModReborn\<version>`. Missing versions or failing tests are errors. Set `<version>` to what is actually installed (the default in the script is the current baseline, 7.5.8.13).

Because the DLL is not in Git and a fresh build may hash differently, `release/Prepare-Distribution.ps1` pins the SHA-256 of the DLL, manifest and deps that were verified. If you rebuild, the pinned DLL hash must be updated and reviewed before packaging.

## When BossMod Reborn updates

1. Find the new tag and diff it against the previous one (source is `github.com/FFXIV-CombatReborn/BossmodReborn`). Focus on the types listed in `Contracts.json`: `BossModule`, `BossModuleManager`, `StateMachine`, `PartyRolesConfig`, `AIManager`, and the FRU, UWU and UCOB modules. Most changes (new raids, UI) do not matter.
2. Run the `ValidateOnly` command above against the installed new version and read the failures.
3. If a guarded body or shape changed, run `tooling\Print-Fingerprints.ps1 -DotnetRoot "$env:ProgramFiles\dotnet" -BossModVersion <version>` and compare against `Contracts.json`. Explain the upstream change in the PR before touching hashes.
4. Run the full offline suite and a live smoke test (see below).
5. Record the supported version in `COMPATIBILITY.md` and `CHANGELOG.md`.

## Releasing

1. Branch, bump the version everywhere it appears (`source/AnoBossBridge.csproj`, `source/Plugin.cs` in three places, `source/tests/ContractTests.cs`, `source/tests/UiTests.cs`, `Build-SimBridge-v0.8.0.ps1`, `tooling/compile.ps1`, `plugin/AnoBossBridge.deps.json`, `plugin/AnoBossBridge.json`), and update `CHANGELOG.md`, `COMPATIBILITY.md`, `BUILDING.md`.
2. Build, run all tests, and hash the three plugin files (`Get-FileHash`). Update the pinned hashes and the source-zip name in `release/Prepare-Distribution.ps1`, and update `release/repo.template.json` (its changelog must equal the manifest changelog), `release/SOURCE.md`, README, INSTALLATION, and `release/VERIFICATION.md`.
3. Open a PR and wait for the maintainer to merge it.
4. `.\release\Prepare-Distribution.ps1 -OutputDirectory "<new empty folder>"` builds `latest.zip`, the source zip, `SHA256SUMS.txt` and draft feeds. Quote paths that contain spaces.
5. Maintainer approves, then creates the GitHub release `vX.Y.Z` (pre-release, as before) on `main` with exactly those three files: `latest.zip`, `SimBridge-vX.Y.Z-source.zip`, `SHA256SUMS.txt`. Do not rebuild the zips afterwards; their hashes change.
6. Download the published assets and verify the SHA-256 values, including the three plugin files inside `latest.zip`.
7. Open a second PR: `repo.json` (generated from `release/repo.template.json` with `LastUpdate` set to the release publication time in Unix seconds), plus `release/DISTRIBUTION.md` and `release/VERIFICATION.md`. Merging it is the publication to players, so it needs approval.

## In-game checks (the maintainer does these)

Command: `/simbridge` (`status`, `enable`, `disable`, `start`, `stop`). The status JSON shows the SimBridge version, the detected BossMod and AnoMech versions, and each compatibility group. Smoke test after changes: update through the installer, confirm the version and that all groups are clean, then start one simulation (for example UCoB Exaflares or UWU Predation) and check that BossMod guidance appears.

## Git and PR conventions

- Work on a branch, never directly on `main`. Open a PR and describe what changed, how it was verified, and what is still waiting for approval.
- Commits and PRs are authored as azazev only. Never add Co-Authored-By trailers, 'Claude-Session' lines, or 'Generated with Claude Code' footers. The project's AI-assisted disclaimer stays in the README.
- Respect CRLF in `source/Contracts.json` and keep its System.Text.Json style Unicode escapes for backtick and less-than (written as a backslash, the letter u and the digits 0060 or 003C) instead of replacing them with the plain characters.

## Known open items

- Remove the "Bossmod rotation is temporarily disabled" message shown on connect.
- Diamond Dust sometimes disagrees with BossMod.
- Crystallize Time does not yet match NAUR.
- Plugin icon is still a TODO.
- UWU Titan Gaols and Annihilation scenarios are not covered.
- BossMod Reborn 7.5.8.11 and older are intentionally not accepted by v0.9.2.
