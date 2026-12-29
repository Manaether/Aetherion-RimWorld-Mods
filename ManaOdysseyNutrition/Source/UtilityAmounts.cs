using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ManaOdyssey;
using ManaOdyssey.Core;
using Verse;

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

internal static class UtilityAmounts
{
    // Round at the same point as native Make. Keep integers valid for invalid third-party
    // stat values without introducing a gameplay ceiling on equipment bonuses.
    internal static int Goods(float raw) => !float.IsFinite(raw) ? 1 :
        (int)Math.Clamp(Math.Round((double)raw), 1d, int.MaxValue);

    internal static bool IsSmelt(SpellContext ctx) => Options.Enabled && Options.Smelt && ctx?.spell?.defName is
        "MO_Spell_Metal_Smelt" or "MO_Spell_Gold_Smelt" or "MO_Spell_Rust_Smelt" or "MO_Spell_Damascus_Smelt";

    internal static float Steel(float original, SpellContext ctx)
    {
        if (!IsSmelt(ctx) || original <= 0f) return original;
        // The native radius already grows. Apply the gentler native plant-growth curve per chunk.
        return Goods(Options.SmeltBase * ctx.LevelScale * MathF.Sqrt(Math.Max(.01f, ctx.potency)));
    }

    internal static float Joy(float original, SpellContext ctx)
    {
        if (!Options.Enabled || original <= 0f) return original;
        int basis = ctx?.spell?.defName switch
        {
            "MO_Spell_Love_Cheer" or "MO_Spell_Idol_Cheer" or "MO_Spell_Despair_Cheer"
                or "MO_Spell_Devotion_Cheer" when Options.Cheer => Options.CheerBase,
            "MO_Spell_Explosion_Firework" or "MO_Spell_Hanabi_Firework" or "MO_Spell_Ion_Firework"
                or "MO_Spell_BlackPowder_Firework" when Options.Firework => Options.FireworkBase,
            _ => -1
        };
        return basis < 0 ? original : Scale(ctx, basis / 100f);
    }

    private static float Scale(SpellContext ctx, float basis)
    {
        float amount = ctx.Power(basis);
        return float.IsFinite(amount) ? Math.Max(0f, amount) : 0f;
    }

    internal static int BloodBase(SpellContext ctx) => ctx?.spell?.defName switch
    {
        "MO_Spell_Blood_Stanch" or "MO_Spell_Ichor_Stanch" or "MO_Spell_BlackBlood_Stanch"
            or "MO_Spell_Vampiric_Stanch" when Options.Stanch => Options.StanchBase,
        "MO_Spell_Light_Mend" or "MO_Spell_Moonlight_Mend" or "MO_Spell_Prismatic_Mend"
            or "MO_Spell_SolarFlare_Mend" when Options.Mend => Options.MendBase,
        _ => -1
    };

    internal static float Blood(float original, SpellContext ctx)
    {
        if (!Options.Enabled || original <= 0f) return original;
        int basis = BloodBase(ctx);
        return basis < 0 ? original : Scale(ctx, basis / 1000f);
    }

    internal static SpellEffect_Heal ForPatient(SpellEffect_Heal effect, SpellRun run)
    {
        float blood = Blood(effect.bloodLoss, run);
        if (blood == effect.bloodLoss) return effect;
        return new SpellEffect_Heal {
            bloodLoss = blood, amount = effect.amount, tend = effect.tend, tendQuality = effect.tendQuality,
            maxAge = effect.maxAge, scars = effect.scars, cure = effect.cure, sickness = effect.sickness
        };
    }
}

// Change the value being read, never the global effect or target list. The native code
// retains its eligibility checks, joy tolerance, mood memories and slag consumption.
[HarmonyPatch]
internal static class UtilityReads
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(SpellEffect_Transmute), nameof(SpellEffect_Transmute.Apply));
        yield return AccessTools.Method(typeof(SpellEffect_Thought), nameof(SpellEffect_Thought.Apply));
        yield return AccessTools.Method(typeof(SpellSummary), "Other");
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        bool steel = original.DeclaringType == typeof(SpellEffect_Transmute);
        var field = steel ? AccessTools.Field(typeof(SpellEffect_Transmute), nameof(SpellEffect_Transmute.ratio))
            : AccessTools.Field(typeof(SpellEffect_Thought), nameof(SpellEffect_Thought.joy));
        var scale = AccessTools.Method(typeof(UtilityAmounts), steel ? nameof(UtilityAmounts.Steel) : nameof(UtilityAmounts.Joy));
        int matches = 0;
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.opcode != OpCodes.Ldfld || !Equals(instruction.operand, field)) continue;
            matches++;
            yield return new CodeInstruction(original.IsStatic ? OpCodes.Ldarg_0 : OpCodes.Ldarg_1);
            yield return new CodeInstruction(OpCodes.Call, scale);
        }
        if (matches == 0) throw new InvalidOperationException("Missing Mana Odyssey field in " + original);
    }
}

[HarmonyPatch(typeof(SpellSummary), nameof(SpellSummary.Lines))]
internal static class UtilitySummary
{
    private static void Postfix(SpellContext ctx, ref List<string> __result)
    {
        if (!Options.Enabled || ctx?.Cast?.effects == null) return;
        foreach (var effect in ctx.Cast.effects)
        {
            if (effect is SpellEffect_Transmute smelt && UtilityAmounts.IsSmelt(ctx))
            {
                __result ??= new();
                __result.Add("- " + (Options.Prefix + "SteelYield").Translate(UtilityAmounts.Steel(smelt.ratio, ctx).Named("STEEL")));
            }
            if (effect is SpellEffect_Heal heal && heal.bloodLoss > 0 && UtilityAmounts.BloodBase(ctx) >= 0)
            {
                __result ??= new();
                float amount = UtilityAmounts.Blood(heal.bloodLoss, ctx) * ctx.PassiveFactor(PassiveStat.Healing);
                __result.Add("- " + (Options.Prefix + "BloodGain").Translate(amount.ToString("0.####").Named("AMOUNT")));
            }
        }
    }
}
