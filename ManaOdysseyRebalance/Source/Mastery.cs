using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using ManaOdyssey.Core;
using ManaOdyssey.Artefacts;
using Verse;

namespace Aetherion.ManaOdysseyRebalance;

internal static class Mastery
{
    // Each row is the first permanent stage for ranks 1–2, 3–4 and 5.
    private static readonly int[,] Stages = {
        { 0, 3, 6 }, { 3, 6, 9 }, { 6, 9, 12 }, { 9, 12, 15 },
        { 12, 15, 17 }, { 15, 16, 17 }, { 17, 17, 17 }
    };

    internal static int Required(int tier, int rank)
    {
        tier = Math.Clamp(tier, 0, 6);
        int step = rank >= 5 && Options.Mastery ? 2 : rank >= 3 && Options.Middle ? 1 : 0;
        int gate = Stages[tier, step];
        // Stricter player settings still apply. The rebalance always provides a floor.
        return Math.Max(gate, MagicTree.StageForTier[tier]);
    }

    private static readonly AccessTools.FieldRef<CompManaCore, float> Lent =
        AccessTools.FieldRefAccess<CompManaCore, float>("lent");
    private sealed class StageCache
    {
        internal float hours = float.NaN;
        internal int stage;
    }
    private static readonly ConditionalWeakTable<CompManaCore, StageCache> StagesByCore = new();

    internal static int Permanent(CompManaCore core)
    {
        // Use the same hours that CompManaCore.Reached uses for advancement.
        // Recompute only on actual change, including the end of Future Self.
        float hours = Math.Max(0f, core.Refined - (Options.Borrowed ? 0f : Lent(core)));
        StageCache cache = StagesByCore.GetOrCreateValue(core);
        if (cache.hours != hours)
        {
            cache.stage = CoreStage.At(hours, out _);
            cache.hours = hours;
        }
        return cache.stage;
    }

    internal static int Cap(CompManaCore core, SpellDef spell)
    {
        int tier = (int)spell.tier;
        int stage = Permanent(core);
        if (stage < Required(tier, 1)) return 0;
        if (stage < Required(tier, 3)) return 2;
        return stage < Required(tier, 5) ? 4 : 5;
    }

    internal static int NextStage(CompManaCore core, SpellDef spell) =>
        Required((int)spell.tier, core.LevelOf(spell) + 1);

    internal static int CastCap(Pawn pawn, SpellDef spell, bool direct = true)
    {
        CompManaCore core = pawn?.TryGetComp<CompManaCore>();
        if (core == null || spell == null) return MagicTree.MaxLevel;
        // An item can supply its own charges and fixed rank even to a non-mage.
        // Artefact.For excludes learned spells. A copied cast cannot claim that exemption.
        if (direct && core.LevelOf(spell) == 0 && Artefact.For(pawn, spell) != null)
            return MagicTree.MaxLevel;
        return Cap(core, spell);
    }

    internal static string Needs(int stage) =>
        LanguageDatabase.activeLanguage == null ? $"Requires permanent core stage {stage}" :
        "Aetherion_MO_NeedsCore".Translate(CoreStage.Label(stage).Named("CORE"), stage.Named("STAGE")).ToString();
}
