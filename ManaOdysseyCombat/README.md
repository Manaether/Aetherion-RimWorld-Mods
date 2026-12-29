# [Aetherion] Mana Odyssey Rebalance – Combat

[Français](LISEZ-MOI.md) · Experimental **0.2.0** for RimWorld 1.7 and Mana Odyssey 1.0.5.1

Extract `ManaOdysseyCombat` into RimWorld/Mods. Enable Harmony, Core, Royalty and MANA ODYSSEY before this module. No other Aetherion mod is required. Test on a copy of your save.

Open **Options → Mod settings → [Aetherion] MO · Combat**. Restart RimWorld after changing settings. Restore defaults affects this page alone.

Each tier has its own damage multiplier from 25% to 200%. All seven start at 100%. The multiplier applies once when a spell uses the native SpellContext.Damage calculation. It leaves weapon damage, healing, fixed damage paths outside that calculation and execution effects alone.

The line-attack toggle starts on. Stone Fangs can pass through at most two extra targets at levels 1–4 and eight at mastery. Crescent Wave allows one at levels 1–2, two at 3–4 and three at 5. The limits include bonuses and never raise a smaller value. Mana Bolt keeps its normal behavior.

The optional Mana Bomb range limit starts off. If enabled it caps the final standard range at 58 cells by default, after bonuses, for all ranks. It never grants extra reach. Special targeting paths such as a domain may still bypass a range check. This build leaves God recovery and the proposed Cataclysm rework for discussion.

## Multiplayer and development

Use identical modules, versions, load order and settings on every machine. These are local settings. Network synchronization belongs in MPCompat. No live multiplayer session has been validated.

From the repository checkout, run `pwsh -File Tests/Run.ps1` inside this module with the .NET 10 SDK. The build references the standard Steam paths or RW_GAME and RW_WS. The shared menu source compiles into this DLL. Distribute only About, Assemblies, Languages, compat.json and the two guides. Keep test assemblies outside your game.
