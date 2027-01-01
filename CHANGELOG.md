# Changelog

## 0.9.9.2

Compatibility patch for BossMod Reborn 7.5.8.40. No new simulations.

- **All 15 simulations work again.** BossMod Reborn removed its presets and reorganized its AI code. SimBridge could no longer find BossMod's AI manager where it used to read it, and the method that pauses a cooldown plan changed, so all simulations stayed paused. Both changes were reviewed.
- **The AI check reads BossMod's own source.** SimBridge still refuses to connect while BossMod's AI is on, and disconnects if it is turned on during a simulation. It now reads the same AI manager that BossMod itself asks. If that manager is missing, SimBridge reports an error and does not assume the AI is off.
- When SimBridge pauses or resumes a cooldown plan, BossMod can now tell other plugins that asked to be informed about it.
- This release needs BossMod Reborn 7.5.8.40 or newer. With older versions, all simulations stay paused.

Baseline: BossMod Reborn 7.5.8.40, AnoMech 0.5.3.0 and Dalamud API 15.

## 0.9.9.1

Compatibility patch for BossMod Reborn 7.5.8.39. No new simulations. From this version on, compatibility patches raise the fourth version number.

- **All 15 simulations work again.** BossMod Reborn now keeps its own list of the fight modules it loaded and restores any that another plugin takes out. That changed how it loads and unloads every fight. SimBridge guards both methods, so all simulations stayed paused with "behavior changed; review required". The changes were reviewed and the guard now accepts them.
- **SimBridge leaves BossMod's waiting modules alone.** During a simulation, it used to take BossMod's own waiting (pending) modules out of the list. BossMod would now put them back, on nearly every frame. SimBridge now leaves them to BossMod and only unloads a module that BossMod has loaded, with BossMod's own method.
- **SimBridge waits before it connects.** If BossMod still holds another module for the simulation, for example just after a restart, SimBridge connects once it is gone. If that takes more than 1.5 seconds, the status explains it.
- In a simulation SimBridge does not support, a module that BossMod loads late can be visible for about one frame.
- This release needs BossMod Reborn 7.5.8.39 or newer. With older versions, all simulations stay paused.

Baseline: BossMod Reborn 7.5.8.39, AnoMech 0.5.3.0 and Dalamud API 15.

## 0.9.9

Compatibility update for BossMod Reborn 7.5.8.36. No new simulations; the 15 supported simulations are unchanged.

- **FRU Ultimate Relativity, FRU Crystallize Time, TEA Limit Cut and TEA Wormhole Formation work again.** BossMod Reborn 7.5.8.36 added predictions of when damage will hit and who it will hit. That changed four methods SimBridge guards, so these simulations stayed paused with "behavior changed; review required". The changes were reviewed and the guard now accepts them. The other 11 simulations were not affected.
- With BossMod Reborn 7.5.8.35 and older, those four simulations are not accepted by this release; the other 11 are.
- New short description in the plugin installer.

Baseline: BossMod Reborn 7.5.8.36, AnoMech 0.5.3.0 and Dalamud 15.0.4.3 (API 15).

## 0.9.8

New window and a shorter freeze when a fight starts. No new simulations; the 15 supported simulations and BossMod's guidance are unchanged.

- **New window with three tabs.**
  - Main has the "Enable bridge" checkbox, the bridge status, the BossMod Reborn and AnoMech versions, and one dropdown per Ultimate fight with its simulations and their state (Ready, Paused, Waiting or Off). Each dropdown shows how many are ready even when closed, and opens by itself if something is paused. If an update pauses simulations, the window says which dependency changed.
  - Advanced has Dev mode, with the diagnostics controls and a new button that saves the same file as `/simbridge status`.
  - About has the version, a link to report a bug, the repository, this changelog and Ko-fi.
  - The window opens at its new default size and position once; you can resize it.
- **Shorter freeze the first time a fight starts in a game session.** .NET compiled BossMod's fight code at that moment. SimBridge now has it compiled in the background after the compatibility check passes. This does not run BossMod's code or change its settings. In offline measurements, the first setup of a fight went from about 0.5 to 0.6 s down to under 0.05 s. In game, the first fight after a restart (TEA Limit Cut) went from 0.22 s with an earlier test build to 0.09 s, and the next fights took under 0.04 s.
- A problem while saving the status file, opening a link or drawing the window is now reported without stopping the bridge.
- `/simbridge status` also records how long the background preparation and the last ten simulation starts took.
- More plugin installer tags: ultimate, raid, practice, bossmod and anomech.

Baseline: BossMod Reborn 7.5.8.34, AnoMech 0.5.3.0 and Dalamud 15.0.4.3 (API 15).

## 0.9.8 compatibility notes (documentation only)

Documentation only. BossMod Reborn 7.5.8.35 is supported by 0.9.8 as released. It rewrites how BossMod stores its settings and adds or fixes modules SimBridge does not use; the mechanics of the FRU, UWU, UCoB and TEA modules did not change. All ten offline test groups and all 18 installed compatibility groups passed with AnoMech 0.5.3.0, with no contract or fingerprint changes. FRU simulations run in game on this version showed no errors in Dalamud's log.

## 0.9.7

Compatibility update for BossMod Reborn 7.5.8.33. No new simulations; the 15 supported simulations are unchanged.

- **TEA Limit Cut and Wormhole Formation work again.** BossMod Reborn 7.5.8.21 added a "Use NAUR strats" option to TEA, which adds two NAUR hint components to the TEA phase setup. SimBridge guards that setup, so with BossMod 7.5.8.21 and later both TEA simulations stayed paused with "behavior changed; review required". The change was reviewed and the guard now accepts it. The other 13 simulations were not affected.
- BossMod also added NAUR options to UWU and UCoB. With NAUR off, their guidance is the same as before. With NAUR on, a few spots that depend on party roles may not match NAUR in a simulation; see COMPATIBILITY.md.
- With BossMod Reborn 7.5.8.19 and older, the two TEA simulations are not accepted by this release; the other 13 are.

Tested with BossMod Reborn 7.5.8.33, AnoMech 0.5.3.0 and Dalamud 15.0.4.3 (API 15).

## 0.9.7 compatibility notes (documentation only)

Documentation only. BossMod Reborn 7.5.8.34 is supported by 0.9.7 as released. Its changes (Chinese translations, the E10S savage module, Shadowbringers skirmishes, AI movement-mode IPC and fixes to unrelated modules) do not touch the FRU, UWU, UCoB or TEA modules or the members SimBridge relies on. All ten offline test groups and all 18 installed compatibility groups passed with AnoMech 0.5.3.0, with no contract or fingerprint changes. An in-game status check on Dalamud 15.0.4.3 showed all 18 groups clean.

## 0.9.6

Compatibility update for BossMod Reborn 7.5.8.16. No new simulations; the 15 supported simulations are unchanged.

- **Works with BossMod Reborn 7.5.8.16.** That BossMod release is a large rewrite. It moved the `/bmr` command and replaced the rotation system, so SimBridge paused every simulation with "/bmr does not expose the expected plugin instance". SimBridge now reaches BossMod through the new command handler.
- **Rotation held off with BossMod's plan pause.** During a connected simulation SimBridge pauses BossMod's plan (shown as "Paused by SimBridge during a simulation") and lifts the pause afterwards. A pause you set yourself is left alone.
- **FRU Diamond Dust.** BossMod 7.5.8.16 recalculates the safe spot after the first kick using party roles. SimBridge now supplies the simulated roles for that step too, so the spot moves in or out after the kick.
- **FRU Apocalypse with NAUR.** BossMod's new "Use NAUR strats" option picks the Darkest Dance baiter from its own setting. SimBridge sets it to the off-tank as well, so the simulation matches with NAUR on or off.
- BossMod Reborn 7.5.8.15 and older are no longer accepted; the parts SimBridge used there were removed upstream.
- A new offline check reads the installed BossMod and confirms which class registers `/bmr`, so a future move fails in testing instead of in game.

Tested with BossMod Reborn 7.5.8.16, AnoMech 0.5.3.0 and Dalamud 15.0.4.3 (API 15).

## 0.9.6 compatibility notes (documentation only)

Documentation only. BossMod Reborn 7.5.8.19 (and 7.5.8.18) is supported by 0.9.6 as released. Its changes (DMU and TOP strats, dungeon, alliance and trial fixes, and one BossMod AI soak distance in FRU Akh Morn) do not touch the members SimBridge relies on or the covered scenarios. All ten offline test groups and all 18 installed compatibility groups passed with AnoMech 0.5.3.0, with no contract or fingerprint changes. A live check on Dalamud 15.0.4.3 connected FRU P2 Light Rampant to BossMod's native FRU module, completed successfully and cleaned up afterwards.

Documentation only. BossMod Reborn 7.5.8.17 is supported by 0.9.6 as released. Its changes (DSR NAUR Wroth Flames assignments, a replay uploader, AI pathfinding terrain, UI colours and IPC timers) do not touch the FRU, UWU, UCoB or TEA modules or the members SimBridge relies on. All ten offline test groups and all 18 installed compatibility groups passed with AnoMech 0.5.3.0, with no contract or fingerprint changes. A live check on Dalamud 15.0.4.3 connected FRU P5 Fulgent Blade to BossMod's native FRU module and cleaned up afterwards.

## 0.9.5

Stability update. No new simulations; the 15 supported simulations and their compatibility checks are unchanged.

- **No more game freeze from SimBridge.** The compatibility check reads hundreds of BossMod Reborn and AnoMech methods. It ran inside the game's drawing step, which froze the game for about 1.4 seconds once after login (and again whenever BossMod or AnoMech reloaded). It now runs in the background. Until it finishes, nothing is allowed, exactly as before: the bridge stays unarmed and silent. After a cold start of the game, Dalamud's log showed no SimBridge delays, and the check took 60 ms in the background.
- **Clear message when SimBridge pauses itself.** When an update to BossMod Reborn or AnoMech changes something SimBridge relies on, SimBridge stops for safety. Entering an inn now says which update caused it, that simulations run without BossMod guidance and that real fights are unaffected, and points to `/simbridge status`. If only some simulations are paused, the usual ready notice names them.
- **Bug report form.** New GitHub issues use a short form that asks for the simulation, what happened and the `/simbridge status` file. TROUBLESHOOTING.md explains the pause message.
- The status file now records how long the compatibility check took (`CheckMilliseconds`).

Tested with BossMod Reborn 7.5.8.15, AnoMech 0.5.3.0 and Dalamud 15.0.4.2 (API 15).

## 0.9.4

New AnoMech simulations
- The Epic of Alexander (Ultimate): Limit Cut (P2 intermission) and Wormhole Formation (P3).

SimBridge now supports 15 simulations. Both additions use BossMod Reborn's native TEA guidance. AnoMech starts both simulations without Living Liquid, so SimBridge builds BossMod's TEA module with Living Liquid marked as already defeated, binds the simulated Brute Justice, Cruise Chaser and (for Wormhole) Alexander Prime, and enters the native sequence at the first Limit Cut hit or at the Wormhole Formation cast. BossMod's Limit Cut guidance reads the simulation's number markers; its Wormhole guidance uses odd west and even east with the 5/6, 7/8, 1/2 soak order, which matches AnoMech's NAUR AI.

Other changes
- The plugin installer now shows this changelog. The plugin manifest was missing the repository link that Dalamud uses to match it with the feed.
- Two compatibility groups were added for the new simulations (18 in total). The existing 16 groups are unchanged.
- AnoMech 0.5.3.0 is now the test baseline. Its changes were reviewed: the supported scenarios run the same timelines, and the existing groups pass unchanged on both 0.5.2.0 and 0.5.3.0.

Tested with BossMod Reborn 7.5.8.15, AnoMech 0.5.3.0 and Dalamud 15.0.4.2 (API 15).

## 0.9.3

New AnoMech simulations
- The Weapon's Refrain (Ultimate): P3 Titan Gaols and P4 Ultimate Annihilation.

SimBridge now supports 13 simulations. Both additions use BossMod Reborn's native UWU guidance. AnoMech's Titan Gaols has only Titan, so SimBridge builds BossMod's module with a stand-in for the absent Garuda (as it does for UCoB Exaflares) and enters at Titan's side Geocrush, so the native sequence stays aligned through Upheaval, the gaols, both Landslides and Tumult. Ultimate Annihilation enters at the Ultimate Annihilation cast.

Other changes
- The connect message no longer says BossMod rotation is temporarily disabled. Rotation is still held off during a connected simulation and restored afterwards.
- Crystallize Time was checked against NAUR for all eight debuff and side combinations; see COMPATIBILITY.md.
- Two compatibility groups were added for the new simulations (16 in total). The existing 14 groups are unchanged.

Tested with BossMod Reborn 7.5.8.15, AnoMech 0.5.2.0 and Dalamud 15.0.4.2 (API 15).

## 0.9.2 compatibility notes (documentation only)

Documentation only. BossMod Reborn 7.5.8.15 is supported by 0.9.2 as released. Its changes to BossModule, AIManager, StateMachine and ActorState were reviewed and affect only drawing, performance and AI paths that SimBridge does not use. All ten offline test groups and all 14 installed compatibility groups passed with AnoMech 0.5.2.0, with no contract or fingerprint changes. A live check on Dalamud 15.0.4.2 connected Diamond Dust and Ultimate Suppression to their native BossMod modules and kept unsupported Tele-trouncing blocked.

Documentation only. BossMod Reborn 7.5.8.14 is supported by 0.9.2 as released: all ten offline test groups and all 14 installed compatibility groups passed with AnoMech 0.5.2.0, and no compatibility checks or code changed. A live check on Dalamud 15.0.4.2 also passed: two Crystallize Time runs (M2 with Blue Ice, then M2 with Red Ice) connected to BossMod's native FRU module, applied the simulation's debuffs, completed successfully and cleaned up with no compatibility issues.

## 0.9.2

Compatibility update for BossMod Reborn 7.5.8.13, with AnoMech 0.5.2.0. BossMod Reborn 7.5.8.12 changed the module-loading method and the native UWU and UCoB modules that SimBridge checks, which made SimBridge refuse every simulation. The reviewed checks now match 7.5.8.13. BossMod Reborn 7.5.8.11 and older are no longer accepted by this release. No new simulations or features.

## 0.9.1

Restores supported simulations on AnoMech 0.5.2.0, including UCoB P5 Exaflares. Login is quiet. Entering an inn while SimBridge is ready shows one readiness message. Session checks also accept the previously tested AnoMech 0.5.1.0 layout.

## 0.9.0

New AnoMech simulations
- The Weapon's Refrain (Ultimate): Ultimate Predation and Ultimate Suppression.
- The Unending Coil of Bahamut (Ultimate): P5 Exaflares.

SimBridge now supports 11 simulations. All three additions use BossMod Reborn's native guidance.

## [0.8.0-beta.1](https://github.com/azazev/SimBridge/releases/tag/v0.8.0-beta.1) — November 25, 2026

The first public beta is based on the **v0.8.0 development baseline** validated on November 24, 2026.

### Changes compared with earlier internal builds

- Added a resilience layer that checks upstream compatibility by 253 member contracts across 11 independent groups and 39 targeted method guards.
- Improved recovery when BossMod Reborn or AnoMech disappears or reloads.
- Requires a fresh simulation after dependency replacement during an active attempt.
- Preserves module ownership and retries cleanup after certain failures.
- Keeps supported scenario activation separate from the simulation-only unsupported-module lock.
- Retains existing BossMod role assignments and native guidance; no new mechanic markers, new safe positions, altered strategies or player movement automation.
- Continues to expose `/simbridge`, `/simbridge status`, a saved enable preference and opt-in Developer Mode diagnostics.

### Supported beta scope

Eight FRU simulation integrations: Diamond Dust, Light Rampant, Ultimate Relativity, Apocalypse, Darklit Dragonsong, Crystallize Time, Fulgent Blade, and Paradise Regained.

### Validation

- Ten focused offline test groups passed.
- Live lifecycle and recovery validation completed on BossMod Reborn **7.5.8.10**, AnoMech **0.5.1.0**, Dalamud API **15**.
- Private custom-repository delivery, installer-based loading, configuration persistence and same-version uninstall/reinstall passed on the tested Windows client.
- Diamond Dust smoke testing passed for the tested attempts; one intermittent AOE-versus-cone-bait mismatch was observed and was not reproduced in two subsequent attempts. The cause remains unresolved. See [COMPATIBILITY.md](COMPATIBILITY.md).
- Full role/strategy coverage, particularly Crystallize Time and Paradise Regained, is **not** claimed. A deliberately failed attempt was counted as a functional/lifecycle test, not a successful mechanic clear.

### Packaging

The compiled baseline is `0.8.0.0` and retains the legacy `AnoBossBridge` internal file identity to preserve settings and logs. A beta label in documentation does not imply a changed DLL assembly version.

## Earlier builds

Versions **0.7.x and earlier** were internal development checkpoints, not previously published public releases. Their detailed changelogs are not provided here; do not assume release compatibility or rollback support.
