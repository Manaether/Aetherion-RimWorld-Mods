using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using ManaOdyssey.Artefacts;
using ManaOdyssey.Core;
using RimWorld;
using Verse;
using Verse.AI;

namespace Aetherion.ManaOdysseyRebalance.Colony;

internal enum Aid { None, Stanch, Mend, HealingSap, Quicken, Cheer }

// Reuse Odyssey's staggered 90-tick mage checks. Its combat AI always goes first.
[HarmonyPatch(typeof(ManaCastAI), "Think")]
internal static partial class ColonyCasting
{
    private const string Stanch = "MO_Spell_Blood_Stanch";
    private const string Mend = "MO_Spell_Light_Mend";
    private const string HealingSap = "MO_Spell_Wood_HealingSap";
    private const string Quicken = "MO_Spell_Time_Quicken";

    private const string Cheer = "MO_Spell_Love_Cheer";

    // Optional ownership policy installed by the multiplayer add-on at startup.
    internal static Func<Pawn, Pawn, bool> SupportPolicy { get; set; }
    private static bool Permitted(Pawn caster, Pawn target) =>
        caster != null && target != null && caster.Faction == target.Faction &&
        (SupportPolicy?.Invoke(caster, target) ?? true);

    private static readonly Func<SpellContext, LocalTargetInfo, bool> CanAim =
        AccessTools.Method(typeof(ManaAim), "CanAim")?.CreateDelegate<Func<SpellContext, LocalTargetInfo, bool>>();

    // Fail closed on patched spells with altered targeting, extra effects or a blood price.
    internal static Aid Profile(SpellDef spell)
    {
        if (!Options.Enabled || spell?.cast is not { melee: false, Held: false, landing: false, souls: 0 } cast)
            return Aid.None;
        if (spell.defName == Cheer)
            return Options.Cheer && cast.aim == SpellAim.Self && cast.effects is
                [SpellEffect_Thought { on: "cheer", at: SpellAnchor.Caster, thought.defName: "MO_Love_Cheered",
                    radius: 8f, joy: .15f }] ? Aid.Cheer : Aid.None;
        if (cast.aim != SpellAim.Thing || cast.who != SpellWho.Allies) return Aid.None;

        static bool Heal(SpellEffect effect) => effect is SpellEffect_Heal { radius: 0, amount: > 0,
            casterCost: 0, enemies: false, notSelf: false, at: SpellAnchor.Target, scars: false, sickness: false };
        static bool Buff(SpellEffect effect, string name) => effect is SpellEffect_Hediff
            { radius: 0, at: SpellAnchor.Target, on: null or ManaCastUtility.CastMark } h && h.hediff?.defName == name;

        return spell.defName switch
        {
            Stanch when Options.Stanch && cast.effects is [SpellEffect_Heal { tend: true, on: null or ManaCastUtility.CastMark } s, var seal]
                && Heal(s) && Buff(seal, "MO_Blood_Sealed") => Aid.Stanch,
            Mend when Options.Mend && cast.effects is [SpellEffect_Heal { tend: true, on: "mend" } m] && Heal(m) => Aid.Mend,
            HealingSap when Options.HealingSap && cast.effects is [SpellEffect_Feed { on: "drop", radius: 0, at: SpellAnchor.Target },
                SpellEffect_Heal { on: "drop", tend: false } sap]
                && Heal(sap) => Aid.HealingSap,
            Quicken when Options.Quicken && cast.effects is [var speed] && Buff(speed, "MO_Time_Quickened") => Aid.Quicken,
            _ => Aid.None
        };
    }

    internal static bool MayPause(Job job, bool queued, bool carrying) =>
        !queued && !carrying && job is { playerForced: false, def.defName: "Wait" or "Wait_Wander" or "GotoWander" };

    internal static bool Working(Job job, int now, bool moving) =>
        !moving && job != null && job.startTick >= 0 && now - job.startTick >= 180 &&
        (job.def?.defName is "Research" or "FinishFrame" ||
         job.def?.defName == "DoBill" && job.bill?.recipe?.workSkill?.defName == "Crafting");

    internal static bool Affordable(Aid aid, float mana, float max, float cost, bool bleeding)
    {
        if (max <= 0 || cost < 0 || aid == Aid.HealingSap && cost == 0) return false;
        int reserve = bleeding && aid == Aid.Stanch ? Options.EmergencyPercent : Options.ReservePercent;
        return mana - cost >= max * Math.Clamp(reserve, 0, 100) / 100f;
    }

    internal static bool EligibleWound(int ageTicks, float maxAge, bool permanent) =>
        !permanent && (maxAge <= 0 || ageTicks <= UnityEngine.Mathf.RoundToInt(maxAge * 60f));

    internal static int Need(Aid aid, float bleeding, float wounds, bool working, bool buffed, float loss = 0) => aid switch
    {
        Aid.Stanch when bleeding > 0 => 6,
        Aid.Mend when bleeding > 0 => 5,
        Aid.Stanch or Aid.Mend when loss >= .10f => 4,
        Aid.Mend or Aid.HealingSap when wounds >= 5 => 3,
        Aid.Quicken when working && !buffed && bleeding <= 0 => 2,
        _ => 0
    };

    internal readonly record struct Rank(int Urgency, float Bleeding, float Wounds, Aid Spell, int Distance, int Id, float Loss = 0)
    {
        public int CompareTo(Rank other) =>
            (Urgency, Bleeding, Loss, Wounds, -(int)Spell, -Distance, -Id).CompareTo(
            (other.Urgency, other.Bleeding, other.Loss, other.Wounds, -(int)other.Spell, -other.Distance, -other.Id));
    }

    // Timed impacts, like Odyssey's queued effects, belong to the current game only.
    private sealed class Impact { public int Until; }
    private static readonly ConditionalWeakTable<Pawn, Impact> Impacts = new();
    internal static void MarkReleased(Pawn target, int now) => Impacts.GetOrCreateValue(target).Until = now + 120;
    internal static bool Pending(Pawn target, int now) =>
        Impacts.TryGetValue(target, out var impact) && now < impact.Until;

    [HarmonyPatch(typeof(SpellRun), nameof(SpellRun.Release))]
    private static class PendingImpact
    {
        private static void Postfix(SpellRun __instance)
        {
            if (Options.Enabled && __instance is { released: true, cancelled: false } &&
                __instance.spell?.defName is Stanch or Mend or HealingSap or Quicken &&
                __instance.target.Pawn is { } target)
                MarkReleased(target, Find.TickManager.TicksGame);
            if (__instance is { released: true, cancelled: false, spell.defName: Cheer })
                MarkAudience(__instance);
        }
    }

    // Tag only our own context and its native run. Job objects can be pooled and reused.
    private static readonly ConditionalWeakTable<SpellContext, object> Automatic = new();

    [HarmonyPatch(typeof(JobDriver_ManaCast), "MakeNewToils")]
    private static class BeforePayment
    {
        private static void Postfix(JobDriver_ManaCast __instance, ref IEnumerable<Toil> __result)
        {
            var mana = __instance.pawn?.TryGetComp<CompManaCast>();
            var ctx = mana?.Peek(__instance.job);
            if (ctx != null && Automatic.TryGetValue(ctx, out _))
                __result = WithGuard(__instance, mana, __result);
        }

        private static IEnumerable<Toil> WithGuard(JobDriver_ManaCast driver, CompManaCast mana, IEnumerable<Toil> steps)
        {
            foreach (var step in steps)
            {
                if (step.debugName == "ManaCast_Release")
                {
                    var release = step.initAction;
                    step.initAction = () =>
                    {
                        var run = mana.current;
                        if (run == null || !StillUseful(run, mana))
                        {
                            run?.Cancel();
                            driver.EndJobWith(JobCondition.Incompletable);
                            return;
                        }
                        Automatic.GetOrCreateValue(run);
                        release();
                    };
                }
                yield return step;
            }
        }
    }

    [HarmonyPatch(typeof(CompManaCore), nameof(CompManaCore.Notify_SpellCast))]
    private static class NoAutomaticPoints
    {
        private static void Prefix(CompManaCore __instance, SpellDef spell, ref bool points)
        {
            if (points && __instance.parent?.TryGetComp<CompManaCast>()?.current is { } run &&
                run.spell == spell && Automatic.TryGetValue(run, out _)) points = false;
        }
    }

    // Mend and Sap land after the job ends. Recheck before their delayed heal and meal.
    [HarmonyPatch(typeof(SpellRun), nameof(SpellRun.Fire))]
    private static class DelayedImpact
    {
        private static bool Prefix(SpellRun __instance, string id) =>
            id is not ("mend" or "drop" or "cheer") || !Automatic.TryGetValue(__instance, out _) || StillUseful(__instance, null);
    }

    private static bool StillUseful(SpellRun run, CompManaCast beforePayment)
    {
        var pawn = run.caster;
        var aid = Profile(run.spell);
        if (aid == Aid.None || pawn == null || !pawn.Spawned || pawn.Map != run.map || pawn.Drafted ||
            pawn.Dead || pawn.Downed || !pawn.IsFreeColonist || pawn.Faction != Faction.OfPlayer ||
            pawn.InMentalState || !pawn.Awake() || GenHostility.AnyHostileActiveThreatToPlayer(pawn.Map)) return false;
        if (beforePayment != null && (!(pawn.TryGetComp<CompManaCore>()?.LevelOf(run.spell) > 0) ||
            Artefact.For(pawn, run.spell) != null || !ManaCastUtility.CanCast(pawn, run.spell, out _))) return false;
        return Evaluate(run, aid, run.target.Pawn, beforePayment, Find.TickManager.TicksGame).Urgency > 0;
    }

    private static Rank Evaluate(SpellContext context, Aid aid, Pawn target, CompManaCast beforePayment, int now)
    {
        var pawn = context.caster;
        if (target == null || !target.Spawned || !Permitted(pawn, target) || target.Map != pawn.Map || target.Dead ||
            !target.IsFreeColonist || target.InMentalState || target.Drafted ||
            Options.Radius <= 0 || !target.Position.InHorDistOf(pawn.Position, Options.Radius) ||
            beforePayment != null && Pending(target, now)) return default;
        if (aid == Aid.Cheer)
            return target == pawn ? Audience(context, beforePayment, now) : default;
        var set = target.health.hediffSet;
        bool work = aid == Aid.Quicken && !target.Downed && target.Awake() &&
            Working(target.CurJob, now, target.pather?.Moving == true);
        bool buffed = work && set.HasHediff(((SpellEffect_Hediff)context.Cast.effects[0]).hediff);
        var heal = context.Cast.effects[aid == Aid.HealingSap ? 1 : 0] as SpellEffect_Heal;
        float bleeding = 0, wounds = 0, loss = 0;
        foreach (var h in set.hediffs)
        {
            if (h.Bleeding && (heal == null || heal.tend && h.TendableNow())) bleeding += h.BleedRate;
            if (heal == null) continue;
            if (heal.bloodLoss > 0 && h.def != null && h.def == HediffDefOf.BloodLoss) loss = h.Severity;
            if (h is Hediff_Injury injury && injury.Severity > 0 &&
                EligibleWound(injury.ageTicks, heal.maxAge, injury.IsPermanent())) wounds += injury.Severity;
        }
        int need = Need(aid, bleeding, wounds, work, buffed, loss);
        if (need == 0 || beforePayment != null && !Affordable(aid, beforePayment.Mana, beforePayment.MaxMana,
                ManaCastUtility.ManaCost(pawn, context.spell), bleeding > 0)) return default;
        int distance = target.Position.DistanceToSquared(pawn.Position);
        if (!CanAim(context, target) ||
            distance > 0 && !GenSight.LineOfSight(pawn.Position, target.Position, pawn.Map, true)) return default;

        foreach (var other in pawn.Map.mapPawns.FreeColonistsSpawned)
        {
            if (other == pawn || other.CurJob?.targetA.Thing != target) continue;
            if (other.CurJobDef == ManaDefOf.MO_ManaCast ||
                other.CurJobDef?.defName is "TendPatient" or "DoBill") return default;
        }
        if (target.Downed && bleeding > 0) need++;
        return new Rank(need, bleeding, wounds, aid, distance, target.thingIDNumber, loss);
    }

    private static void Postfix(Pawn pawn)
    {
        if (!Options.Enabled || !(Options.Stanch || Options.Mend || Options.HealingSap || Options.Quicken || Options.Cheer) ||
            CanAim == null || pawn?.jobs == null || !pawn.Spawned || pawn.Drafted || pawn.Dead || pawn.Downed ||
            !pawn.IsFreeColonist || pawn.Faction != Faction.OfPlayer || pawn.InMentalState || pawn.drafter == null || !Permitted(pawn, pawn) ||
            !MayPause(pawn.CurJob, pawn.jobs.jobQueue.Count != 0, pawn.carryTracker?.CarriedThing != null) ||
            !pawn.Awake() || pawn.InBed() || pawn.stances?.stunner?.Stunned == true ||
            pawn.TryGetComp<CompManaCast>() is not { current: null } mana ||
            pawn.TryGetComp<CompManaCore>() is not { } core || GenHostility.AnyHostileActiveThreatToPlayer(pawn.Map))
            return;

        int now = Find.TickManager.TicksGame;
        Rank best = default;
        Pawn patient = null;
        SpellContext selected = null;

        void Consider(string name)
        {
            var spell = DefDatabase<SpellDef>.GetNamedSilentFail(name);
            var aid = Profile(spell);
            if (aid == Aid.None || core.LevelOf(spell) <= 0 || Artefact.For(pawn, spell) != null ||
                !ManaCastUtility.CanCast(pawn, spell, out _)) return;
            var context = ManaCastUtility.ContextFor(pawn, spell);
            if (context == null || context.level <= 0) return;
            if (aid == Aid.Cheer)
            {
                if (best.Urgency > 0) return;
                var group = Evaluate(context, aid, pawn, mana, now);
                if (group.Urgency == 0) return;
                best = group;
                patient = pawn;
                selected = context;
                return;
            }
            foreach (var target in pawn.Map.mapPawns.FreeColonistsSpawned)
            {
                var rank = Evaluate(context, aid, target, mana, now);
                if (rank.CompareTo(best) <= 0) continue;
                best = rank;
                selected = context;
                patient = target;
            }
        }

        if (Options.Stanch) Consider(Stanch);
        if (Options.Mend) Consider(Mend);
        if (Options.HealingSap) Consider(HealingSap);
        if (Options.Quicken) Consider(Quicken);
        if (Options.Cheer) Consider(Cheer);
        if (selected == null) return;
        // The native driver handles interruption, payment, cooldown and mastery as for manual casting.
        var job = JobMaker.MakeJob(ManaDefOf.MO_ManaCast, patient, LocalTargetInfo.Invalid, pawn);
        Automatic.GetOrCreateValue(selected);
        mana.Request(job, selected);
        pawn.jobs.StartJob(job, JobCondition.InterruptForced, null, resumeCurJobAfterwards: true);
    }
}
