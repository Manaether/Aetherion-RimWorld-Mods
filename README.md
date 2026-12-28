# Aetherion · RimWorld Mods

Standalone RimWorld mods by Manaether. Each top-level mod folder contains a ready-to-use build, its source and its own documentation. The multiplayer compatibility fixes live separately in [ColonyTogether-MPCompat](https://github.com/Manaether/ColonyTogether-MPCompat).

| Mod | RimWorld | Requirements | Documentation |
| --- | --- | --- | --- |
| [Main Menu Editors 0.1.1](MainMenuEditors/README.md) | 1.7 | Harmony. Optional Biotech, Ideology, VRE Android and LFS Ideology theme. | [English](MainMenuEditors/README.md) · [Français](MainMenuEditors/LISEZ-MOI.md) · [Tests](MainMenuEditors/Tests/README.md) |

## Installation

Close RimWorld. For a manual install from this checkout, copy `About`, `Assemblies` and `Languages` from `MainMenuEditors` into `RimWorld/Mods/MainMenuEditors`. Check for `Mods/MainMenuEditors/About/About.xml`. Leave `Tests` and its build output outside the game.

Enable **[Aetherion] Main Menu Editors** after Harmony, Core, active DLC and any supported extensions. Open **Editors** on the title screen. Scenarios need only the base game and Harmony. The other shortcuts appear when their content is available. The [optional LFS theme](MainMenuEditors/README.md#optional-lfs-ideology-theme) applies to ideoligion pages. The xenotype shortcut opens the native editor.

## RimWebSort

In **Local Mods → Sources**, add `Manaether/Aetherion-RimWorld-Mods` on branch `main`. Refresh the catalog and look for `manaether.aetherion.mainmenueditors`. Review the destination and commit, then use **Install & enable** and save the active list. Each mod includes `compat.json` for catalog discovery. These mods run independently of ColonyTogether. A private repository requires authenticated read access.

## Development

Build from each mod directory using the instructions in its README. Keep game assemblies, third-party binaries, test profiles and personal settings out of version control. AI tools assisted with implementation, documentation and tests. The individual test reports distinguish in-game checks from remaining manual checks.
