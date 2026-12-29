using Aetherion.ManaOdysseyRebalance.Nutrition;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using RimWorld;
using Verse;

namespace Aetherion.ManaOdysseyRebalance.Resources;

internal static class Timber
{
    internal static bool IsFamily(SpellDef spell) => spell?.defName is
        "MO_Spell_Wood_TimberHarvest" or
        "MO_Spell_PetrifiedWood_TimberHarvest" or
        "MO_Spell_Mycelium_TimberHarvest" or
        "MO_Spell_Blossom_TimberHarvest";

    internal static bool AppliesTo(SpellDef spell) => Options.TimberActive && IsFamily(spell);

    internal static int Yield(SpellContext context)
    {
        int amount = Options.ScaleTimber ? UtilityAmounts.Goods(context.Power(Options.TimberBase)) : context.level switch
        {
            <= 2 => Options.EarlyYield,
            <= 4 => Options.MidYield,
            _ => Options.MasterYield,
        };
        return (int)Math.Clamp((long)amount + (context.spell.defName == "MO_Spell_Blossom_TimberHarvest"
            ? Options.BlossomBonus : 0), 0, int.MaxValue);
    }

    internal static int WaitTicks => (int)Math.Clamp((long)Options.WaitHours * GenDate.TicksPerHour, 0, int.MaxValue);
    internal static TimberCooldowns Cooldowns => Current.Game?.GetComponent<TimberCooldowns>();
    internal static int Now => Find.TickManager.TicksGame;

    internal static int Remaining(Pawn pawn)
    {
        var cooldowns = Cooldowns;
        return cooldowns == null ? 0 : cooldowns.Remaining(pawn, Now);
    }

    internal static bool PlaceWood(SpellEffect_Make effect, SpellRun run)
    {
        if (run.map == null || !run.target.IsValid) return false;
        int left = Yield(run);
        if (left == 0) return false;
        // The four harvest defs all aim at a cell, and the logs step has no offset.
        IntVec3 cell = run.target.Cell;
        bool placed = false;
        while (left > 0)
        {
            Thing wood = ThingMaker.MakeThing(effect.thing);
            wood.stackCount = Math.Min(left, Math.Max(1, effect.thing.stackLimit));
            left -= wood.stackCount;
            // A partial merge can place wood without fitting the entire stack.
            if (!GenPlace.TryPlaceThing(wood, cell, run.map, ThingPlaceMode.Near,
                placedAction: (_, amount) => placed |= amount > 0)) break;
            placed = true;
        }
        return placed;
    }
}

public sealed class TimberCooldowns : GameComponent
{
    private Dictionary<int, int> readyAt = new();
    private readonly Dictionary<int, (SpellRun Run, int ReservedAt)> pending = new();
    private readonly ConditionalWeakTable<SpellRun, object> resolved = new();
    private static readonly object Resolved = new();

    public TimberCooldowns(Game game) { }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Options.OldResources) return;
        Scribe_Collections.Look(ref readyAt, "aetherionTimberReadyAt", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) readyAt ??= new();
    }

    public override void GameComponentTick()
    {
        // Trim obsolete entries even for pawns that leave the game permanently.
        int now = Timber.Now;
        if (now % GenDate.TicksPerDay != 0) return;
        foreach (int id in readyAt.Where(entry => entry.Value <= now).Select(entry => entry.Key).ToArray())
            readyAt.Remove(id);
        foreach (int id in pending.Where(entry => !IsPending(entry.Value, now)).Select(entry => entry.Key).ToArray())
            pending.Remove(id);
    }

    internal int Remaining(Pawn pawn, int now)
    {
        if (pawn == null) return 0;
        int id = pawn.thingIDNumber;
        int left = readyAt.TryGetValue(id, out int tick) ? Math.Max(0, tick - now) : 0;
        return left > 0 ? left : Pending(id, now) != null ? 1 : 0;
    }

    internal bool TryReserve(SpellRun run, int now)
    {
        if (run.caster == null || run.caster.thingIDNumber < 0 || run.cancelled || resolved.TryGetValue(run, out _))
            return false;
        int id = run.caster.thingIDNumber;
        if (Remaining(run.caster, now) != 0) return false;
        pending[id] = (run, now);
        return true;
    }

    internal void ClearReservation(SpellRun run)
    {
        if (run.caster == null) return;
        int id = run.caster.thingIDNumber;
        if (pending.TryGetValue(id, out var owner) && owner.Run == run) pending.Remove(id);
    }

    internal bool TryHarvest(SpellRun run, int now, Func<bool> harvest)
    {
        if (run.caster == null || run.caster.thingIDNumber < 0 || run.cancelled || resolved.TryGetValue(run, out _))
            return false;
        int id = run.caster.thingIDNumber;
        if (readyAt.TryGetValue(id, out int tick) && tick > now) return false;
        var owner = Pending(id, now);
        if (owner != run && (owner != null || !TryReserve(run, now))) return false;

        // The timer begins with a successful placement. If the target cannot
        // take any wood, the reservation gives way to another attempt.
        try
        {
            if (!harvest()) return false;
            resolved.Add(run, Resolved);
            readyAt[id] = (int)Math.Min(int.MaxValue, (long)now + Timber.WaitTicks);
            return true;
        }
        finally
        {
            ClearReservation(run);
        }
    }

    private SpellRun Pending(int id, int now)
    {
        if (!pending.TryGetValue(id, out var reservation)) return null;
        if (IsPending(reservation, now)) return reservation.Run;
        pending.Remove(id);
        return null;
    }

    // Cast callbacks only live on the map. A vanished callback must not hold
    // the pawn indefinitely. Normal cancellation releases it immediately.
    private static bool IsPending((SpellRun Run, int ReservedAt) reservation, int now) =>
        !reservation.Run.cancelled &&
        (long)now <= (long)Math.Max(reservation.ReservedAt, reservation.Run.startTick) +
            reservation.Run.castTicks + GenDate.TicksPerHour;
}

[HarmonyPatch]
internal static class TimberCastStart
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(SpellRun), nameof(SpellRun.Begin));
        yield return AccessTools.Method(typeof(SpellRun), nameof(SpellRun.CastFromSource));
        yield return AccessTools.Method(typeof(SpellRun), nameof(SpellRun.Throw));
    }

    private static bool Prefix(SpellRun __instance, out TimberCooldowns __state)
    {
        __state = null;
        if (!Timber.AppliesTo(__instance.spell)) return true;
        var cooldowns = Timber.Cooldowns;
        if (cooldowns == null || !cooldowns.TryReserve(__instance, Timber.Now)) return false;
        __state = cooldowns;
        return true;
    }

    private static void Postfix(SpellRun __instance, TimberCooldowns __state, bool __result)
    {
        if (!__result) __state?.ClearReservation(__instance);
    }

    private static void Finalizer(SpellRun __instance, TimberCooldowns __state, Exception __exception)
    {
        if (__exception != null) __state?.ClearReservation(__instance);
    }
}

[HarmonyPatch]
internal static class TimberCastCancelled
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(SpellRun), nameof(SpellRun.Cancel));
        yield return AccessTools.Method(typeof(SpellRun), nameof(SpellRun.Release));
    }

    private static void Postfix(SpellRun __instance)
    {
        if (__instance.cancelled && Timber.IsFamily(__instance.spell))
            Timber.Cooldowns?.ClearReservation(__instance);
    }
}

[HarmonyPatch(typeof(SpellEffect_Make), nameof(SpellEffect_Make.Apply))]
internal static class TimberWoodPlacement
{
    private static bool Prefix(SpellEffect_Make __instance, SpellRun run)
    {
        if (!Timber.IsFamily(run.spell) || __instance.thing?.defName != "WoodLog") return true;
        if (!Options.TimberActive)
        {
            Timber.Cooldowns?.ClearReservation(run);
            return true;
        }
        var cooldowns = Timber.Cooldowns;
        if (cooldowns != null)
            cooldowns.TryHarvest(run, Timber.Now, () => Timber.PlaceWood(__instance, run));
        return false;
    }
}

[HarmonyPatch(typeof(SpellRun), "MayRepeat", MethodType.Getter)]
internal static class TimberRepeatEligibility
{
    private static void Postfix(SpellRun __instance, ref bool __result)
    {
        if (Timber.AppliesTo(__instance.spell)) __result = false;
    }
}

[HarmonyPatch(typeof(HediffComp_Echo), "Mastered")]
internal static class TimberMasteryEcho
{
    private static bool Prefix(SpellRun run) => !Timber.AppliesTo(run.spell);
}

[HarmonyPatch(typeof(CompManaCast), nameof(CompManaCast.StartCooldown))]
internal static class TimberOwnsCooldown
{
    private static bool Prefix(SpellDef spell) => !Timber.AppliesTo(spell);
}

[HarmonyPatch(typeof(CompManaCast), nameof(CompManaCast.CooldownLeft))]
internal static class TimberCooldownDisplay
{
    private static bool Prefix(CompManaCast __instance, SpellDef spell, ref int __result)
    {
        if (!Timber.AppliesTo(spell)) return true;
        __result = Timber.Remaining(__instance.parent as Pawn);
        return false;
    }
}

[HarmonyPatch(typeof(ManaCastUtility), nameof(ManaCastUtility.Cooldown))]
internal static class TimberNominalCooldown
{
    private static bool Prefix(SpellDef spell, ref float __result)
    {
        if (!Timber.AppliesTo(spell)) return true;
        __result = Timber.WaitTicks / 60f;
        return false;
    }
}

[HarmonyPatch(typeof(ManaCastUtility), nameof(ManaCastUtility.CanCast))]
internal static class TimberCastPermission
{
    private static bool Prefix(Pawn pawn, SpellDef spell, ref string why, ref bool __result)
    {
        if (!Timber.AppliesTo(spell)) return true;
        int left = Timber.Remaining(pawn);
        if (left == 0) return true;
        why = "Aetherion_MONutrition_TimberWait".Translate(left.ToStringTicksToPeriod().Named("TIME"));
        __result = false;
        return false;
    }
}

[HarmonyPatch(typeof(SpellSummary), nameof(SpellSummary.Lines))]
internal static class TimberSpellSummary
{
    private static void Postfix(SpellContext ctx, ref List<string> __result)
    {
        if (!Timber.AppliesTo(ctx?.spell)) return;
        __result ??= new();
        __result.Add("- " + "Aetherion_MONutrition_TimberYield".Translate(Timber.Yield(ctx).Named("WOOD"), Options.WaitHours.Named("HOURS")));
    }
}
