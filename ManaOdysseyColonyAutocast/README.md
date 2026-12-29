# [Aetherion] Mana Odyssey Rebalance – Colony Autocast

[Français](LISEZ-MOI.md) · Experimental **0.2.0** for RimWorld 1.7 and Mana Odyssey 1.0.5.1

Extract `ManaOdysseyColonyAutocast` into RimWorld/Mods. Enable Harmony, Core, Royalty and MANA ODYSSEY before this module. No other Aetherion mod is required. Test on a copy of your save.

Open **Options → Mod settings → [Aetherion] MO · Colony Autocast**. Restart RimWorld after changing settings. Restore defaults affects this page alone.

Each profile is off by default. Switches apply to all eligible mages of the player faction, independently of drafted autocast. Only base spells with the reviewed effect layout are eligible. No generated variants, forged spells or charged items. Work Song, Cheer and social effects are outside this version.

- **Stanch** prioritizes urgent bleeding and downed patients.
- **Mend** and **Healing Sap** require at least five points of non-permanent injury.
- **Quicken** looks for stationary research, construction and crafting work underway for at least 180 ticks.

Casters must be idle or wandering, awake, undrafted and free of player orders. The search defaults to 12 cells and requires a legal target and line of sight. Automatic support is limited to free colonists of the same faction on the same map. It pauses during active threats. The default reserve is 40% after a routine cast and 15% for urgent Stanch. The native job handles payment and cooldown. Automatic jobs do not award casting points.

The Healing Sap module is independent. Without it, automatic Sap keeps the original food and cure effects. For a first test, enable just Stanch and Quicken. Keep colony profiles off in live multiplayer until the separate host and ownership checks are validated.

## Multiplayer and development

Use identical modules, versions, load order and settings on every machine. These are local settings. Network synchronization belongs in MPCompat. No live multiplayer session has been validated.

From the repository checkout, run `pwsh -File Tests/Run.ps1` inside this module with the .NET 10 SDK. The build references the standard Steam paths or RW_GAME and RW_WS. The shared menu source compiles into this DLL. Distribute only About, Assemblies, Languages, compat.json and the two guides. Keep test assemblies outside your game.
