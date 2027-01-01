# Compatibility and known limitations

## v0.9.9.2

Compatibility patch for BossMod Reborn 7.5.8.40 (tag commit 4be4715459c959cec85adc2e4897650bd5030f8a). The ten offline groups and all 18 installed compatibility groups pass with BossMod Reborn 7.5.8.40 and AnoMech 0.5.3.0. One guarded field path and one reviewed fingerprint changed, both in the core Activation group, so BossMod Reborn 7.5.8.39 and older are not accepted by this release.

Guarded members reviewed (7.5.8.39...7.5.8.40, 20 commits, 189 files):
- `PluginCommands.ai`: removed. BossMod Reborn dropped its presets, so the `/bmr` command class no longer needs the AI manager. SimBridge now reads the public static `AIManager.Instance`, which BossMod sets when it creates the manager and clears when it disposes it. `AIManager.Beh` is unchanged: it is null while the AI is off, and the manager does nothing without it.
- `PlanManager.set_PlanSuspended`: now also raises `PlannedActionsChanged` when the value really changes. The rest of the setter is the same. Upstream, only BossMod's IPC provider listens to it; it queues a message for plugins that subscribed and sends it later, with errors caught.

Accepting the fingerprint alone was not enough: without the new field path, every simulation would fail when it connects. A missing AI manager is an error and never counts as "AI off". A new installed-assembly test checks AI off, on and missing, and plan pause and resume, against BossMod's real classes.

Guidance changes in supported FRU simulations come from BossMod Reborn itself, and SimBridge leaves them as they are:
- Light Rampant: no stack hint for players baiting Luminous Hammer, no banish hint for players soaking the center tower, and Holy Light bursts are marked as dangerous later.
- Crystallize Time: Maelstroms are marked as dangerous only in their last 4.5 seconds.

Other changes: no file of the TEA, UWU or UCoB modules changed. The rest is a new IPC interface, reworked Dragonsong's Reprise and M12S modules (not supported by SimBridge), AI and cooldown plan settings, fixes in other fights and translations.

Owner live check on January 1, 2027, with the v0.9.9.2 development build:
- `/simbridge status` reported SimBridge 0.9.9.2, BossMod Reborn 7.5.8.40 and AnoMech 0.5.3.0 with all 18 groups clean (44 ms background check).
- FRU Light Rampant, FRU Crystallize Time (three runs), TEA Limit Cut (four runs), UWU Titan Gaols and UCoB P5 Exaflares were run, and the owner reported that the modules worked. The status file keeps only the last ten connections, so the first run, Light Rampant, is no longer listed there; its result rests on the owner's observation.
- With BossMod's AI on, SimBridge refused Limit Cut with "Turn Bossmod AI off before enabling the bridge". The next start, 38 seconds later, connected normally.
- Listed connections took 37 ms or less, no module was left loaded or pending at the end, and Dalamud's log showed no SimBridge errors or slow-frame warnings.

## v0.9.9.1

Compatibility patch for BossMod Reborn 7.5.8.39 (tag commit 2851935a97a0774b7a75a91376ec883aa4c65d36). The ten offline groups and all 18 installed compatibility groups pass with BossMod Reborn 7.5.8.39 and AnoMech 0.5.3.0. Two reviewed fingerprints changed, both in core groups, so BossMod Reborn 7.5.8.37 and older are not accepted by this release.

Guarded methods reviewed (7.5.8.37...7.5.8.39, 11 commits, 208 files):
- `BossModuleManager.LoadModule`: adds the module to a new private list, `_ownModules`. Nothing else changed.
- `BossModuleManager.UnloadModule`: removes the module from that list. Nothing else changed.

Why accepting the fingerprints was not enough:
- `BossModuleManager.Update` now compares `_ownModules` with the loaded and pending modules. If another plugin took one out, BossMod creates it again for the same actor.
- Up to v0.9.9, SimBridge took pending modules of simulated bosses out of the list itself. Offline, against BossMod's real manager, the old behavior removed a module in 59 of 60 frames. SimBridge now never edits those lists: it leaves pending modules to BossMod and unloads loaded ones with `UnloadModule`.
- SimBridge connects only when BossMod has no other module, so it now waits, within the existing 1.5 second start window, for a module BossMod still holds for the same simulation.

BossMod Reborn also gained an integrity check. It reports modules, components and factories that come from another assembly, removes method hooks other plugins place on BossMod, and shows a window naming the plugin. SimBridge uses only BossMod's own modules and components and places no hooks. Offline, BossMod's check reported nothing with a bridge module loaded. SimBridge does not bypass, change or hide this check.

Other changes: no file of the FRU, TEA, UWU or UCoB modules changed. The rest is WTFDIG support for Dawntrail Extreme and Savage fights, read-only module registries, fixes in other fights and translations.

Owner live check on December 28, 2026, with the v0.9.9.1 development build:
- `/simbridge status` reported SimBridge 0.9.9.1, BossMod Reborn 7.5.8.39 and AnoMech 0.5.3.0 with all 18 groups clean (49 ms background check).
- TEA Limit Cut connected once and UWU Ultimate Predation six times, four of those restarts within 32 seconds. SimBridge unloaded seven modules BossMod had found itself and none came back; no module was left loaded or pending at the end.
- An unsupported simulation (Tele-trouncing) was also run. The owner reported that everything worked as expected and noticed no BossMod warning about another plugin.
- Connection times were 25 ms or less, and Dalamud's log showed no SimBridge errors or slow-frame warnings. BossMod's own integrity messages do not appear in that log, so the missing warning rests on the owner's observation and the offline test.

## v0.9.9

Compatibility update for BossMod Reborn 7.5.8.36 (tag commit eeefd107636588a7d0918438088d45a226c3495d). The ten offline groups and all 18 installed compatibility groups pass with BossMod Reborn 7.5.8.36 and AnoMech 0.5.3.0 on Dalamud 15.0.4.3 (API 15). Four reviewed fingerprints changed. With BossMod Reborn 7.5.8.35 and older, the FRU Ultimate Relativity, FRU Crystallize Time, TEA Limit Cut and TEA Wormhole Formation groups report a changed body, and the other 14 groups still pass.

Guarded methods reviewed (7.5.8.35...7.5.8.36, 4 commits):
- `FRUStates.P3UltimateRelativity`: the delay before the Shockwave Pulsar state after the mechanic went from 3.5 to 3.1 seconds.
- `FRUStates.P4CrystallizeTime`: activates the new `P4CrystallizeTimeHallowedWings` component and removes it after the second Hallowed Wings. It only predicts raidwide damage.
- `TEAStates` constructor: activates `P1CascadeRaidwide`, `P2Whirlwind` and `P3MegaHoly` in phases 1 to 3. They only announce those raidwide casts.
- `LimitCut.OnEventCast`: sets the time of the next hit before adding the next bait instead of after, because baits now carry that time. The order, targets and shapes did not change.

Other changes in the covered fights:
- FRU, TEA, UWU and UCoB components gained damage predictions, and some raidwide counters became raidwide predictions. The guarded UWU and UCoB members and SimBridge's role and position inputs did not change.
- `BossModuleManager` reopens its demo module after a forced unload, and `BossModule` applies obstacle maps after the components' hints.
- `PartyRolesManager` now assigns roles when entering a duty instead of on any zone change, and updates them if a member loads late.
- Pathfinding and geometry code was simplified, and the game hooks were reorganized.

BossMod Reborn 7.5.8.37 (tag commit 0d49a80c0be5000bebde735f95d16dc5c88bea79) was reviewed in source only. Its 42 changed files are all in other fights.

Owner live check on December 24, 2026, with the v0.9.9 development build on Dalamud 15.0.4.3:
- `/simbridge status` reported SimBridge 0.9.9, BossMod Reborn 7.5.8.36 and AnoMech 0.5.3.0 with all 18 groups clean (108 ms background check).
- FRU Crystallize Time, FRU Ultimate Relativity, TEA Limit Cut and TEA Wormhole Formation each connected to BossMod's native module, and AnoMech reported all four attempts as succeeded. The owner reported that they seemed to work.
- Dalamud's log showed no errors from SimBridge or BossMod. The first fight (Crystallize Time) took 110 ms to connect, with one 137 ms slow-frame warning; the other three took 1 to 41 ms.

## v0.9.8

Window and performance update; no contract or fingerprint changes. The ten offline groups and all 18 installed compatibility groups pass with BossMod Reborn 7.5.8.34 (tag commit 2b65158d18c15c8f6f6ebc3009ed14f73a8cc824) and AnoMech 0.5.3.0 on Dalamud 15.0.4.3 (API 15). The accepted BossMod Reborn and AnoMech versions are the same as in v0.9.7.

After the compatibility check passes, SimBridge asks .NET to compile BossMod Reborn's FRU, TEA, UWU and UCoB setup code on a background thread, together with the shared code a fight start reaches (arena geometry, state machine, module loading and the replay recorder). It does not run that code. The result never affects compatibility: anything that cannot be prepared is skipped and is compiled when the fight starts, as before.

BossMod Reborn 7.5.8.35 (tag commit 12c1739e3c33bd25f737bfb4966cb24b09154a8e) is also supported by v0.9.8 without changes. With AnoMech 0.5.3.0 on Dalamud 15.0.4.3 (API 15), the ten offline groups and all 18 installed compatibility groups passed against 7.5.8.35 with no fingerprint changes. The scheduled upstream check reported the same result on GitHub on December 22, 2026.

Upstream changes reviewed (7.5.8.34...7.5.8.35, 9 commits):
- The FRU, TEA, UWU and UCoB config classes gained a storage key label. Nothing else in those modules changed.
- BossMod's settings storage was rewritten. It now saves from the draw thread shortly after a change instead of starting a background task. SimBridge's temporary party roles (Diamond Dust and Light Rampant) are set and restored within one call on that same thread, without a change event, so a normal save cannot include them. The FRU settings copy used for Apocalypse is not one of the objects BossMod saves.
- `PartyRolesConfig` moved its clean-up after loading to a new method; `Assignments` and `SlotsPerAssignment` did not change. The party state gained an alliance index.
- Other changes were Cloud of Darkness (Chaotic) positions, a Leviathan (Extreme) module, translations and fixes to unrelated modules.

In-game evidence on December 22 and 23, 2026: the owner ran FRU simulations (Diamond Dust and Crystallize Time) with the installed v0.9.8 on 7.5.8.35, and Dalamud's log showed no errors from SimBridge or BossMod and no slow-start warning from SimBridge. The other simulations were covered offline only on this version.

## v0.9.7

Compatibility update for BossMod Reborn 7.5.8.33 (tag commit 7ad6970e0e96f4c3f137933df72f69fabf62db96). The ten offline groups and all 18 installed compatibility groups pass with BossMod Reborn 7.5.8.33 and AnoMech 0.5.3.0 on Dalamud 15.0.4.3 (API 15). The only contract change is the reviewed `TEAStates` constructor fingerprint in the two TEA groups; with BossMod Reborn 7.5.8.19 and older those two groups report a changed body, and the other 16 groups still pass.

Upstream changes reviewed (7.5.8.19...7.5.8.33, 24 commits):
- TEA gained a "Use NAUR strats" option (7.5.8.21). The `TEAStates` constructor now activates `P1NaurProteans` in phase 1 and `P2NaurHints` in phase 2. Both are hint-only components that draw and add hints only when the NAUR option is on, and they react only to the phase 1 proteans and to the phase 2 Link-up, Missile Command and Super Jump casts, not to Limit Cut or Wormhole Formation. Other TEA components read renamed, NAUR-aware config properties.
- UWU and UCoB gained the same option. Their components read new NAUR-aware properties, which return the old settings when NAUR is off. No guarded UWU or UCoB member changed.
- FRU, `BossModuleManager`, `PlanManager`, `WorldState` and `PartyRolesConfig` did not change. Other changes were localization (Crowdin), the replay uploader, TOP and DSR NAUR strats, and fixes to unrelated modules.

Owner live check on December 20, 2026, with the v0.9.7 development build on Dalamud 15.0.4.3:
- `/simbridge status` reported SimBridge 0.9.7 and BossMod Reborn 7.5.8.33 with all 18 groups clean (43 ms background check).
- TEA Limit Cut connected to BossMod's native TEA module, which ran through the Limit Cut hits to the end of the intermission. AnoMech reported the attempt as succeeded, and SimBridge released the module afterwards.
- Dalamud's log showed no errors from SimBridge or BossMod. TEA Wormhole Formation was covered by the offline native-sequence test only.

Known limitation with NAUR mode in UWU and UCoB: the NAUR choices for the UWU Mesohigh east tether and Beyond Limits puddles, and for the UCoB Hatch and Liquid Hell baiter, depend on the party roles of the simulated party members, which they do not have. In simulations those spots may follow the non-NAUR defaults. Without NAUR the guidance is unchanged.

BossMod Reborn 7.5.8.34 (tag commit 2b65158d18c15c8f6f6ebc3009ed14f73a8cc824) is also supported by v0.9.7 without changes. Upstream, this release (7 commits) added Chinese translations, the E10S savage module and four Shadowbringers skirmishes, new movement-mode IPC calls with a `MovementModeOverride` in BossMod's AI config, a null check in `OpenWorldFate`, and fixes to Sastasha (Hard) and the Doomtrain trial. The FRU, UWU, UCoB and TEA modules, `BossModule`, `BossModuleManager`, `StateMachine`, `PlanManager`, `WorldState` and `PartyRolesConfig` did not change; SimBridge references `AIManager.Beh` only by its type, and the AI movement changes do not affect it. With AnoMech 0.5.3.0 on Dalamud 15.0.4.3 (API 15), the ten offline groups and all 18 installed compatibility groups passed against 7.5.8.34 with no fingerprint changes. The scheduled upstream check reported the same result on GitHub on December 21, 2026. On the same day, an owner check with the installed v0.9.7 showed BossMod Reborn 7.5.8.34 with all 18 groups clean (22 ms background check) after BossMod updated in-game; this was a status check, not a simulation run.

## v0.9.6

Compatibility update for BossMod Reborn 7.5.8.16 (tag commit 078172423ccddae143b63d073adde920d71b61f0; upstream PR #1419, "The big BMR update"). The ten offline groups and all 18 installed compatibility groups pass with BossMod Reborn 7.5.8.16 and AnoMech 0.5.3.0 on Dalamud 15.0.4.3 (API 15). BossMod Reborn 7.5.8.15 and older are not accepted.

Upstream changes reviewed before the contracts were updated:
- `/bmr` is registered by `BossMod.PluginCommands`, and `RotationModuleManager` was removed. SimBridge reads the module manager, world state, AI manager and planner from `PluginCommands` (the same instances the plugin holds) and pauses the plan with `PlanManager.Suspend` instead of the old `ForceDisable` preset. It lifts only a pause it made, and only while the pause still carries its own reason.
- `BossModuleManager.LoadModule` and `UnloadModule` only gained a quiet-logging switch.
- The FRUStates phases P2DiamondDust, P2LightRampant, P3UltimateRelativity, P4DarklitDragonsong, P4CrystallizeTime and P5FulgentBlade only add raidwide-damage marker components.
- `P2HeavenlyStrike.BuildSafeDirs` and `P2BrightHunger1.RebuildTowers` read renamed, NAUR-aware config properties; the calculations are unchanged.
- `P2DiamondDustSafespots.InitIfReady` now also sets the post-kick radius, and the kick handler calls it instead of moving the spots directly. It resolves party roles, so SimBridge supplies the simulated roles for that call too.
- FRU gained a "Use NAUR strats" option. For Apocalypse, SimBridge's configuration copy also sets the NAUR Darkest Dance baiter to the off-tank. The other forced Apocalypse settings already match NAUR's fixed values.

Owner live checks on December 13, 2026, with a development build:
- `/simbridge status` reported BossMod Reborn 7.5.8.16 with all 18 groups clean (122 ms background check).
- FRU Diamond Dust connected. The native safe spot was set at the in/out cast and recalculated right after the kick.
- UWU Ultimate Predation and UCoB P5 Exaflares connected and ran through their phases with BossMod guidance.
- Dalamud's log showed no errors from SimBridge or BossMod.

Known limitation with NAUR mode: BossMod's NAUR puddle spot in Light Rampant depends on the partner's party role, which the simulated party members do not have, so a puddle baiter gets no NAUR spot in simulations. Without NAUR the guidance is unchanged.

BossMod Reborn 7.5.8.17 (tag commit e124067459b88725080afa1bc9c8301c18d330a7) is also supported by v0.9.6 without changes. Upstream, this release added personal NAUR Wroth Flames assignments for DSR, a replay uploader and new replay windows, a terrain check in AI pathfinding, UI colour changes (including the BossModule hint text), IPC timers based on BossMod's world clock instead of the PC clock, and fixes to dungeon, alliance and quest modules. The FRU, UWU, UCoB and TEA modules, BossModuleManager, PlanManager, WorldState and PartyRolesConfig did not change. With AnoMech 0.5.3.0 on Dalamud 15.0.4.3 (API 15), the ten offline groups and all 18 installed compatibility groups passed against 7.5.8.17 using the released v0.9.6 DLL, with no fingerprint changes. On December 16, 2026, an owner live check with the installed v0.9.6 showed BossMod Reborn 7.5.8.17 with all 18 groups clean (39 ms background check), and FRU P5 Fulgent Blade connected to BossMod's native FRU module, ran through the Exaline states and cleaned up after the attempt, with no SimBridge errors. This was a module-loading check, not a mechanic or strategy sweep.

BossMod Reborn 7.5.8.19 (tag commit 100f4d544e8e8544173b95a97ed3711feec971d3) is also supported by v0.9.6 without changes; the review covered 7.5.8.18 (e9637523dad6f6cee9791d1e533cabfe9096e3b1) as well. Upstream, these releases added WTFDIG and NAUR strats for DMU (SimBridge still blocks DMU Tele-trouncing), NAUR strats for TOP, and fixes to dungeon, alliance and trial modules. The only change in a covered fight is FRU `P5AkhMorn.AddAIHints`, which moves BossMod's AI soak spot from 5 to 7 yalms; it steers BossMod's own AI movement only, SimBridge does not reference it, and Akh Morn is outside the covered scenarios. The UWU, UCoB and TEA modules, BossModuleManager, PlanManager, WorldState and PartyRolesConfig did not change. With AnoMech 0.5.3.0 on Dalamud 15.0.4.3 (API 15), the ten offline groups and all 18 installed compatibility groups passed against 7.5.8.19 using the released v0.9.6 DLL, with no fingerprint changes. On December 18, 2026, an owner live check with the installed v0.9.6 showed BossMod Reborn 7.5.8.19 with all 18 groups clean (25 ms background check), and two FRU P2 Light Rampant runs connected to BossMod's native FRU module; the second completed successfully and SimBridge released the module afterwards, with no SimBridge errors. This was a module-loading check, not a mechanic or strategy sweep.

## v0.9.5

Stability update with no contract changes: the 18 compatibility groups are the same as in v0.9.4 and pass with BossMod Reborn 7.5.8.15 and AnoMech 0.5.3.0 on Dalamud 15.0.4.2 (API 15), together with the ten offline groups.

Owner live checks on December 10, 2026, with a development build:
- The inn notice still reads "Ready for supported simulations." when everything is compatible.
- After a cold start of the game, Dalamud's log recorded no SimBridge frame delays (the previous session showed 1.4 s about 30 seconds after login). The status file reported 18 clean groups and a 60 ms background check.

The paused-bridge messages cannot be triggered live while every check passes; offline tests cover a BossMod change that pauses everything, an AnoMech change that pauses one simulation, a check that fails, and a dependency reload during a check.

## v0.9.4

With BossMod Reborn 7.5.8.15 and AnoMech 0.5.3.0 on Dalamud 15.0.4.2 (API 15), the ten offline groups and all 18 installed compatibility groups passed; the same suite also passed with AnoMech 0.5.2.0. The two new groups (TEA Limit Cut and Wormhole Formation) were generated against these versions; the 16 existing groups are unchanged and regenerate identically from AnoMech 0.5.3.0.

AnoMech 0.5.3.0 was reviewed against 0.5.2.0. In the supported scenarios the simulated timelines, action IDs and timings are the same. Differences: some statuses are now applied by the boss action instead of a separate timeline step (Apocalypse, Ultimate Annihilation's Searing Wind), Light Rampant adds a Weight of Light pairing step, UCoB Exaflares spawns Bahamut facing the other way, Wormhole body casts go through named actions, and the Ultimate Predation party AI was reworked. None of these change what BossMod's native modules read.

Owner live checks on December 9, 2026, with a development build on AnoMech 0.5.3.0:
- **TEA Limit Cut:** BossMod received all eight number markers and followed Hit 1, 3, 5 and 7 through the intermission end on time. The "Order: N" text and the first safe spot matched the simulation's AI, and the run succeeded.
- **TEA Wormhole Formation:** every native state from Wormhole Formation through the chakrams, the three wormhole soaks, the stack and Enumerations matched the simulation. "Soak the wormhole!" appeared and the odd/even safe spots matched the simulation's AI. The run succeeded.
- **Light Rampant** still connected and followed the native sequence on AnoMech 0.5.3.0.

## v0.9.3

With BossMod Reborn 7.5.8.15 and AnoMech 0.5.2.0 on Dalamud 15.0.4.2 (API 15), the ten offline groups and all 16 installed compatibility groups passed. The two new groups (Titan Gaols and Ultimate Annihilation) were generated against these versions; the 14 existing groups are unchanged. BossMod's UWU module did not change between 7.5.8.14 and 7.5.8.15 apart from one Magitek Bits component outside the covered scenarios; v0.9.3 was only run against the installed 7.5.8.15.

Owner live checks on December 7, 2026, with a development build:
- **Titan Gaols:** after an entry-point fix, BossMod's native Titan sequence ran in step with the simulation: side Geocrush, Upheaval knockback arrow, gaol target selection from AnoMech's Rock Throw, bomb burst, both Landslides and all eight Tumult hits, then a successful run and clean disconnect.
- **Ultimate Annihilation:** every native state from the opening cast to the final resolve matched the simulation, and the run succeeded.
- **Ultimate Predation** still connected and followed the native sequence.
- **Crystallize Time:** all eight debuff and side combinations have now been played by the owner (Blue Eruption, Blue Water, Blue Darkness, Blue Ice, Red Aero East and West, Red Ice East and West). Five runs on December 7 (M2 and H2) all succeeded, and every red claw side followed the NA priority (H2 > H1 > OT > MT > M1 > M2 > R1 > R2; the earlier player of each red pair goes West). The owner confirmed that BossMod's guidance, with its Crystallize Time configuration, is NAUR-compatible.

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
- **Crystallize Time:** all eight debuff and side combinations were tested (v0.9.3) and the owner confirmed NAUR compatibility. Red claw sides are set from AnoMech's NA priority; all other positions come from BossMod's native module and its Crystallize Time settings. The previously accepted rewind-position discrepancy was not re-examined separately. No additional markers are inserted.
- **Titan Gaols:** AnoMech breaks the gaols about one to two seconds after the final Tumult hit, while BossMod's gaol component (gaol target circles and the freefire warnings around gaoled players) ends at that hit, as it would in the real fight where the gaols break earlier. For that last moment in the simulation the warnings may already be gone; sludge puddles are still shown. BossMod's "Gaols: A > B > C" order text needs BossMod party roles for the simulated party, which it does not have, so that text may not appear. Real encounters are unaffected.
- **TEA Limit Cut and Wormhole Formation:** AnoMech starts both simulations after Living Liquid, so BossMod's module is built with Living Liquid already defeated and enters at the mechanic itself; earlier P1 and P2 states are skipped. Wormhole guidance follows BossMod's built-in strategy (odd numbers west, even east, soak order 5/6, 7/8, 1/2), which matches AnoMech's NAUR AI; other numbering strategies are not supported by BossMod's module. Each mechanic was checked live once (December 9, 2026); full role coverage is unverified.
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
