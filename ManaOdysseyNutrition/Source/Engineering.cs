using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using RimWorld;
using UnityEngine;
using Verse;

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

internal static partial class Options
{
    internal static bool JumpstartEnabled { get; set; } = true;
    internal static int JumpstartEnergy { get; set; } = 5;
    internal static int JumpstartCooldown { get; set; } = 500;
    internal static bool FieldWeldEnabled { get; set; } = true;
    internal static int FieldWeldHealing { get; set; } = 10;
    internal static int FieldWeldCooldown { get; set; } = 45;
    internal static int FieldWeldRecentHours { get; set; } = 24;
    internal static bool ChargeEnabled { get; set; } = true;
    internal static int ChargeEnergy { get; set; } = 2;
    internal static bool ArcWeldEnabled { get; set; } = true;
    internal static int ArcWeldRepair { get; set; } = 5;
    internal static bool MendStoneEnabled { get; set; } = true;
    internal static int MendStoneRepair { get; set; } = 40;
    internal static bool ReinforceEnabled { get; set; } = true;
    internal static int ReinforceWard { get; set; } = 100;
    internal static bool TurnTheVanesEnabled { get; set; } = true;
    internal static int TurnTheVanesDuration { get; set; } = 120;

    internal static IEnumerable<Rule> EngineeringRules() => new Rule[]
    {
        new("JumpstartEnabled", true, v => JumpstartEnabled = v),
        new("JumpstartEnergy", 5, 1, 100, v => JumpstartEnergy = v, parent: "JumpstartEnabled"),
        new("JumpstartCooldown", 500, 1, 1200, v => JumpstartCooldown = v, " s", "JumpstartEnabled"),
        new("FieldWeldEnabled", true, v => FieldWeldEnabled = v),
        new("FieldWeldHealing", 10, 1, 100, v => FieldWeldHealing = v, parent: "FieldWeldEnabled"),
        new("FieldWeldCooldown", 45, 1, 300, v => FieldWeldCooldown = v, " s", "FieldWeldEnabled"),
        new("FieldWeldRecentHours", 24, 1, 168, v => FieldWeldRecentHours = v, " h", "FieldWeldEnabled"),
        new("ChargeEnabled", true, v => ChargeEnabled = v),
        new("ChargeEnergy", 2, 1, 50, v => ChargeEnergy = v, parent: "ChargeEnabled"),
        new("ArcWeldEnabled", true, v => ArcWeldEnabled = v),
        new("ArcWeldRepair", 5, 1, 50, v => ArcWeldRepair = v, parent: "ArcWeldEnabled"),
        new("MendStoneEnabled", true, v => MendStoneEnabled = v),
        new("MendStoneRepair", 40, 1, 300, v => MendStoneRepair = v, parent: "MendStoneEnabled"),
        new("ReinforceEnabled", true, v => ReinforceEnabled = v),
        new("ReinforceWard", 100, 1, 500, v => ReinforceWard = v, parent: "ReinforceEnabled"),
        new("TurnTheVanesEnabled", true, v => TurnTheVanesEnabled = v),
        new("TurnTheVanesDuration", 120, 1, 600, v => TurnTheVanesDuration = v, " s", "TurnTheVanesEnabled"),
    };
}

[StaticConstructorOnStartup]
internal static class EngineeringStartup
{
    static EngineeringStartup()
    {
        if (!Options.Enabled || !Harmony.HasAnyPatches(Options.Id)) return;
        EngineeringBalance.Apply(DefDatabase<SpellDef>.AllDefs,
            DefDatabase<AffinityVariantDef>.AllDefs);
        foreach (var spell in DefDatabase<SpellDef>.AllDefs)
            if (EngineeringBalance.AdjustedEffect(spell) is SpellEffect_MechPower)
                spell.description = (Options.Prefix + "JumpDescription").Translate().ToString();
    }
}

internal static class EngineeringBalance
{
    private sealed record Tuning(Type Effect, int Value, int Cooldown = 0, bool Pulsed = false, int InjuryHours = 0);
    private sealed record Slot(SpellEffect Effect, int Index, int PulseIndex = -1);

    private static readonly MethodInfo CloneMethod = AccessTools.Method(typeof(object), "MemberwiseClone");
    private static readonly ConditionalWeakTable<SpellDef, SpellEffect> Applied = new();

    internal static IReadOnlyDictionary<string, string> VariantParents(IEnumerable<AffinityVariantDef> variants) =>
        variants.Where(v => !string.IsNullOrEmpty(v.defName) && !string.IsNullOrEmpty(v.parent))
            .ToDictionary(v => v.defName, v => v.parent, StringComparer.Ordinal);

    internal static string CanonicalName(SpellDef spell, IReadOnlyDictionary<string, string> parents)
    {
        if (spell?.defName == null || string.IsNullOrEmpty(spell.affinity) ||
            !parents.TryGetValue(spell.affinity, out string parent)) return spell?.defName;
        string prefix = "MO_Spell_" + spell.affinity + "_";
        return spell.defName.StartsWith(prefix, StringComparison.Ordinal)
            ? "MO_Spell_" + parent + "_" + spell.defName.Substring(prefix.Length)
            : spell.defName;
    }

    private static Tuning For(string canonicalName) => canonicalName switch
    {
        "MO_Spell_Metal_Jumpstart" when Options.JumpstartEnabled =>
            new(typeof(SpellEffect_MechPower), Options.JumpstartEnergy, Options.JumpstartCooldown),
        "MO_Spell_Metal_FieldWeld" when Options.FieldWeldEnabled =>
            new(typeof(SpellEffect_Heal), Options.FieldWeldHealing, Options.FieldWeldCooldown,
                InjuryHours: Options.FieldWeldRecentHours),
        "MO_Spell_Lightning_Charge" when Options.ChargeEnabled =>
            new(typeof(SpellEffect_Power), Options.ChargeEnergy, Pulsed: true),
        "MO_Spell_Lightning_ArcWeld" when Options.ArcWeldEnabled =>
            new(typeof(SpellEffect_Repair), Options.ArcWeldRepair, Pulsed: true),
        "MO_Spell_Earth_MendStone" when Options.MendStoneEnabled =>
            new(typeof(SpellEffect_Repair), Options.MendStoneRepair),
        "MO_Spell_Metal_Reinforce" when Options.ReinforceEnabled =>
            new(typeof(SpellEffect_Fortify), Options.ReinforceWard),
        "MO_Spell_Wind_TurnTheVanes" when Options.TurnTheVanesEnabled =>
            new(typeof(SpellEffect_PowerBoost), Options.TurnTheVanesDuration),
        _ => null,
    };

    internal static void Apply(IEnumerable<SpellDef> defs, IEnumerable<AffinityVariantDef> variants)
    {
        if (!Options.Enabled) return;
        var parents = VariantParents(variants);
        var targets = new List<(SpellDef Spell, string Name, Tuning Tuning, Slot Slot)>();
        var originals = new Dictionary<string, (float Value, float Cooldown)>(StringComparer.Ordinal);
        foreach (SpellDef spell in defs)
        {
            if (spell?.cast?.effects == null || Applied.TryGetValue(spell, out _)) continue;
            string name = CanonicalName(spell, parents);
            Tuning tuning = For(name);
            if (tuning == null) continue;
            Slot slot = FindSlot(spell.cast.effects, tuning);
            if (slot == null) continue;
            targets.Add((spell, name, tuning, slot));
            if (spell.defName == name) originals.TryAdd(name, (ValueOf(slot.Effect), spell.cast.cooldown));
        }

        // Variant XML is already resolved. Keep each variant's own ratio to its parent's
        // original value, and change only this spell's independent cast/effect graph.
        foreach (var (spell, name, tuning, slot) in targets)
        {
            bool isVariant = originals.TryGetValue(name, out var baseline) && spell.defName != name;
            float value = isVariant ? WithVariant(tuning.Value, ValueOf(slot.Effect), baseline.Value) : tuning.Value;
            var effect = Copy(slot.Effect);
            SetValue(effect, value, tuning.InjuryHours);

            var cast = Copy(spell.cast);
            if (tuning.Cooldown != 0)
                cast.cooldown = isVariant ? WithVariant(tuning.Cooldown, cast.cooldown, baseline.Cooldown) : tuning.Cooldown;
            cast.effects = new List<SpellEffect>(spell.cast.effects);
            if (slot.PulseIndex >= 0)
            {
                var pulse = Copy((SpellEffect_Barrage)cast.effects[slot.Index]);
                pulse.effects = new List<SpellEffect>(pulse.effects);
                pulse.effects[slot.PulseIndex] = effect;
                cast.effects[slot.Index] = pulse;
            }
            else cast.effects[slot.Index] = effect;

            spell.cast = cast;
            Applied.Add(spell, effect);
        }
    }

    private static float WithVariant(int value, float variant, float original) =>
        original > 0f ? value * (variant / original) : value;

    private static T Copy<T>(T instance) where T : class => (T)CloneMethod.Invoke(instance, null);

    private static Slot FindSlot(List<SpellEffect> effects, Tuning tuning)
    {
        Slot found = null;
        for (int i = 0; i < effects.Count; i++)
        {
            if (!tuning.Pulsed && effects[i]?.GetType() == tuning.Effect)
            {
                if (found != null) return null;
                found = new Slot(effects[i], i);
            }
            else if (tuning.Pulsed && effects[i] is SpellEffect_Barrage { bound: true, effects: not null } pulse)
            {
                for (int j = 0; j < pulse.effects.Count; j++)
                {
                    if (pulse.effects[j]?.GetType() != tuning.Effect) continue;
                    if (found != null) return null;
                    found = new Slot(pulse.effects[j], i, j);
                }
            }
        }
        return found;
    }

    private static float ValueOf(SpellEffect effect) => effect switch
    {
        SpellEffect_MechPower power => power.energy,
        SpellEffect_Heal heal => heal.amount,
        SpellEffect_Power battery => battery.energy,
        SpellEffect_Repair repair => repair.amount,
        SpellEffect_Fortify fortify => fortify.points,
        SpellEffect_PowerBoost boost => boost.duration,
        _ => throw new ArgumentOutOfRangeException(nameof(effect)),
    };

    private static void SetValue(SpellEffect effect, float value, int injuryHours)
    {
        switch (effect)
        {
            case SpellEffect_MechPower power:
                power.energy = value;
                break;
            case SpellEffect_Heal heal:
                heal.amount = value;
                heal.scars = false;
                heal.maxAge = (long)injuryHours * GenDate.TicksPerHour / 60f;
                break;
            case SpellEffect_Power battery:
                battery.energy = value;
                break;
            case SpellEffect_Repair repair:
                repair.amount = value;
                break;
            case SpellEffect_Fortify fortify:
                fortify.points = value;
                break;
            case SpellEffect_PowerBoost boost:
                boost.duration = value;
                break;
        }
    }

    internal static SpellEffect AdjustedEffect(SpellDef spell) =>
        spell != null && Applied.TryGetValue(spell, out var effect) ? effect : null;
}

[HarmonyPatch(typeof(SpellSummary), nameof(SpellSummary.Lines))]
internal static class EngineeringSummary
{
    private static NamedArgument Number(float value, string name) => value.ToString("0.##").Named(name);
    private static string Text(string key, params NamedArgument[] arguments) =>
        ("Aetherion_MONutrition_" + key).Translate(arguments).ToString();

    private static void Postfix(SpellContext ctx, ref List<string> __result)
    {
        string line = EngineeringBalance.AdjustedEffect(ctx?.spell) switch
        {
            SpellEffect_MechPower power => Text("JumpstartSummary", Number(ctx.Power(power.energy), "ENERGY")),
            SpellEffect_Heal heal => Text("FieldWeldSummary", Number(heal.maxAge * 60f / GenDate.TicksPerHour, "HOURS")),
            SpellEffect_Power battery => Text("ChargeSummary", Number(ctx.Power(battery.energy), "ENERGY"),
                Number(ctx.Size(battery.radius), "RADIUS")),
            SpellEffect_Repair repair when repair.mechs => Text("ArcWeldSummary",
                Number(Mathf.RoundToInt(ctx.Power(repair.amount)), "BUILDING"), Number(ctx.Power(repair.amount), "MECH"),
                Number(ctx.Size(repair.radius), "RADIUS")),
            SpellEffect_Repair repair => Text("MendStoneSummary", Number(Mathf.RoundToInt(ctx.Power(repair.amount)), "HP"),
                Number(ctx.Size(repair.radius), "RADIUS")),
            SpellEffect_Fortify fortify => Text("ReinforceSummary",
                Number(ctx.Power(fortify.points) * ctx.PassiveFactor(PassiveStat.Ward), "POINTS"),
                Number(ctx.Time(fortify.duration), "SECONDS"), Number(ctx.Size(fortify.radius), "RADIUS")),
            SpellEffect_PowerBoost boost => Text("TurnTheVanesSummary", Number(ctx.Time(boost.duration), "SECONDS"),
                Number(ctx.Size(boost.radius), "RADIUS")),
            _ => null,
        };
        if (line == null) return;
        __result ??= new List<string>();
        __result.Add("- " + line);
    }
}
