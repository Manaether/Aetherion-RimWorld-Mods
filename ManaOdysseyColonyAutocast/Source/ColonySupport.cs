using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using RimWorld;
using UnityEngine;
using Verse;

namespace Aetherion.ManaOdysseyRebalance.Colony;

internal static partial class ColonyCasting
{
    internal static bool WantsCheer(float recreation, bool remembered, bool awake) =>
        awake && !remembered && recreation >= 0f && recreation <= .50f;

    internal static bool GroupReady(int listeners, bool overlap) => listeners >= 2 && !overlap;

    // A group buff must not reserve a patient against an urgent heal.
    private static readonly ConditionalWeakTable<Pawn, Impact> Cheers = new();

    private static Vector3 Center(SpellContext context)
    {
        // All approved casts have a live pawn as their source.
        var pos = context.caster.DrawPos;
        pos.y = 0f;
        return pos;
    }

    private static bool InAudience(Pawn listener, Vector3 center, float radius) =>
        (listener.Position.ToVector3Shifted() - center).sqrMagnitude <= radius * radius;

    private static void MarkAudience(SpellRun run)
    {
        if (run.map == null || !Options.Cheer || Profile(run.spell) != Aid.Cheer) return;
        var center = Center(run);
        float radius = run.Size(((SpellEffect_Thought)run.Cast.effects[0]).radius);
        int until = Find.TickManager.TicksGame + 15;
        foreach (var listener in run.map.mapPawns.FreeColonistsSpawned)
            if (InAudience(listener, center, radius)) Cheers.GetOrCreateValue(listener).Until = until;
    }

    // The native effect includes *everyone* in the scaled circle, even through walls.
    // Check the whole footprint at selection, payment and impact, including bystanders.
    private static Rank Audience(SpellContext context, CompManaCast beforePayment, int now)
    {
        var pawn = context.caster;
        if (beforePayment != null && !Affordable(Aid.Cheer, beforePayment.Mana, beforePayment.MaxMana,
                ManaCastUtility.ManaCost(pawn, context.spell), false)) return default;
        if (!CanAim(context, pawn)) return default;
        var effect = (SpellEffect_Thought)context.Cast.effects[0];
        float radius = context.Size(effect.radius);
        if (!float.IsFinite(radius) || radius <= 0f) return default;
        var center = Center(context);
        int listeners = 0;
        bool overlap = false;
        foreach (var other in pawn.Map.mapPawns.FreeColonistsSpawned)
        {
            if (beforePayment != null && other != pawn && other.CurJobDef == ManaDefOf.MO_ManaCast &&
                other.CurJob != null && other.TryGetComp<CompManaCast>() is { } comp)
            {
                SpellContext active = comp.current ?? comp.Peek(other.CurJob);
                if (active?.spell == context.spell &&
                    other.Position.InHorDistOf(pawn.Position, radius + active.Size(effect.radius) + 1f))
                    overlap = true;
            }
            if (!InAudience(other, center, radius)) continue;
            if (!Permitted(pawn, other)) return default;
            if (beforePayment != null && Cheers.TryGetValue(other, out var impact) && now < impact.Until)
                overlap = true;
            if (other.Downed || other.Drafted || other.InMentalState || !other.Position.InHorDistOf(pawn.Position, Options.Radius)
                || other.needs?.joy == null || other.needs.mood?.thoughts?.memories is not { } memories) continue;
            if (WantsCheer(other.needs.joy.CurLevelPercentage,
                    memories.Memories.Exists(m => m.def == effect.thought), other.Awake())) listeners++;
        }
        return GroupReady(listeners, overlap) ? new Rank(1, 0, 0, Aid.Cheer, 0, pawn.thingIDNumber) : default;
    }

    // A copied spell would no longer carry the original context or its ownership checks.
    [HarmonyPatch(typeof(SpellRun), "MayRepeat", MethodType.Getter)]
    private static class NoAutomaticRepeats
    {
        private static void Postfix(SpellRun __instance, ref bool __result)
        {
            if (Automatic.TryGetValue(__instance, out _)) __result = false;
        }
    }

    [HarmonyPatch(typeof(HediffComp_Echo), "Mastered")]
    private static class NoAutomaticEcho
    {
        private static bool Prefix(SpellRun run) => !Automatic.TryGetValue(run, out _);
    }

    internal static string RuleKey(string defName) => defName switch
    {
        Stanch => "Stanch", Mend => "Mend", HealingSap => "HealingSap", Quicken => "Quicken",
        Cheer => "Cheer", _ => null
    };

    [HarmonyPatch(typeof(Command_Spell), nameof(Command_Spell.Desc), MethodType.Getter)]
    private static class RuleDescription
    {
        private static void Postfix(Command_Spell __instance, ref string __result)
        {
            if (!Options.Enabled || __instance.looksOnly != null || __instance.pawn?.Faction != Faction.OfPlayer ||
                RuleKey(__instance.spell?.defName) is not { } key) return;
            var state = Profile(__instance.spell) == Aid.None ? "Off" : "On";
            __result += "\n\n" + (Options.Prefix + state).Translate().ToString()
                + " · " + (Options.Prefix + key + "Rule").Translate().ToString();
        }
    }
}
