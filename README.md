# SimBridge

**A Final Fantasy XIV (FFXIV) Dalamud plugin for practicing Ultimate mechanics. It shows BossMod Reborn's guidance inside AnoMech simulations of Futures Rewritten (FRU), The Epic of Alexander (TEA), The Weapon's Refrain (UWU) and The Unending Coil of Bahamut (UCoB). Requires both plugins.**

Developed by **azazev**. SimBridge is experimental.

**Install:** add `https://raw.githubusercontent.com/azazev/SimBridge/main/repo.json` under **Dalamud Settings → Experimental → Custom Plugin Repositories**, then install **SimBridge** from the plugin installer. See [Installation](#installation) for details.

[v0.9.9](https://github.com/azazev/SimBridge/releases/tag/v0.9.9) is available through the SimBridge custom Dalamud repository.

The v0.9.9 update restores four simulations (FRU Ultimate Relativity and Crystallize Time, TEA Limit Cut and Wormhole Formation) that were paused with BossMod Reborn 7.5.8.36. It targets BossMod Reborn 7.5.8.36 with AnoMech 0.5.3.0. Login is quiet. Entering an inn while SimBridge is ready displays one notice. The fifteen supported simulations are listed below.

## What it does

SimBridge lets supported BossMod Reborn encounter modules operate within selected AnoMech simulations. It reuses the upstream module's existing encounter guidance.

- Supports fifteen simulations across Futures Rewritten (Ultimate), The Epic of Alexander (Ultimate), The Weapon's Refrain (Ultimate), and The Unending Coil of Bahamut (Ultimate).
- Connects only when the corresponding simulation and supported BossMod module can be positively identified.
- Keeps unsupported BossMod modules out of simulations when its simulation-protection checks succeed.
- Recovers from supported dependency reload scenarios; reconnecting during a run requires a **fresh simulation**.
- Exposes an enable/disable setting, `/simbridge status`, and opt-in developer diagnostics.

**SimBridge does not add custom mechanic markers, new safe positions, strategy rules, or player movement automation.** It does not modify the installed source of either upstream plugin, and it does not change how BossMod behaves during real encounters.

## Requirements

- Final Fantasy XIV with Dalamud, compatible with **Dalamud API 15**
- [AnoMech](https://github.com/anomek/AnoMech)
- [BossMod Reborn](https://github.com/FFXIV-CombatReborn/BossmodReborn)

The verified live configuration for this development baseline was **AnoMech 0.5.3.0** and **BossMod Reborn 7.5.8.36**. Compatibility checks can accept other versions, but passing checks does not guarantee future behavior.

## Supported content

### Futures Rewritten (Ultimate) — FRU

- P2 - Diamond Dust
- P2 - Light Rampant
- P3 - Ultimate Relativity
- P3 - Apocalypse
- P4 - Darklit Dragonsong
- P4 - Crystallize Time
- P5 - Fulgent Blade
- P5 - Paradise Regained

### The Epic of Alexander (Ultimate) — TEA

- P2 - Limit Cut
- P3 - Wormhole Formation

### The Weapon's Refrain (Ultimate) — UWU

- P3 - Titan Gaols
- P4 - Ultimate Predation
- P4 - Ultimate Annihilation
- P4 - Ultimate Suppression

### The Unending Coil of Bahamut (Ultimate) — UCoB

- P5 - Exaflares

This is a list of supported *integration scenarios*, not a claim of full strategy or role coverage. See [Compatibility and known limitations](COMPATIBILITY.md).

## Commands

- `/simbridge` — Open the controls.
- `/simbridge status` — Print integration/compatibility status.

The window has three tabs: Main (enable the bridge and see which simulations are ready), Advanced and About. **Dev mode**, in the Advanced tab, shows the status and diagnostics tools and the diagnostics folder shortcut. Keep diagnostics disabled when you do not need them.

## Installation

Add this URL under **Dalamud Settings → Experimental → Custom Plugin Repositories**.

```text
https://raw.githubusercontent.com/azazev/SimBridge/main/repo.json
```

Install **SimBridge** by **azazev** from the plugin installer. See [Installation and updates](INSTALLATION.md) for the full steps.

## Reporting issues

Check [TROUBLESHOOTING.md](TROUBLESHOOTING.md) first, then open a [bug report](https://github.com/azazev/SimBridge/issues/new/choose). The form asks for the simulation, what happened and the file that `/simbridge status` saves. Review any file before sharing it.

## AI-assisted development

AI-assisted tools were used to help develop and document SimBridge under human direction. The code has undergone automated checks and in-game validation, but that testing does not guarantee complete correctness.

## Credits and status

SimBridge is an **independent compatibility project**, not an official extension of AnoMech or BossMod Reborn. Thanks to the maintainers and contributors of both upstream projects.

## License

SimBridge's own copyrightable contributions, to the extent the project has the rights to license them, are offered under the **GNU Affero General Public License, version 3 or (at your option) any later version** (SPDX: AGPL-3.0-or-later). See [LICENSE](LICENSE). Third-party components retain their applicable licenses and copyright notices; see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). SimBridge is provided without warranty as described in the license.

For source build instructions, see [BUILDING.md](BUILDING.md). The verified Windows build and file checksums are documented in [release/VERIFICATION.md](release/VERIFICATION.md).

## Support

All SimBridge features are free. If you would like to support development, optional donations are welcome on [Ko-fi](https://ko-fi.com/azazev). Donations are not required and do not unlock features or gameplay functionality.

For the beta changes, see [CHANGELOG.md](CHANGELOG.md).
