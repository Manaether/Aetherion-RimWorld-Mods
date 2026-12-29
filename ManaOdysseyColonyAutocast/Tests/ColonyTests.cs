using System;
using ManaOdyssey;
using Verse.AI;
using Aetherion.ManaOdysseyRebalance.Colony;
using static Aetherion.ManaOdysseyRebalance.Colony.ColonyCasting;

public static class ColonyTests
{
    // Observe actual native dispatch without creating a live pawn, a map or medical effects.
    private sealed class ImpactProbe : SpellEffect
    {
        public int Count;
        public override void Apply(SpellRun run, SpellMoment moment) => Count++;
    }

    private static void DelayedEffects(Action<bool, string> check)
    {
        var registered = (System.Runtime.CompilerServices.ConditionalWeakTable<SpellContext, object>)
            HarmonyLib.AccessTools.Field(typeof(ColonyCasting), "Automatic").GetValue(null);
        var map = (Verse.Map)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Verse.Map));
        foreach (var mark in new[] { "mend", "drop" })
        {
            var effect = new ImpactProbe { on = mark };
            var spell = new SpellDef { steps = [], cast = new SpellCast { effects = [effect] } };
            var manual = new SpellRun { spell = spell, map = map };
            manual.Fire(mark, new SpellMoment());
            check(effect.Count == 1, $"A manual {mark} still reaches the native effect");
            var auto = new SpellRun { spell = spell, map = map };
            registered.GetOrCreateValue(auto);
            auto.Fire(mark, new SpellMoment());
            check(effect.Count == 1, $"An invalid automatic {mark} stops before the native effect");
        }
    }

    public static void Run(Action<bool, string> check)
    {
        var before = (Options.Enabled, Options.Stanch, Options.Mend, Options.HealingSap, Options.Quicken,
            Options.ReservePercent, Options.EmergencyPercent);
        try
        {
            Options.Enabled = true;
            Options.Stanch = Options.Mend = Options.HealingSap = Options.Quicken = false;
            Options.ReservePercent = 40;
            Options.EmergencyPercent = 15;

            DelayedEffects(check);
            var heal = new SpellEffect_Heal { amount = 14, tend = true };
            var spell = new SpellDef { defName = "MO_Spell_Light_Mend", cast = new SpellCast
                { aim = SpellAim.Thing, who = SpellWho.Allies, effects = [heal] } };
            check(Profile(spell) == Aid.None, "Colony settings off leave native combat choices alone");
            Options.Mend = true;
            check(Profile(spell) == Aid.Mend, "Mend can be enabled by itself");
            spell.cast.melee = true;
            check(Profile(spell) == Aid.None, "Never walk into range");
            spell.cast.melee = false;
            heal.casterCost = 2;
            check(Profile(spell) == Aid.None, "Reject a patched self-damaging heal");
            heal.casterCost = 0;
            heal.radius = 3;
            check(Profile(spell) == Aid.None, "Reject a patched area heal");
            heal.radius = 0;
            spell.defName = "MO_Spell_Wood_HealingSap";
            spell.cast.effects = [new SpellEffect_Feed(), heal];
            check(Profile(spell) == Aid.None, "Mend does not enable Healing Sap");
            Options.HealingSap = true;
            check(Profile(spell) == Aid.HealingSap, "Healing Sap supports a meal alongside healing");
            spell.defName = "MO_Spell_Blood_Stanch";
            var buff = new SpellEffect_Hediff { hediff = new() { defName = "MO_Blood_Sealed" } };
            spell.cast.effects = [heal, buff];
            Options.Stanch = true;
            check(Profile(spell) == Aid.Stanch, "Stanch supports the blood seal");
            spell.defName = "MO_Spell_Time_Quicken";
            buff.hediff.defName = "MO_Time_Quickened";
            spell.cast.effects = [buff];
            Options.Quicken = true;
            check(Profile(spell) == Aid.Quicken, "Quicken accepts the single-target work buff");
            Options.Enabled = false;
            check(Profile(spell) == Aid.None, "Module off overrides individual toggles");
            Options.Enabled = true;
            spell.defName = "MO_Spell_Time_QuickenedMind";
            check(Profile(spell) == Aid.None, "A similarly named spell never qualifies");

            check(Affordable(Aid.Mend, 50, 100, 10, false), "Exact routine reserve remains after payment");
            check(!Affordable(Aid.Mend, 49, 100, 10, false), "Routine healing protects 40% after payment");
            check(Affordable(Aid.Stanch, 25, 100, 10, true), "Active bleeding may use emergency funds");
            check(!Affordable(Aid.Stanch, 24, 100, 10, true), "Even emergency healing protects 15%");
            check(!Affordable(Aid.HealingSap, 60, 100, 0, false), "No free meal through Healing Sap");
            check(!Affordable(Aid.HealingSap, 25, 100, 10, true), "Sap cannot tend bleeding or use emergency funds");
            check(!Affordable(Aid.Quicken, 25, 100, 10, true), "Work cannot tap emergency mana");
            check(!Affordable(Aid.Mend, 100, 0, 10, false), "No invalid mana pool");

            check(Need(Aid.Stanch, 0, 9, false, false) == 0, "Stanch needs active bleeding");
            check(Need(Aid.Stanch, 0.1f, 0, false, false) > Need(Aid.Mend, 0, 20, false, false), "Active bleeding takes priority");
            check(Need(Aid.Mend, 0, 1, false, false) == 0, "Ignore scratches");
            check(Need(Aid.HealingSap, 0, 0, false, false) == 0, "No injury means no Sap");
            check(Need(Aid.HealingSap, 0, 5, false, false) > Need(Aid.Quicken, 0, 0, true, false), "Useful healing outranks work");
            check(Need(Aid.Quicken, 0, 0, true, false) > 0, "Quicken during work");
            check(Need(Aid.Quicken, 0, 0, false, false) == 0 && Need(Aid.Quicken, 0, 0, true, true) == 0,
                "No Quicken on idle or already quickened targets");
            check(Need(Aid.HealingSap, 0, 4.99f, false, false) == 0 &&
                  Need(Aid.Mend, .2f, 4, false, false) == 0, "Five recoverable HP required for recovery spells");
            check(!Affordable(Aid.Mend, 25, 100, 10, true), "Only Stanch may consume emergency funds");
            check(Need(Aid.Stanch, .2f, 0, false, false) > Need(Aid.Mend, .2f, 8, false, false), "Stanch outranks routine recovery");
            check(Working(new Job { def = new() { defName = "DoBill" }, startTick = 0,
                bill = (RimWorld.Bill_Production)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(RimWorld.Bill_Production)) },
                900, false) == false, "Unknown bills cannot trigger Quicken");
            var close = new Rank(3, 0.3f, 4, Aid.Mend, 9, 10);
            check(close.CompareTo(new Rank(3, 0.3f, 4, Aid.Mend, 16, 5)) > 0, "Nearer equally hurt patient comes first");
            check(close.CompareTo(new Rank(3, 0.3f, 4, Aid.Mend, 9, 11)) > 0, "Equal targets resolve by stable pawn ID");
            check(close.CompareTo(new Rank(3, 0.6f, 1, Aid.Mend, 40, 11)) < 0, "Worse bleeding outweighs distance");
            check(close.CompareTo(new Rank(3, 0.3f, 4, Aid.Stanch, 9, 10)) < 0, "Prefer Stanch for active bleeding");
            var target = (Verse.Pawn)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Verse.Pawn));
            check(!Pending(target, 1000), "No reservation before release");
            MarkReleased(target, 1000);
            check(Pending(target, 1087) && !Pending(target, 1121), "Healing Sap still in flight blocks a duplicate, then expires");
            var job = new Job { def = new() { defName = "Wait_Wander" } };
            check(MayPause(job, false, false), "An idle caster may volunteer");
            check(!MayPause(job, true, false) && !MayPause(job, false, true), "Preserve queued jobs and carried items");
            job.playerForced = true;
            check(!MayPause(job, false, false), "Leave player orders alone");
            job.playerForced = false;
            job.def.defName = "Research";
            job.startTick = 500;
            check(!MayPause(job, false, false), "Never interrupt research to cast");
            check(!Working(job, 501, false) && !Working(job, 900, true), "A new job or a walk isn't sustained work");
            check(Working(job, 900, false), "Research qualifies once underway");
            job.def.defName = "FinishFrame";
            check(Working(job, 900, false), "Active construction qualifies");
            job.def.defName = "TendPatient";
            check(!Working(job, 900, false), "Medical care stays outside the work profile");
        }
        finally
        {
            (Options.Enabled, Options.Stanch, Options.Mend, Options.HealingSap, Options.Quicken,
                Options.ReservePercent, Options.EmergencyPercent) = before;
        }
    }
}
