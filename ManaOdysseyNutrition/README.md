# [Aetherion] Mana Odyssey Rebalance – Spell Balance

[Français](LISEZ-MOI.md) · Experimental **0.3.0** for RimWorld 1.7 and Mana Odyssey 1.0.5.1

## Upgrade from Healing Sap

1. Close RimWorld and update the Healing Sap package in RimWebSort. Its display name is now **Spell Balance**. The folder `ManaOdysseyNutrition`, package ID `manaether.aetherion.manaodysseynutrition` and settings identity stay the same.
2. Disable the old **Combat** and **Resources** modules before launching. The new package includes both. If a retired DLL is still loaded, its overlapping rules take priority and Spell Balance logs a warning.
3. Load after Harmony, Core, Royalty and MANA ODYSSEY. Core Mastery and Colony Autocast are independent choices. Mech spells require Biotech. Test on a copy of the save.
4. Open **Options → Mod settings → [Aetherion] MO · Spell Balance**. Changes apply after restarting the game. The master switch and reset button affect all six tabs. The individual spell switches restore the corresponding native behavior when off.

Healing Sap retains its previous settings, including an explicit opt-out from 0.2.0. Its old master switch controls the Sap tab only. The new Combat and Resources controls start at their new defaults. Re-enter any custom values from those separate modules. To use the previous Timber schedule, disable wood scaling and set the three rank bands to 6, 8 and 10.

## Default balance

Base values assume rank 1 and normal potency. Full power uses the effective spell rank and potency once. Growth and steel use rank times the square root of potency. Duration uses the native duration formula. Equipment can push results above the examples. Existing full bars, injury budgets, battery capacity and other game limits still apply. Cooldowns below are base simulation seconds unless marked in game hours.

| Tab | Spell | Effect |
| --- | --- | --- |
| Resources | Timber Harvest | 5 wood × full power, rounded to the nearest unit with a minimum of one. Blossom adds 2 afterward. One successful placement starts an 8-game-hour wait per caster across all four variants. Echoes cannot bypass it. |
| Resources | Smelt | 6 steel × growth multiplier per eligible slag chunk. Consumes the same chunks, with native area scaling. |
| Agriculture | Ripen | Adds 0.4 growth-days per plant, base radius 3, cooldown 180 s. Removes the instant jump to harvest readiness. |
| Agriculture | Fast Forward | Adds 0.25 growth-days per pulse and keeps the channel mana cost. Each pulse still adds a day of spoilage to nearby food and corpses. |
| Agriculture | Raise Grove | Trees start at 25% growth on suitable bare ground. Existing plants are protected. |
| Agriculture | Preserve | Pauses natural spoilage for 120 s × duration, cooldown 180 s. Keeps existing rot progress. Remaining time follows item ticks, splits and saves. Merging stacks blends it by quantity. Explicit magical decay and Stasis Field retain their own effects. |
| Engineering | Jumpstart | 5 mech energy × power, cooldown 500 s. |
| Engineering | Field Weld | 10 HP × power before healing passives, cooldown 45 s. Only non-permanent injuries at most 24 game hours old. |
| Engineering | Charge / Arc Weld | 2 energy per battery before efficiency or 5 HP per repair target, per half-second pulse, before power. |
| Engineering | Mend Stone / Reinforce | 40 base repair points or 100 base protection per building. Native area and ward bonuses apply. |
| Engineering | Turn the Vanes | 120 s of rated turbine output before duration modifiers. |
| Healing Sap | Healing Sap | 10% food × full power without a new ceiling. Sproutlings inherit the summoning cast’s power. Normal direct healing retains 5 base HP. |
| Colony care | Cheer / Firework | 5% or 10% recreation × full power per colonist before tolerance. Mood memories are unchanged. |
| Colony care | Stanch / Mend | Removes 0.050 or 0.025 blood loss severity × power before healing passives. Each slider uses thousandths. Native wound healing and tending stay intact. |
| Combat | Damage and line attacks | All seven tier multipliers start at 100%. Stone Fangs pierces at most 2 extra targets before mastery and 8 at mastery. Crescent Wave allows 1, 2 or 3 across the rank bands. The optional Mana Bomb range limit defaults off and never adds reach. |

At rank 5 with double potency, default Timber gives 18 wood before Blossom, Smelt gives 15 steel per chunk and Healing Sap restores 36% of a food bar. Resource output still depends on successful casts, targets and available mana.

Optional Sap rules start off. The Sproutling setting limits injury healing per patient across summons to 3 HP every 20 seconds for recent non-permanent injuries, with no cure or tending on that path. The manual cure setting requires a deliberate order and a successful mana or artefact payment for the food-poisoning cure.

## Multiplayer and testing

Use the same versions, load order and settings on every machine. For ColonyTogether 0.63 use [MPCompat Mana Odyssey OwnClocks 1.3.3](https://github.com/Manaether/ColonyTogether-MPCompat/tree/main/MPCompat_ManaOdysseyOwnClocks). Clock transfers, host authority and automatic care ownership belong in MPCompat. Live multiplayer validation is pending.

Compare the same mage before and after equipping potency gear. Try a newly sown field and partially spoiled food. Recheck after saving and loading, moving between colonies with different clocks, and reconnecting a guest. Check that a guest order produces one effect and one cooldown. Keep a backup of your pre-upgrade save.

For manual installation, copy About, Assemblies, Languages and compat.json into RimWorld/Mods/ManaOdysseyNutrition. Run `pwsh -File Tests/Run.ps1` from this module in a full checkout with .NET 10. Standard Steam paths are the default. Tests accept RW_GAME and RW_WS. Keep test assemblies outside the game.
