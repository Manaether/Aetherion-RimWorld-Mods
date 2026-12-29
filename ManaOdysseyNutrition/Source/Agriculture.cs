using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using RimWorld;
using UnityEngine;
using Verse;

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

internal static partial class Options
{
    internal static bool RipenEnabled { get; set; } = true;
    internal static int RipenDaysPercent { get; set; } = 40;
    internal static int RipenRadius { get; set; } = 3;
    internal static int RipenCooldown { get; set; } = 180;
    internal static bool FastForwardEnabled { get; set; } = true;
    internal static int FastForwardDaysPercent { get; set; } = 25;
    internal static bool GroveEnabled { get; set; } = true;
    internal static int GroveGrowthPercent { get; set; } = 25;
    internal static bool PreserveEnabled { get; set; } = true;
    internal static int PreserveDuration { get; set; } = 120;
    internal static int PreserveCooldown { get; set; } = 180;

    internal static IEnumerable<Rule> AgricultureRules() => new Rule[]
    {
        new("RipenEnabled", true, v => RipenEnabled = v),
        new("RipenDaysPercent", 40, 0, 200, v => RipenDaysPercent = v, "%", "RipenEnabled"),
        new("RipenRadius", 3, 1, 8, v => RipenRadius = v, parent: "RipenEnabled"),
        new("RipenCooldown", 180, 5, 600, v => RipenCooldown = v, " s", "RipenEnabled"),
        new("FastForwardEnabled", true, v => FastForwardEnabled = v),
        new("FastForwardDaysPercent", 25, 0, 100, v => FastForwardDaysPercent = v, "%", "FastForwardEnabled"),
        new("GroveEnabled", true, v => GroveEnabled = v),
        new("GroveGrowthPercent", 25, 5, 100, v => GroveGrowthPercent = v, "%", "GroveEnabled"),
        new("PreserveEnabled", true, v => PreserveEnabled = v),
        new("PreserveDuration", 120, 10, 600, v => PreserveDuration = v, " s", "PreserveEnabled"),
        new("PreserveCooldown", 180, 5, 600, v => PreserveCooldown = v, " s", "PreserveEnabled"),
    };
}

[StaticConstructorOnStartup]
internal static class AgricultureStartup
{
    static AgricultureStartup()
    {
        if (!Options.Enabled || !Harmony.HasAnyPatches(Options.Id)) return;
        foreach (var id in AgricultureBalance.DefNames)
            AgricultureBalance.Apply(DefDatabase<SpellDef>.GetNamedSilentFail(id), localize: true);
    }
}

internal static class AgricultureBalance
{
    internal const string Ripen = "MO_Spell_Time_Ripen";
    internal const string FastForward = "MO_Spell_Time_FastForward";
    internal const string Grove = "MO_Spell_Wood_RaiseGrove";
    internal const string Preserve = "MO_Spell_Ice_Preserve";
    private static readonly Dictionary<string, string> Families = BuildFamilies();
    internal static IEnumerable<string> DefNames => Families.Keys;

    private static Dictionary<string, string> BuildFamilies()
    {
        var spells = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [Ripen] = Ripen, [FastForward] = FastForward, [Grove] = Grove, [Preserve] = Preserve,
        };
        foreach (string affinity in new[] { "SilverHours", "Verdigris", "ObsidianHours" })
        {
            spells.Add($"MO_Spell_{affinity}_Ripen", Ripen);
            spells.Add($"MO_Spell_{affinity}_FastForward", FastForward);
        }
        foreach (string affinity in new[] { "PetrifiedWood", "Mycelium", "Blossom" })
            spells.Add($"MO_Spell_{affinity}_RaiseGrove", Grove);
        foreach (string affinity in new[] { "BlackIce", "AncientIce", "DiamondDust" })
            spells.Add($"MO_Spell_{affinity}_Preserve", Preserve);
        return spells;
    }

    internal static string Family(SpellDef spell) =>
        spell?.defName is { } id && Families.TryGetValue(id, out string family) ? family : null;

    internal static void Apply(SpellDef spell, bool localize)
    {
        if (!Options.Enabled || spell?.cast?.effects == null) return;
        string description;
        switch (Family(spell))
        {
            case Ripen when Options.RipenEnabled && Effect<SpellEffect_Grow>(spell) is { } grow:
                grow.days = Options.RipenDaysPercent / 100f;
                grow.radius = Options.RipenRadius;
                grow.harvestable = false;
                spell.cast.cooldown = Options.RipenCooldown;
                description = "RipenDescription";
                break;
            case FastForward when Options.FastForwardEnabled && ChannelGrowth(spell) is { } pulse:
                pulse.days = Options.FastForwardDaysPercent / 100f;
                description = "FastForwardDescription";
                break;
            case Grove when Options.GroveEnabled && Effect<SpellEffect_Plant>(spell) is { } trees:
                trees.growth = Options.GroveGrowthPercent / 100f;
                trees.wipe = false;
                description = spell.defName == Grove ? "GroveDescription" : null;
                break;
            case Preserve when Options.PreserveEnabled && Effect<SpellEffect_Preserve>(spell) is { } freeze:
                freeze.duration = Options.PreserveDuration;
                spell.cast.cooldown = Options.PreserveCooldown;
                description = "PreserveDescription";
                break;
            default:
                return;
        }
        if (localize && description != null) spell.description = (Options.Prefix + description).Translate().ToString();
    }

    internal static T Effect<T>(SpellDef spell) where T : SpellEffect =>
        spell?.cast?.effects?.OfType<T>().FirstOrDefault();

    internal static SpellEffect_Grow ChannelGrowth(SpellDef spell) =>
        Effect<SpellEffect_Barrage>(spell)?.effects?.OfType<SpellEffect_Grow>().FirstOrDefault();

    internal static float GrowthScale(SpellContext context) =>
        context.LevelScale * Mathf.Sqrt(Mathf.Max(context.potency, 0.01f));
}

[HarmonyPatch(typeof(SpellEffect_Preserve), nameof(SpellEffect_Preserve.Apply))]
internal static class IcePreserveCast
{
    // Mana Odyssey 1.7 still exposes these vectors through its legacy Unity
    // assembly identity. Resolve the members against the game's loaded types.
    private delegate void FindTargets(SpellContext context, IntVec3 center, float radius, List<Thing> targets);

    private static readonly AccessTools.FieldRef<SpellMoment, Vector3> ImpactPosition =
        AccessTools.FieldRefAccess<SpellMoment, Vector3>("pos");
    private static readonly Func<SpellRun, Vector3> CasterPosition =
        AccessTools.PropertyGetter(typeof(SpellRun), "CasterPos").CreateDelegate<Func<SpellRun, Vector3>>();
    private static readonly FindTargets ThingsInArea =
        AccessTools.Method(typeof(SpellDef).Assembly.GetType("ManaOdyssey.SpellArea", throwOnError: true), "Things")
            .CreateDelegate<FindTargets>();

    private static bool Prefix(SpellEffect_Preserve __instance, SpellRun run, SpellMoment moment)
    {
        if (!Options.Enabled || !Options.PreserveEnabled || AgricultureBalance.Family(run.spell) != AgricultureBalance.Preserve)
            return true;
        if (run.map == null) return false;

        var center = (__instance.at == SpellAnchor.Caster ? CasterPosition(run) : ImpactPosition(moment)).ToIntVec3();
        int ticks = Mathf.Max(1, Mathf.RoundToInt(run.Time(__instance.duration) * 60f));
        var targets = new List<Thing>();
        ThingsInArea(run, center, __instance.radius, targets);
        foreach (Thing target in targets)
            if (!target.Destroyed && target.TryGetComp<CompRottable>() is { } rot)
                IcePreserveTimers.Extend(rot, ticks);
        return false;
    }
}

internal static class IcePreserveTimers
{
    private sealed class Timer
    {
        internal int Remaining;
    }

    private static readonly ConditionalWeakTable<CompRottable, Timer> timers = new();

    internal static void Extend(CompRottable rot, int ticks)
    {
        var timer = timers.GetOrCreateValue(rot);
        timer.Remaining = Math.Max(timer.Remaining, ticks);
    }

    internal static int Remaining(CompRottable rot) =>
        timers.TryGetValue(rot, out Timer timer) ? timer.Remaining : 0;

    // Use the item's simulated time so its timer travels with it when moved or
    // loaded. A tick straddling expiry advances rot only for the unfrozen part.
    internal static void Consume(CompRottable rot, ref int delta)
    {
        if (delta <= 0 || !timers.TryGetValue(rot, out Timer timer)) return;
        int frozen = Math.Min(timer.Remaining, delta);
        timer.Remaining -= frozen;
        delta -= frozen;
        if (timer.Remaining == 0) timers.Remove(rot);
    }

    internal static void Merge(CompRottable receiver, CompRottable donor, int count)
    {
        if (donor == null || count <= 0) return;
        int a = Remaining(receiver), b = Remaining(donor);
        if (a == b) return;
        long own = receiver.parent.stackCount;
        int blended = (int)((a * own + (long)b * count) / (own + count));
        if (blended > 0) timers.GetOrCreateValue(receiver).Remaining = blended;
        else timers.Remove(receiver);
    }

    internal static void Expose(CompRottable rot)
    {
        int ticks = Remaining(rot);
        Scribe_Values.Look(ref ticks, "aetherionIcePreserveTicks", 0);
        if (Scribe.mode == LoadSaveMode.LoadingVars && ticks > 0) Extend(rot, ticks);
    }
}

// Both the interval and rare tick entry points converge here in RimWorld 1.7.
// Bypass progression before it can destroy food or damage a corpse.
[HarmonyPatch(typeof(CompRottable), "TickInterval")]
internal static class IcePreserveRotTick
{
    private static bool Prefix(CompRottable __instance, ref int delta)
    {
        IcePreserveTimers.Consume(__instance, ref delta);
        return delta > 0;
    }
}

[HarmonyPatch(typeof(CompRottable), nameof(CompRottable.PostExposeData))]
internal static class IcePreserveSave
{
    private static void Postfix(CompRottable __instance) => IcePreserveTimers.Expose(__instance);
}

// CompRottable blends rot by count before changing stack sizes. Blend the
// remaining spell time in the same proportions, including partial transfers.
[HarmonyPatch(typeof(CompRottable), nameof(CompRottable.PreAbsorbStack))]
internal static class IcePreserveMerge
{
    private static void Postfix(CompRottable __instance, Thing otherStack, int count) =>
        IcePreserveTimers.Merge(__instance, otherStack.TryGetComp<CompRottable>(), count);
}

[HarmonyPatch(typeof(CompRottable), nameof(CompRottable.PostSplitOff))]
internal static class IcePreserveSplit
{
    private static void Postfix(CompRottable __instance, Thing piece)
    {
        int remaining = IcePreserveTimers.Remaining(__instance);
        if (remaining > 0 && piece.TryGetComp<CompRottable>() is { } rot)
            IcePreserveTimers.Extend(rot, remaining);
    }
}

[HarmonyPatch(typeof(SpellSummary), nameof(SpellSummary.Lines))]
internal static class AgricultureTooltip
{
    private static string Number(float value) => value.ToString("0.##");

    private static void Postfix(SpellContext ctx, ref List<string> __result)
    {
        if (!Options.Enabled || ctx?.spell == null) return;
        TaggedString line;
        switch (AgricultureBalance.Family(ctx.spell))
        {
            case AgricultureBalance.Ripen when Options.RipenEnabled && AgricultureBalance.Effect<SpellEffect_Grow>(ctx.spell) is { } grow:
                line = (Options.Prefix + "RipenSummary").Translate(
                    Number(grow.days * AgricultureBalance.GrowthScale(ctx)).Named("DAYS"), Number(ctx.Size(grow.radius)).Named("RADIUS"));
                break;
            case AgricultureBalance.FastForward when Options.FastForwardEnabled && AgricultureBalance.ChannelGrowth(ctx.spell) is { } pulse:
                line = (Options.Prefix + "FastForwardSummary").Translate(
                    Number(pulse.days * AgricultureBalance.GrowthScale(ctx)).Named("DAYS"), Number(ctx.Size(pulse.radius)).Named("RADIUS"));
                break;
            case AgricultureBalance.Grove when Options.GroveEnabled && AgricultureBalance.Effect<SpellEffect_Plant>(ctx.spell) is { } trees:
                line = (Options.Prefix + "GroveSummary").Translate(
                    Mathf.Max(1, Mathf.RoundToInt(trees.count * AgricultureBalance.GrowthScale(ctx))).Named("COUNT"),
                    trees.growth.ToStringPercent().Named("GROWTH"), Number(ctx.Size(trees.radius)).Named("RADIUS"));
                break;
            case AgricultureBalance.Preserve when Options.PreserveEnabled && AgricultureBalance.Effect<SpellEffect_Preserve>(ctx.spell) is { } freeze:
                line = (Options.Prefix + "PreserveSummary").Translate(
                    Number(ctx.Time(freeze.duration)).Named("SECONDS"), Number(ctx.Size(freeze.radius)).Named("RADIUS"));
                break;
            default:
                return;
        }
        (__result ??= new List<string>()).Add("- " + line.ToString());
    }
}
