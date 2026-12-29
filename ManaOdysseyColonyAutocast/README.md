# [Aetherion] Mana Odyssey Rebalance – Colony Autocast

[Français](LISEZ-MOI.md) · Experimental **0.2.1** for RimWorld 1.7 and Mana Odyssey 1.0.5.1

Extract `ManaOdysseyColonyAutocast` into RimWorld/Mods. Enable Harmony, Core, Royalty and MANA ODYSSEY before this module. No other Aetherion mod is required. Test on a copy of your save.

Open **Options → Mod settings → [Aetherion] MO · Colony Autocast**. Restart RimWorld after changing settings. Restore defaults affects this page alone.

All five profiles start off. You can enable each independently of drafted autocast. Hover over a spell to read its colony rule. Only the reviewed base spells qualify. Generated variants, forged spells and charged items remain manual.

- **Stanch** prioritizes bleeding that can be tended. It can also restore blood from 10% blood loss.
- **Mend** tends bleeding even on small wounds. It also treats at least 10% blood loss or five points of eligible injury.
- **Healing Sap** requires five points of eligible injury. Hunger alone cannot trigger a cast. Spell Balance controls its food gain on the Healing Sap tab.
- **Quicken** looks for stationary research, construction and crafting work underway for 180 ticks. It skips an existing buff.
- **Cheer** needs at least two awake, undrafted colonists at 50% recreation or lower without a recent Cheer memory. The caster can count. The native effect can reach other colonists too, so the entire scaled area must pass ownership checks.

Idle mages can cast while waiting or wandering. They leave active jobs, queued orders, carried items and combat alone. The search defaults to 12 cells. The routine mana reserve is 40% after payment. Only Stanch on active bleeding can use the 15% emergency threshold. The native job pays mana and starts cooldowns. Automatic jobs earn no casting points. Eligibility is checked again before payment and for delayed effects.

The [SmartAutoCast Workshop description](https://steamcommunity.com/sharedfiles/filedetails/?id=3856532344) inspired the healing priorities, spell explanations and recreation support. Use one peaceful autocast system at a time to avoid competing decisions. We have not tested running both together.

For ColonyTogether, pair with **MPCompat Mana Odyssey OwnClocks 1.3.3** on every seat before testing. The optional bridge checks host authority and requires matching positive colony owners, including all of Cheer’s possible recipients. Manual allied orders still use the separate Care rules. Without the bridge, the mod can only check faction membership.

## Multiplayer and development

Use identical modules, versions, load order and settings on every machine. These are local settings. Network synchronization belongs in MPCompat. No live multiplayer session has been validated.

From the repository checkout, run `pwsh -File Tests/Run.ps1` inside this module with the .NET 10 SDK. The build references the standard Steam paths or RW_GAME and RW_WS. The shared menu source compiles into this DLL. Distribute only About, Assemblies, Languages, compat.json and the two guides. Keep test assemblies outside your game.
