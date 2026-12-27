# Aetherion · RimWorld Mods

Standalone RimWorld mods by Manaether. Each top-level mod folder contains a ready-to-use build, its source and its own documentation. The multiplayer compatibility fixes live separately in [ColonyTogether-MPCompat](https://github.com/Manaether/ColonyTogether-MPCompat).

| Mod | RimWorld | Requirements | Documentation |
| --- | --- | --- | --- |
| [Aetherion] Main Menu Editors 0.1.1 | 1.7 | Harmony. Optional Biotech, Ideology and VRE Android. | [English](MainMenuEditors/README.md) · [Français](MainMenuEditors/LISEZ-MOI.md) · [Tests](MainMenuEditors/Tests/README.md) |

## Installation

Close RimWorld. Copy the selected mod folder into your local Mods directory and enable it after its dependencies. Check that the folder contains About/About.xml directly. For a minimal install, use the runtime folders listed in the individual guide. The test harness is built separately and belongs only in a disposable profile.

## RimWebSort

Use this repository on branch `main` as a source. Each mod includes `compat.json` for catalog discovery. These mods run independently of ColonyTogether. A private repository requires authenticated read access.

## Development

Build from each mod directory using the instructions in its README. Keep game assemblies, third-party binaries, test profiles and personal settings out of version control. AI tools assisted with implementation, documentation and tests. The individual test reports distinguish in-game checks from remaining manual checks.
