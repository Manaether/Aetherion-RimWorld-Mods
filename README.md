# Aetherion · RimWorld Mods

Standalone RimWorld mods by Manaether. Each top-level mod folder contains a ready-to-use build, its source and its own documentation. The multiplayer compatibility fixes live separately in [ColonyTogether-MPCompat](https://github.com/Manaether/ColonyTogether-MPCompat).

| Mod | RimWorld | Requirements | Documentation |
| --- | --- | --- | --- |
| [Alpha Skills Expertise Only 1.1.0](AlphaSkillsExpertiseOnly/README.md) | 1.7 | Harmony, Vanilla Expanded Framework, Vanilla Skills Expanded and Alpha Skills. | [English](AlphaSkillsExpertiseOnly/README.md) · [Français](AlphaSkillsExpertiseOnly/LISEZ-MOI.md) |
| [Main Menu Editors 0.1.1](MainMenuEditors/README.md) | 1.7 | Harmony. Optional Biotech, Ideology, VRE Android and LFS Ideology theme. | [English](MainMenuEditors/README.md) · [Français](MainMenuEditors/LISEZ-MOI.md) · [Tests](MainMenuEditors/Tests/README.md) |
| [Mana Odyssey · Core Mastery 0.2.0](ManaOdysseyRebalance/README.md) | 1.7 | Harmony, Royalty and Mana Odyssey 1.0.5.1. | [English](ManaOdysseyRebalance/README.md) · [Français](ManaOdysseyRebalance/LISEZ-MOI.md) |
| [Mana Odyssey · Spell Balance 0.3.0](ManaOdysseyNutrition/README.md) | 1.7 | Harmony, Royalty and Mana Odyssey 1.0.5.1. | [English](ManaOdysseyNutrition/README.md) · [Français](ManaOdysseyNutrition/LISEZ-MOI.md) |

## Installation

### Mana Odyssey modules

**Colony Autocast is retired.** After refreshing the RimWebSort catalog, remove any installed copy of `ManaOdysseyColonyAutocast` on each machine. In Local Mods, choose **Delete local files → Move to backup**, then save the active list. If you use [SmartAutoCast for MANA ODYSSEY](https://steamcommunity.com/sharedfiles/filedetails/?id=3856532344), install it separately. Its multiplayer behavior has not been verified.

**Upgrading to Spell Balance 0.3.0** — Update Healing Sap in place, then disable both old Combat and Resources before starting the game. The folder and package ID still use the name ManaOdysseyNutrition so RimWebSort can update existing installs. Check your old custom Combat and Resources values on the new tabs. ColonyTogether players should update MPCompat Mana Odyssey OwnClocks to 1.3.4 on every machine.

Use Core Mastery and Spell Balance together or install either one on its own. Each has a separate package ID, DLL and settings page under **Options → Mod settings → [Aetherion] MO**. Core Mastery replaces the 0.1.0 build in the same folder. It is optional. The shared source for the settings menu is compiled into each DLL.

Close RimWorld and extract only the chosen folders into RimWorld/Mods. For a manual install from source, copy About, Assemblies and Languages from each chosen module into its corresponding mod folder. Load after Mana Odyssey. Restart after settings changes. Keep the same settings on each machine. See [module tests](Shared/Tests/README.md) and [Draft 3](https://aetherion-mana-odyssey.goldenthrush7.chatgpt.site/#audit/core).

### Main Menu Editors

Close RimWorld. For a manual install from this checkout, copy `About`, `Assemblies` and `Languages` from `MainMenuEditors` into `RimWorld/Mods/MainMenuEditors`. Check for `Mods/MainMenuEditors/About/About.xml`. Leave `Tests` and its build output outside the game.

Enable **[Aetherion] Main Menu Editors** after Harmony, Core, active DLC and any supported extensions. Open **Editors** on the title screen. Scenarios need only the base game and Harmony. The other shortcuts appear when their content is available. The [optional LFS theme](MainMenuEditors/README.md#optional-lfs-ideology-theme) applies to ideoligion pages. The xenotype shortcut opens the native editor.

## RimWebSort

In **Local Mods → Sources**, add `Manaether/Aetherion-RimWorld-Mods` on branch `main`. Refresh the catalog and look for `manaether.aetherion.mainmenueditors`. Review the destination and commit, then use **Install & enable** and save the active list. Each mod includes `compat.json` for catalog discovery. These mods run independently of ColonyTogether. A private repository requires authenticated read access.

## Development

Build from each mod directory using the instructions in its README. Keep game assemblies, third-party binaries, test profiles and personal settings out of version control. AI tools assisted with implementation, documentation and tests. The individual test reports distinguish in-game checks from remaining manual checks.
