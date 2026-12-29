# [Aetherion] Mana Odyssey Rebalance – Healing Sap

[Français](LISEZ-MOI.md) · Experimental **0.2.1** for RimWorld 1.7 and Mana Odyssey 1.0.5.1

Extract `ManaOdysseyNutrition` into RimWorld/Mods. Enable Harmony, Core, Royalty and MANA ODYSSEY before this module. No other Aetherion mod is required. Test on a copy of your save.

Open **Options → Mod settings → [Aetherion] MO · Healing Sap**. Restart RimWorld after changing settings. Restore defaults affects this page alone.

Healing Sap restores **10% of a full food bar at normal rank-one power**. Mana Odyssey applies spell potency and its rank multiplier once. The gain has **no per-cast ceiling**. Equipment and buffs that improve spell potency increase the gain. At the standard rank step and normal potency, ranks 1–5 give 10%, 12%, 14%, 16% and 18%. At double potency, rank three gives 28% and rank five gives 36%. RimWorld stops at a full food bar. The tooltip shows the calculated amount before the recipient’s bar fills.

Direct casts, Sproutlings, automatic orders and all four Wood variants follow the same rule. A Sproutling inherits power from the summoning cast. Direct healing retains the original five base points and scaling. Other sources of food are unchanged.

Set the base to zero to remove food entirely. Turn off scaling to restore original feeding. An explicit opt-out from the old food restriction still selects original feeding. The old default now selects power scaling. The optional Sproutling treatment timer is separate from food and remains off. Keep it off with independent multiplayer clocks until map transfers are validated.

Two additional rules start off. The Sproutling limit gives up to three HP of injury healing per patient every 20 simulation seconds across summons. It covers non-permanent injuries up to one game day old and skips the cure and tending. The amount and wait are adjustable. A patient’s last treatment tick is stored with that pawn when used.

The manual cure option reserves the food-poisoning cure for deliberate orders with a successful positive mana payment or artefact expenditure. Copies and automatic casts cannot claim it. This option and the food toggle work independently. The code intercepts effects without changing spell definitions. Allied care permissions still require separate MPCompat verification.

## Multiplayer and development

Use identical modules, versions, load order and settings on every machine. These are local settings. Network synchronization belongs in MPCompat. No live multiplayer session has been validated.

From the repository checkout, run `pwsh -File Tests/Run.ps1` inside this module with the .NET 10 SDK. The build references the standard Steam paths or RW_GAME and RW_WS. The shared menu source compiles into this DLL. Distribute only About, Assemblies, Languages, compat.json and the two guides. Keep test assemblies outside your game.
