# [Aetherion] Mana Odyssey Rebalance – Resources

[Français](LISEZ-MOI.md) · Experimental **0.2.0** for RimWorld 1.7 and Mana Odyssey 1.0.5.1

Extract `ManaOdysseyResources` into RimWorld/Mods. Enable Harmony, Core, Royalty and MANA ODYSSEY before this module. No other Aetherion mod is required. Test on a copy of your save.

Open **Options → Mod settings → [Aetherion] MO · Resources**. Restart RimWorld after changing settings. Restore defaults affects this page alone.

Only Timber Harvest and its Petrified Wood, Mycelium and Blossom variants change in this build. A successful harvest produces 6 wood at levels 1–2, 8 at levels 3–4, or 10 at mastery. Blossom adds two. Each amount is adjustable. Potency cannot multiply the result. The ordinary mana cost and discounts stay in place.

One successful placement starts an eight-hour in-game wait for the mage across all four variants. It also starts after a partial placement. The module blocks repeats and keeps the remaining time through saves with a game component keyed by pawn ID. A changed interval applies on the next success. The normal clock runs at 2,500 ticks per in-game hour. Test map transfer and different multiplayer clock rates separately.

At steady use the defaults allow 18, 24 or 30 wood per game day, plus six for Blossom. Ripen, Preserve, mining and mech energy are unchanged.

## Multiplayer and development

Use identical modules, versions, load order and settings on every machine. These are local settings. Network synchronization belongs in MPCompat. No live multiplayer session has been validated.

From the repository checkout, run `pwsh -File Tests/Run.ps1` inside this module with the .NET 10 SDK. The build references the standard Steam paths or RW_GAME and RW_WS. The shared menu source compiles into this DLL. Distribute only About, Assemblies, Languages, compat.json and the two guides. Keep test assemblies outside your game.
