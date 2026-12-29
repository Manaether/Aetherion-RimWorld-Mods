using HarmonyLib;
using ManaOdyssey;
using ManaOdyssey.Core;
using ManaOdyssey.Forge;
using Verse;

namespace Aetherion.ManaOdysseyRebalance;

[HarmonyPatch(typeof(MagicTree), nameof(MagicTree.CanLearn))]
internal static class TreePurchase
{
    private static void Postfix(CompManaCore core, MagicTree.Node n, ref bool __result)
    {
        if (__result && n.IsSpell)
            __result = Mastery.Permanent(core) >= Mastery.NextStage(core, n.spell);
    }
}

[HarmonyPatch(typeof(CompManaCore), nameof(CompManaCore.CanRead))]
internal static class Grimoire
{
    private static void Postfix(CompManaCore __instance, SpellDef spell, ref AcceptanceReport __result)
    {
        if (!__result.Accepted) return;
        int need = Mastery.NextStage(__instance, spell);
        if (Mastery.Permanent(__instance) < need) __result = Mastery.Needs(need);
    }
}

[HarmonyPatch(typeof(GameComponent_Spellforge), nameof(GameComponent_Spellforge.CannotInscribe))]
internal static class ForgePreview
{
    private static void Postfix(SpellRecipe shaped, Pawn mage, ref string __result)
    {
        if (__result != null || shaped == null) return;
        var core = mage?.TryGetComp<CompManaCore>();
        int need = Mastery.Required(shaped.tier, 1);
        if (core != null && Mastery.Permanent(core) < need) __result = Mastery.Needs(need);
    }
}

[HarmonyPatch(typeof(CompManaCore), nameof(CompManaCore.LearnForged))]
internal static class ForgePurchase
{
    private static bool Prefix(CompManaCore __instance, SpellDef spell) =>
        spell == null || Mastery.Cap(__instance, spell) > 0;
}
