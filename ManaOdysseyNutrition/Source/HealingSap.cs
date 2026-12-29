using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using ManaOdyssey.Artefacts;
using RimWorld;
using Verse;
using Verse.AI;

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

internal static class HealingSap
{
    internal static bool Matches(SpellContext run) => run?.spell?.defName is
        "MO_Spell_Wood_HealingSap" or "MO_Spell_PetrifiedWood_HealingSap" or
        "MO_Spell_Mycelium_HealingSap" or "MO_Spell_Blossom_HealingSap";

    // Affinity variants copy the summoning spell and the summoned spell, while sharing the base PawnKindDef.

    internal static bool IsSproutling(SpellRun run) =>
        run.source is Pawn { kindDef.defName: "MO_Summon_Sproutling" };
}

[HarmonyPatch(typeof(SpellEffect_Feed), nameof(SpellEffect_Feed.Apply))]
internal static class SapNutrition
{
    // SpellContext.Power already combines effective rank and potency, including a summon's inheritance.
    internal static float Amount(float original, SpellContext context)
    {
        if (!Options.SapActive || !Options.ScaleFood || !HealingSap.Matches(context) || original <= 0f)
            return original;
        float value = context.Power(Options.BaseFood / 100f);
        return float.IsFinite(value) ? Math.Max(0f, value) : 0f;
    }

    // Replace the amount read by this invocation only. The original effect still chooses
    // its recipients and clamps their food bars, without mutating the shared definition.
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var nutrition = AccessTools.Field(typeof(SpellEffect_Feed), nameof(SpellEffect_Feed.nutrition));
        var amount = AccessTools.Method(typeof(SapNutrition), nameof(Amount));
        int matches = 0;
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.opcode != OpCodes.Ldfld || !Equals(instruction.operand, nutrition)) continue;
            matches++;
            yield return new CodeInstruction(OpCodes.Ldarg_1);
            yield return new CodeInstruction(OpCodes.Call, amount);
        }
        if (matches != 1) throw new InvalidOperationException("Unexpected Mana Odyssey nutrition implementation.");
    }
}

[HarmonyPatch(typeof(SpellSummary), nameof(SpellSummary.Lines))]
internal static class SapSummary
{
    private static void Postfix(SpellContext ctx, ref List<string> __result)
    {
        if (!Options.SapActive || !Options.ScaleFood || !HealingSap.Matches(ctx)) return;
        var feed = ctx.Cast?.effects?.Find(e => e is SpellEffect_Feed) as SpellEffect_Feed;
        if (feed == null) return;
        __result ??= new();
        string percent = (SapNutrition.Amount(feed.nutrition, ctx) * 100f).ToString("0.#");
        __result.Add("- " + "Aetherion_MONutrition_Gain".Translate(percent.Named("PERCENT")));
    }
}

[HarmonyPatch(typeof(SpellEffect_Heal), nameof(SpellEffect_Heal.Apply))]
internal static class SapHealing
{
    private static readonly SpellEffect_Heal RecentWounds = new() { maxAge = GenDate.TicksPerDay / 60f };

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo native = AccessTools.Method(typeof(SpellEffect_Heal), nameof(SpellEffect_Heal.HealOne));
        MethodInfo rebalance = AccessTools.Method(typeof(SapHealing), nameof(HealOne));
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.Calls(native))
            {
                // Preserve upstream target selection and add the run to the native per-patient arguments.
                yield return new CodeInstruction(OpCodes.Ldarg_1).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
                yield return new CodeInstruction(OpCodes.Call, rebalance);
            }
            else
                yield return instruction;
        }
    }

    private static void HealOne(SpellEffect_Heal effect, Pawn patient, float points, float factor, SpellRun run)
    {
        // Use the original per-patient routine on a local copy. Do not change the shared
        // definition, the HP budget, tending quality or the native healing passive.
        if (effect.bloodLoss > 0f)
            effect = UtilityAmounts.ForPatient(effect, run);
        if (!Options.SapActive || !HealingSap.Matches(run))
        {
            effect.HealOne(patient, points, factor);
            return;
        }

        if (Options.LimitSummons && HealingSap.IsSproutling(run))
        {
            int amount = Options.SummonHeal;
            if (amount <= 0 || !HasRecentInjury(patient)) return;
            if (SapPatientRecovery.TryUse(patient))
                RecentWounds.HealOne(patient, amount, 1f);
            return;
        }

        if (Options.ManualCureOnly && (effect.sickness || !effect.cure.NullOrEmpty()) && !SapPayment.WasPaid(run))
        {
            // HealOne's parameters already include native potency, level and healing passives.
            var noCure = new SpellEffect_Heal
            {
                bloodLoss = effect.bloodLoss,
                tend = effect.tend,
                tendQuality = effect.tendQuality,
                maxAge = effect.maxAge,
                scars = effect.scars
            };
            noCure.HealOne(patient, points, factor);
            return;
        }

        effect.HealOne(patient, points, factor);
    }

    private static bool HasRecentInjury(Pawn patient)
    {
        if (patient?.health == null || patient.Dead) return false;
        foreach (Hediff hediff in patient.health.hediffSet.hediffs)
            if (hediff is Hediff_Injury injury && !injury.IsPermanent() && injury.Severity > 0f &&
                injury.ageTicks <= GenDate.TicksPerDay)
                return true;
        return false;
    }
}

[HarmonyPatch(typeof(Pawn), nameof(Pawn.ExposeData))]
internal static class SapPatientRecovery
{
    private sealed class Recovery
    {
        public int LastHeal = -1;
    }

    private static readonly ConditionalWeakTable<Pawn, Recovery> Patients = new();

    internal static bool TryUse(Pawn patient)
    {
        int now = Find.TickManager.TicksGame;
        Recovery recovery = Patients.GetOrCreateValue(patient);
        if (recovery.LastHeal >= 0 && (long)now - recovery.LastHeal < Math.Max(1L, Options.PatientSeconds * 60L))
            return false;
        recovery.LastHeal = now;
        return true;
    }

    private static void Postfix(Pawn __instance)
    {
        const string label = "aetherionManaOdysseySapLastHealTick";
        if (Scribe.mode == LoadSaveMode.Saving && Patients.TryGetValue(__instance, out var existing))
        {
            int tick = existing.LastHeal;
            Scribe_Values.Look(ref tick, label, -1);
        }
        else if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            int tick = -1;
            Scribe_Values.Look(ref tick, label, -1);
            if (tick >= 0) Patients.GetOrCreateValue(__instance).LastHeal = tick;
        }
    }
}

[HarmonyPatch(typeof(JobDriver_ManaCast), "MakeNewToils")]
internal static class SapPayment
{
    private static readonly AccessTools.FieldRef<JobDriver_ManaCast, SpellRun> JobRun =
        AccessTools.FieldRefAccess<JobDriver_ManaCast, SpellRun>("run");
    private static readonly ConditionalWeakTable<SpellRun, object> Paid = new();
    private static readonly object Payment = new();

    [ThreadStatic]
    private static SpellRun releasing;

    internal static bool WasPaid(SpellRun run) =>
        run.source == null && !run.echo && Paid.TryGetValue(run, out _);

    private static IEnumerable<Toil> Postfix(IEnumerable<Toil> __result, JobDriver_ManaCast __instance)
    {
        foreach (Toil toil in __result)
        {
            if (toil.debugName == "ManaCast_Release" && toil.initAction != null)
            {
                Action release = toil.initAction;
                toil.initAction = () => Release(JobRun(__instance), __instance.job, release);
            }
            yield return toil;
        }
    }

    private static void Release(SpellRun run, Job job, Action release)
    {
        SpellRun previous = releasing;
        // The native release action pays before it schedules the delayed drop.
        // Mana AI starts an ordinary job, while the player's order sets playerForced.
        releasing = HealingSap.Matches(run) && job?.playerForced == true && run.source == null && !run.echo
            ? run : null;
        try { release(); }
        finally { releasing = previous; }
    }

    [HarmonyPatch(typeof(CompManaCast), nameof(CompManaCast.TrySpend))]
    internal static class Mana
    {
        private static void Postfix(CompManaCast __instance, float cost, bool __result)
        {
            if (releasing != null && __result && cost > 0f && !ManaCastUtility.FreeMana &&
                ReferenceEquals(releasing.caster, __instance.parent))
                Paid.GetValue(releasing, _ => Payment);
        }
    }

    [HarmonyPatch(typeof(CompArtefact), nameof(CompArtefact.Spend))]
    internal static class Artefact
    {
        private static void Postfix(CompArtefact __instance, bool __result)
        {
            if (releasing != null && __result && __instance.Gives(releasing.spell))
                Paid.GetValue(releasing, _ => Payment);
        }
    }
}
