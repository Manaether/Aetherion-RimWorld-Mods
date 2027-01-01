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
    private const float DefaultCriticalWeight = 0.25f;

    private static bool IsCritical(PassionDef def) => def.defName == "VSE_Critical";

    internal static bool IsAllowed(PassionDef def) =>
        def == PassionDefOf.None || def == PassionDefOf.Minor || def == PassionDefOf.Major || IsCritical(def);

    // VSE reapplies saved weights after loading definitions and when settings change.
    // Leave its settings dictionary, PassionManager indices and all pawn data intact.
    [HarmonyPostfix]
    internal static void Apply()
    {
        foreach (var def in DefDatabase<PassionDef>.AllDefsListForReading)
        {
            if (!IsAllowed(def))
            {
                def.commonality = 0f;
                def.randomForBabies = false;
            }
            else if (IsCritical(def) && !(def.commonality > 0f))
            {
                def.commonality = DefaultCriticalWeight;
            }
        }

        // Generation may exclude both bad passions and a second Critical.
        if (PassionDefOf.Minor.commonality <= 0f && PassionDefOf.Major.commonality <= 0f)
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

[HarmonyPatch(typeof(VSE_ChoiceLetter_GrowthMoment_MakeChoices_Patch),
    nameof(VSE_ChoiceLetter_GrowthMoment_MakeChoices_Patch.ChooseIncrementedPassion))]
internal static class GrowthUpgrade
{
    [HarmonyPostfix]
    static void Postfix(ref Passion __result)
    {
        if (!PassionPolicy.IsAllowed(PassionManager.PassionToDef(__result)))
            __result = Passion.Major;
    }
}

[HarmonyPatch(typeof(PassionUtilities), nameof(PassionUtilities.ChangePassion))]
internal static class CyclePassions
{
    [HarmonyPostfix]
    static void Postfix(int offset, ref Passion __result)
    {
        if (offset == 0) return;
        var selected = PassionManager.PassionToDef(__result);
        if (PassionPolicy.IsAllowed(selected)) return;

        // VSE cycles by learn rate without consulting the generation weights.
        var sorted = PassionManager.Passions.ToList();
        sorted.SortBy(d => d.learnRateFactor);
        int index = sorted.IndexOf(selected);
        for (int i = 0; i < sorted.Count; i++)
        {
            index = (index + Math.Sign(offset) + sorted.Count) % sorted.Count;
            if (!PassionPolicy.IsAllowed(sorted[index])) continue;
            __result = (Passion)sorted[index].index;
            return;
        }
    }
}
