using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using VSE;
using VSE.Passions;

namespace Aetherion.AlphaSkillsExpertiseOnly;

[StaticConstructorOnStartup]
internal static class Startup
{
    static Startup()
    {
        new Harmony("manaether.aetherion.alphaskillsexpertiseonly").PatchAll(typeof(Startup).Assembly);
        PassionPolicy.Apply();
    }
}

[HarmonyPatch(typeof(SkillsMod), "ApplySettings")]
internal static class PassionPolicy
{
    internal static bool IsAlpha(PassionDef def)
    {
        var pack = def.modContentPack;
        return string.Equals(pack?.PackageIdPlayerFacing ?? pack?.PackageId,
            "sarg.alphaskills", StringComparison.OrdinalIgnoreCase);
    }

    // VSE reapplies saved weights after loading definitions and when settings change.
    // Leave its settings dictionary, PassionManager indices and all pawn data intact.
    [HarmonyPostfix]
    internal static void Apply()
    {
        var defs = DefDatabase<PassionDef>.AllDefsListForReading;
        foreach (var def in defs)
        {
            if (!IsAlpha(def)) continue;
            def.commonality = 0f;
            def.randomForBabies = false;
        }

        // VSE needs a positive weight even when it excludes bad and repeated critical passions.
        if (!defs.Any(d => d.commonality > 0f && !d.isBad && !d.IsCritical))
            PassionDefOf.Minor.commonality = 1f;
    }
}

[HarmonyPatch(typeof(VSE_ChoiceLetter_GrowthMoment_MakeChoices_Patch), "AddRandomBadPassion")]
internal static class GrowthPool
{
    // This optional roll dereferences the selected def even if every weight is zero.
    [HarmonyPrefix]
    static bool Prefix() => DefDatabase<PassionDef>.AllDefs.Any(d => d.randomForBabies && d.commonality > 0f);
}

[HarmonyPatch(typeof(PassionUtilities), nameof(PassionUtilities.ChangePassion))]
internal static class CyclePassions
{
    [HarmonyPostfix]
    static void Postfix(int offset, ref Passion __result)
    {
        if (offset == 0) return;
        var selected = PassionManager.PassionToDef(__result);
        if (!PassionPolicy.IsAlpha(selected)) return;

        // VSE cycles by learn rate without consulting the generation weights.
        var sorted = PassionManager.Passions.ToList();
        sorted.SortBy(d => d.learnRateFactor);
        int index = sorted.IndexOf(selected);
        for (int i = 0; i < sorted.Count; i++)
        {
            index = (index + Math.Sign(offset) + sorted.Count) % sorted.Count;
            if (PassionPolicy.IsAlpha(sorted[index])) continue;
            __result = (Passion)sorted[index].index;
            return;
        }
    }
}
