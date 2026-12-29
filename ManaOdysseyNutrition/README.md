# [Aetherion] Mana Odyssey Rebalance – Healing Sap

[Français](LISEZ-MOI.md) · Experimental **0.2.0** for RimWorld 1.7 and Mana Odyssey 1.0.5.1

Extract `ManaOdysseyNutrition` into RimWorld/Mods. Enable Harmony, Core, Royalty and MANA ODYSSEY before this module. No other Aetherion mod is required. Test on a copy of your save.

Open **Options → Mod settings → [Aetherion] MO · Healing Sap**. Restart RimWorld after changing settings. Restore defaults affects this page alone.

The default switch removes food gain from Healing Sap for ordinary casters and Sproutlings, including manual orders, automatic casts and all four Wood variants. The spell keeps its native five base healing and scaling. Other sources of food are unchanged.

Two additional rules start off. The Sproutling limit gives up to three HP of injury healing per patient every 20 simulation seconds across summons. It covers non-permanent injuries up to one game day old and skips the cure and tending. The amount and wait are adjustable. A patient’s last treatment tick is stored with that pawn when used.

The manual cure option reserves the food-poisoning cure for deliberate orders with a successful positive mana payment or artefact expenditure. Copies and automatic casts cannot claim it. This option and the food toggle work independently. The code intercepts effects without changing spell definitions. Allied care permissions still require separate MPCompat verification.

## Multiplayer and development

Use identical modules, versions, load order and settings on every machine. These are local settings. Network synchronization belongs in MPCompat. No live multiplayer session has been validated.

From the repository checkout, run `pwsh -File Tests/Run.ps1` inside this module with the .NET 10 SDK. The build references the standard Steam paths or RW_GAME and RW_WS. The shared menu source compiles into this DLL. Distribute only About, Assemblies, Languages, compat.json and the two guides. Keep test assemblies outside your game.
