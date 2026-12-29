# [Aetherion] Mana Odyssey Rebalance – Core Mastery

[Français](LISEZ-MOI.md) · [Draft 3](https://aetherion-mana-odyssey.goldenthrush7.chatgpt.site/#audit/core)

Experimental **0.2.0** for **RimWorld 1.7** and **Mana Odyssey 1.0.5.1**. This standalone module implements Zephiril’s core progression proposal. Points decide what a mage learns. Permanent core advancement determines when each rank becomes available.

| Spell tier | Levels 1–2 | Levels 3–4 | Level 5 |
| --- | --- | --- | --- |
| Novice | Black 0 | Red 3 | Orange 6 |
| Adept | Red 3 | Orange 6 | Yellow 9 |
| Expert | Orange 6 | Yellow 9 | Silver 12 |
| Saint | Yellow 9 | Silver 12 | White 15 |
| King | Silver 12 | White 15 | White 17 |
| Emperor | White 15 | White 16 | White 17 |
| God | White 17 | White 17 | White 17 |

The number is the first permanent stage. White 15, 16 and 17 correspond to Dark, Solid and Light White. Normal paths, costs, attunement, passives and stricter tier settings remain in force. Disabling the original tier setting does not remove this mod’s minimums. Future Self still boosts the mage temporarily. Its loan cannot unlock a rank.

## Install

Close the game. Extract the release into RimWorld/Mods. Check for `ManaOdysseyRebalance/About/About.xml` with `Assemblies` and `Languages` next to `About`. When installing manually from source, copy just those three directories into the mod folder. Keep the tests outside the game.

Enable Harmony, Core, Royalty and MANA ODYSSEY, then **[Aetherion] Mana Odyssey Rebalance**. Look for the permanent core requirements message at startup. The patch targets the installed tree layout in 1.0.5.1. If an update breaks the hooks, the mod logs an error and removes its own patches.

## Settings

Open **Options → Mod settings → [Aetherion] MO · Core Mastery**. This is the original module upgraded in place. Keep only one copy. No other Aetherion module is required.

The two rank gates start on. Disabling the middle gate opens levels 3–4 at the base tier. Disabling the last gate opens level 5 alongside level 4. With both off, the base tier still applies. Borrowed stages count only if explicitly enabled. To restore all original progression rules, switch this module off. Restart RimWorld after any change.

## Existing campaigns

Test on a copy of the save. A Black mage who knows level 5 Mana Bolt can use level 2. At Red, level 4 returns. Orange restores all five levels and the three extra pierces. Both ranks appear in the detail panel while they differ. No new points are spent. The mod adds no save fields and never edits Workshop definitions. Removing it restores the original rules on the next launch. Progress made during play still belongs to the save.

Tree upgrades, grimoires and forged spell creation check the permanent core. Council grants and transferred spells retain their stored ranks. A spell below its opening stage stays dormant. Normal casts, automatic casts and echoed attacks use the caster’s permanent ceiling. An ability supplied solely by a charged artefact keeps the item’s own rank. Shadow Keep has a separate unlock check.

A companion’s built-in spells inherit the effective rank of its summoning spell. At Black, Sproutling can still use Healing Sap. The mage must reach Red to cast Sap directly. Saved companions also respect the summoning rank cap when attacking. If multiple mods assign the same pawn kind to different summoning tiers, the highest matching tier wins. Existing companions and already active effects remain in the save. Their lifetime is unchanged.

## Scope

This build leaves base damage, spell costs, timber yields, Healing Sap nutrition, peaceful autocast and divine cooldowns unchanged. It has no ColonyTogether dependency or network code. Settings are local. For multiplayer testing, use the same build, settings and load order on every client and the server where applicable. Keep multiplayer-specific fixes in MPCompat. No live multiplayer session has been validated.

## Build from the source checkout

Run `dotnet build Source/ManaOdysseyRebalance.csproj -c Release` with the .NET 10 SDK from the repository checkout. The shared menu source compiles into this DLL. The project reads the game and mod references from a standard Windows Steam installation or the RW_GAME and RW_WS environment variables. HarmonyDir and OdysseyDir can also be supplied as MSBuild properties. Only the Aetherion DLL goes into Assemblies.

Run `pwsh -File Tests/Run.ps1` for the offline suite. The source checkout includes the in-game probe instructions in `Tests/README.md`.
