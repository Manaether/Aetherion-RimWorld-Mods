using Aetherion.ManaOdysseyRebalance.Nutrition;
using System;
using HarmonyLib;
using ManaOdyssey;

namespace Aetherion.ManaOdysseyRebalance.Combat;

internal static class Family
{
    // Divergent affinities change the school segment but keep the base spell suffix.
    internal static bool Is(SpellDef spell, string suffix) =>
        spell?.defName is string name && name.StartsWith("MO_Spell_", StringComparison.Ordinal) &&
        name.EndsWith(suffix, StringComparison.Ordinal);
}

[HarmonyPatch(typeof(SpellContext), nameof(SpellContext.Damage))]
internal static class DamageScale
{
    private static void Postfix(SpellContext __instance, ref float __result)
    {
        if (!Options.CombatActive || __instance.spell == null) return;
        int percent = __instance.spell.tier switch
        {
            SpellTier.Novice => Options.Novice,
            SpellTier.Adept => Options.Adept,
            SpellTier.Expert => Options.Expert,
            SpellTier.Saint => Options.Saint,
            SpellTier.King => Options.King,
            SpellTier.Emperor => Options.Emperor,
            SpellTier.God => Options.God,
            _ => 100
        };
        if (percent != 100) __result *= percent / 100f;
    }
}

[HarmonyPatch(typeof(MapComponent_ManaCast), nameof(MapComponent_ManaCast.Launch))]
internal static class LineAttacks
{
    private static void Prefix(SpellProjectile projectile)
    {
        if (!Options.CombatActive || !Options.LimitPierce || projectile?.run == null || projectile.pierce <= 0) return;
        var run = projectile.run;
        if (Family.Is(run.spell, "_StoneFangs"))
            projectile.pierce = Math.Min(projectile.pierce, run.level >= 5 ? 8 : 2);
        else if (Family.Is(run.spell, "_CrescentWave"))
            projectile.pierce = Math.Min(projectile.pierce, run.level >= 5 ? 3 : run.level >= 3 ? 2 : 1);
    }
}

[HarmonyPatch(typeof(SpellContext), nameof(SpellContext.Range), MethodType.Getter)]
internal static class BombReach
{
    private static void Postfix(SpellContext __instance, ref float __result)
    {
        if (Options.CombatActive && Options.LimitBomb && Family.Is(__instance.spell, "_ManaBomb"))
            __result = Math.Min(__result, Options.BombReach);
    }
}
