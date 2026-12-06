# Compatibility and known limitations

## v0.9.2

With BossMod Reborn 7.5.8.13 and AnoMech 0.5.2.0 on Dalamud API 15, the ten offline groups and all 14 installed compatibility groups passed. A brief owner live check connected Diamond Dust, UCoB P5 Exaflares, Ultimate Predation and Ultimate Suppression to their native BossMod modules with no compatibility errors and native guidance shown, and unsupported Tele-trouncing stayed blocked. That was not a full role or strategy sweep; the limitations below still apply. Two native changes are worth knowing: BossMod now activates an AI-hints-only P5Preposition component when UCoB enters P5, and its Ultimate Predation prediction waits for animation events from Garuda, Ifrit, Titan and Ultima Weapon. BossMod Reborn 7.5.8.11 and older are not supported by this release.

BossMod Reborn 7.5.8.14 is also supported by v0.9.2 without changes. With AnoMech 0.5.2.0 on Dalamud API 15, the ten offline groups and all 14 installed compatibility groups passed against 7.5.8.14 (December 1, 2026); no signatures or guarded method bodies changed, so the reviewed fingerprints were left as they are. A live check followed on December 1, 2026: on Dalamud 15.0.4.1 and then 15.0.4.2 (both API 15), two Crystallize Time runs as M2 (Blue Ice, then Red Ice east claw; NA priority / 7-1 Akh Morn) connected to BossMod's native FRU module, applied the simulation's debuffs once, completed successfully and cleaned up, with no compatibility issues in any group. The owner reported the guidance looked consistent with NAUR, but these two runs are not a full Crystallize Time role or debuff sweep, so the Crystallize Time limitation below still applies. A fresh build against Dalamud 15.0.4.2 also compiled without warnings and passed the same offline groups; the released v0.9.2 DLL is unchanged.

BossMod Reborn 7.5.8.15 is also supported by v0.9.2 without changes. Upstream, this release ("Core fix ups and post-ARR module fixes") changed BossModule hint caching and drawing, an AIManager early return when BossMod AI is off, StateMachine timer text, ActorState performance and incoming-effect bookkeeping, and minor UWU and UCoB components outside the covered scenarios. None of these touch the members SimBridge relies on; FRU modules, BossModuleManager, WorldState and PartyRolesConfig did not change. With AnoMech 0.5.2.0, the ten offline groups and all 14 installed compatibility groups passed against 7.5.8.15 with no fingerprint changes. On December 6, 2026, on Dalamud 15.0.4.2, an owner live check connected Diamond Dust and Ultimate Suppression to their native BossMod modules, kept unsupported Tele-trouncing blocked, and cleaned up after each attempt with no compatibility issues. This was a module-loading check, not a mechanic or strategy sweep.

## v0.9.1

With BossMod Reborn 7.5.8.11 on Dalamud API 15, all 14 compatibility groups passed offline on AnoMech 0.5.1.0 and 0.5.2.0. On 0.5.2.0, live checks covered Diamond Dust (M2), the opening of Ultimate Suppression through a failed attempt, a complete P5 Exaflares run, unsupported Tele-trouncing across restart, and Crystallize Time (M2, Red Aero east) through rewind and completion. Other role and strategy combinations retain the limitations documented below.

## v0.9.0 candidate

The 0.9.0.0 Windows assembly passed ten offline groups and fourteen installed compatibility groups on BossMod Reborn 7.5.8.10 and 7.5.8.11 with AnoMech 0.5.1.0 and Dalamud 15.0.4.1 (API 15). The existing 324 member contracts include the two UWU scenarios and UCoB P5 Exaflares. Private gameplay coverage includes Predation, Suppression, Exaflares and a supported-to-unsupported simulation transition. Role and strategy variation coverage remains partial.

## First public beta reference

This document describes the **tested v0.8.0 development baseline** proposed for the first public beta. A supported scenario is not necessarily fully validated across every role, random outcome, or strategy.

## Verified environment

| Component | Version / evidence |
| --- | --- |
| SimBridge | 0.8.0.0 assembly (proposed release label `v0.8.0-beta.1`) |
| BossMod Reborn | **7.5.8.10** — live-validated on November 24, 2026 |
| BossMod Reborn | **7.5.8.9** — offline compatibility checks passed; not a complete live-validation claim |
| AnoMech | **0.5.1.0** — live-validated with BossMod 7.5.8.10 |
| Dalamud | API 15 / .NET 10 build baseline |

### Version resilience

SimBridge checks supported members and selected method behavior against **253 member contracts across 11 groups** and **39 targeted normalized method guards**, rather than relying only on an exact upstream version allowlist. The checks are evaluated on dependency changes, not every frame.

This is a compatibility safeguard, **not automatic support for every future update**. Changes in unguarded behavior or a new Dalamud API can still require investigation or a new release. When checks fail, the affected integration may be disabled or simulation protection may be unavailable. See `/simbridge status`.

## Supported FRU simulation integrations

| Encounter phase | Scenario |
| --- | --- |
| P2 | Diamond Dust |
| P2 | Light Rampant |
| P3 | Ultimate Relativity |
| P3 | Apocalypse |
| P4 | Darklit Dragonsong |
| P4 | Crystallize Time |
| P5 | Fulgent Blade |
| P5 | Paradise Regained |

BossMod's existing module decides what guidance is available. SimBridge does not add missing upstream mechanics or invent alternative player positions or automarkers.

## Known limitations

- **Diamond Dust:** one intermittent Frigid Stone AOE-versus-cone-bait guidance mismatch was observed during private installer testing (M2, NA · Partner Swap). It was not reproduced in two subsequent attempts after reinstalling. The cause is unconfirmed; reinstalling is not an established fix. Diagnostics did not capture sufficient per-target assignment detail to rule out a synchronization edge case. Follow the simulation's actual markers when guidance disagrees and report the variation. This remains an experimental-beta investigation item.
- **Crystallize Time:** tested combinations include selected Red Ice and Blue Darkness cases, but full role/debuff coverage and complete NAUR strategy parity remain unverified. An accepted rewind-position discrepancy exists. No additional markers are inserted to compensate.
- **Paradise Regained:** limited in-game validation; full variation coverage is unverified.
- **Other supported encounters:** selected configurations have been tested, but no exhaustive role/strategy certification is implied.
- **Unsupported simulations:** SimBridge tries to prevent non-supported BossMod modules from lingering **only when it can positively identify simulation actors and its protection checks succeed**. It cannot provide this protection when unloaded, disabled or incompatible.
- **Dependency reload mid-simulation:** after a relevant plugin reload, the bridge requires a new simulation and will not attach to the interrupted run midway through.
- **Native BossMod behavior:** incomplete or changed upstream hints remain upstream limitations; SimBridge does not substitute its own mechanics.
- **Real encounters:** the bridge's scenario restrictions apply only to identified AnoMech simulation actors and should not modify BossMod's normal real-fight guidance.

## Validation scope

The November 24 checkpoint reports **10/10 offline test groups** passing, plus focused live checks for supported startup/cleanup, unsupported-module isolation, idle dependency reload, in-run reload recovery, and Crystallize Time toggle/ownership cleanup.

These are the recorded checks on the specified environment, not a guarantee that every displayed visual marker or future dependency version is correct.

## Troubleshooting and reporting

Open `/simbridge status`; note the loaded plugin versions and the indicated compatibility groups. See [TROUBLESHOOTING.md](TROUBLESHOOTING.md) for a reproducible report template. Do not post logs publicly without checking for personal information.
