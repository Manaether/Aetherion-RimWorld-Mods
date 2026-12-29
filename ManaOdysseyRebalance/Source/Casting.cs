using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using ManaOdyssey.Core;
using Verse;

namespace Aetherion.ManaOdysseyRebalance;

// Leave the saved dictionary and LevelOf untouched. The tree, Council, books and
// Hollowing all use those values when merging or incrementing learned ranks.
[HarmonyPatch(typeof(CompManaCore), nameof(CompManaCore.SpellBonus))]
internal static class RankBonuses
{
    private static void Postfix(CompManaCore __instance, SpellDef spell, PassiveStat stat, ref float __result)
    {
        int stored = __instance.LevelOf(spell);
        if (stored < 2) return;
        int cap = Mastery.Cap(__instance, spell);
        if (stored <= cap) return;
        PassiveEffect[] plan = SpellLevels.Of(spell);
        if (plan == null) return;
        // The native cache includes both tree passives and learned upgrades. Remove
        // only the latter above the cap, even when both modify the same stat.
        for (int i = Math.Max(0, cap - 1); i < plan.Length && i < stored - 1; i++)
            if (plan[i] is { MageWide: false } effect && effect.stat == stat)
                __result -= effect.value;
    }
}

[HarmonyPatch(typeof(ManaCastUtility), nameof(ManaCastUtility.CanCast))]
internal static class CastPermission
{
    private static void Postfix(Pawn pawn, SpellDef spell, ref string why, ref bool __result)
    {
        if (!__result || Mastery.CastCap(pawn, spell) > 0) return;
        __result = false;
        why = Mastery.Needs(Mastery.Required((int)spell.tier, 1));
    }
}

[HarmonyPatch(typeof(ManaCastUtility), nameof(ManaCastUtility.ContextFor))]
internal static class SpellPreview
{
    private static void Postfix(Pawn pawn, SpellDef spell, SpellContext __result)
    {
        if (__result != null)
            __result.level = Math.Min(__result.level, Mastery.CastCap(pawn, spell));
    }
}

[HarmonyPatch]
internal static class CastExecution
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(SpellRun), nameof(SpellRun.Begin));
        yield return AccessTools.Method(typeof(SpellRun), nameof(SpellRun.Throw));
        yield return AccessTools.Method(typeof(SpellRun), nameof(SpellRun.CastFromSource));
    }

    private static bool Prefix(SpellRun __instance, MethodBase __originalMethod)
    {
        // Summons and echoes construct their own runs with explicit levels.
        // They do not have to know the spell, but their owner must qualify.
        bool companion = CompanionOrigin.TryGet(__instance, out var origin);
        int limit = Mastery.CastCap(__instance.caster, companion ? origin : __instance.spell,
            !companion && __originalMethod.Name == nameof(SpellRun.Begin));
        __instance.level = Math.Min(__instance.level, limit);
        return limit > 0;
    }
}

[HarmonyPatch(typeof(Command_Spell), nameof(Command_Spell.For))]
internal static class SpellButton
{
    private static void Postfix(Pawn pawn, SpellDef spell, Command_Spell __result)
    {
        if (__result == null) return;
        int cap = Mastery.CastCap(pawn, spell);
        if (cap == 0) __result.Disable(Mastery.Needs(Mastery.Required((int)spell.tier, 1)));
        else __result.level = Math.Min(__result.level, cap);
    }
}

[HarmonyPatch(typeof(Command_ShadowKeep), nameof(Command_ShadowKeep.SpellOf))]
internal static class ShadowKeep
{
    private static void Postfix(CompManaCore core, ref SpellDef __result)
    {
        if (__result != null && Mastery.Cap(core, __result) == 0) __result = null;
    }
}

[HarmonyPatch(typeof(HediffComp_Summoned), "RunOf")]
internal static class CompanionOrigin
{
    // A summon stores the inherited rank and its kind, but not the summoning
    // spell. Resolve that tier for old and new companions. Tag only native
    // companion actions, never a generic echo or the mage's own version.
    private static readonly Dictionary<PawnKindDef, SpellDef> ByKind = new();
    private static readonly ConditionalWeakTable<SpellRun, SpellDef> Origins = new();

    internal static bool TryGet(SpellRun run, out SpellDef origin) =>
        Origins.TryGetValue(run, out origin);

    private static void Postfix(Pawn p, SpellRun __result)
    {
        if (__result == null || p?.kindDef == null) return;
        if (!ByKind.TryGetValue(p.kindDef, out var origin))
        {
            foreach (var candidate in DefDatabase<SpellDef>.AllDefsListForReading)
            {
                if (candidate.cast?.effects == null) continue;
                foreach (var effect in candidate.cast.effects)
                    if (effect is SpellEffect_Summon summoning && summoning.kind == p.kindDef &&
                        (origin == null || candidate.tier > origin.tier))
                        origin = candidate;
            }
            ByKind[p.kindDef] = origin;
        }
        if (origin != null) Origins.Add(__result, origin);
    }
}
