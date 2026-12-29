using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using ManaOdyssey.Artefacts;
using RimWorld;
using Verse;
using Verse.AI;

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

public static class NutritionTests
{
    private const string Sap = "MO_Spell_Wood_HealingSap";
    private const string Sproutling = "MO_Summon_Sproutling";

    public static void Run(Action<bool, string> check)
    {
        var oldOptions = (Options.Enabled, Options.ScaleFood, Options.LimitSummons, Options.ManualCureOnly,
            Options.SummonHeal, Options.PatientSeconds, Options.BaseFood);
        Game oldGame = Current.Game;
        try
        {
            Options.Enabled = true;
            check(Options.ScaleFood && Options.BaseFood == 10,
                "Default nutrition scales from 10% with spell power");
            Options.ScaleFood = true;
            Options.BaseFood = 10;
            Options.LimitSummons = false;
            Options.ManualCureOnly = false;
            Options.SummonHeal = 3;
            Options.PatientSeconds = 20;
            TestUtilitySpells(check);
            TestNutrition(check);
            TestVariants(check);
            TestSummonHealing(check);
            TestManualCure(check);
        }
        finally
        {
            (Options.Enabled, Options.ScaleFood, Options.LimitSummons, Options.ManualCureOnly,
                Options.SummonHeal, Options.PatientSeconds, Options.BaseFood) = oldOptions;
            Current.Game = oldGame;
        }
    }

    private static void TestUtilitySpells(Action<bool, string> check)
    {
        var menu = new ModuleSettings();
        foreach (var key in new[] { "Novice", "TimberBase", "BaseFood", "SmeltBase", "CheerBase", "FireworkBase",
                     "StanchBase", "MendBase", "RipenDaysPercent", "JumpstartEnergy" })
            check(menu.fields.Exists(f => f.key == key), "Shared spell settings include " + key);

        foreach (var (id, rank, potency, original, expected) in new[] {
            ("Love_Cheer", 1, 1f, .15f, .05f), ("Love_Cheer", 5, 2f, .15f, .18f),
            ("Explosion_Firework", 1, 1f, .25f, .10f), ("Hanabi_Firework", 5, 2f, .25f, .36f),
            ("Explosion_Firework", 5, 8f, .25f, 1.44f), ("Wood_WorldTree", 5, 2f, .1f, .1f),
            ("Metal_Smelt", 1, 1f, 12f, 6f), ("Gold_Smelt", 5, 2f, 12f, 15f),
            ("Rust_Smelt", 5, 4f, 12f, 22f), ("Unrelated_Smelt", 5, 2f, 12f, 12f) })
        {
            var ctx = new SpellContext { spell = new SpellDef { defName = "MO_Spell_" + id }, level = rank, potency = potency };
            bool steel = id.EndsWith("_Smelt", StringComparison.Ordinal);
            var result = steel ? UtilityAmounts.Steel(original, ctx) : UtilityAmounts.Joy(original, ctx);
            check(Near(result, expected), id + " scales only the targeted effect at rank " + rank + " potency " + potency);
        }
        var old = HediffDefOf.BloodLoss;
        try
        {
            HediffDefOf.BloodLoss = new HediffDef { defName = "BloodLoss" };
            foreach (var (spell, before, rank, potency, expected) in new[] {
                ("Blood_Stanch", .10f, 1, 1f, .05f), ("Blood_Stanch", .10f, 5, 2f, .18f),
                ("Light_Mend", .05f, 1, 1f, .025f), ("Light_Mend", .05f, 5, 2f, .09f),
                ("Moonlight_Mend", .05f, 5, 2f, .09f), ("Time_Undo", .15f, 5, 2f, .15f) })
            {
                var patient = Patient();
                var loss = new TestBloodLoss { def = HediffDefOf.BloodLoss, pawn = patient, Severity = .7f };
                patient.health.hediffSet.hediffs.Add(loss);
                var run = Cast("MO_Spell_" + spell, patient);
                run.level = rank;
                run.potency = potency;
                var wound = Wound(patient, 80f, 0);
                var heal = new SpellEffect_Heal { bloodLoss = before, amount = 3f, tend = true };
                heal.Apply(run, new SpellMoment { thing = patient });
                check(Near(loss.Severity, .7f - expected), spell + " blood loss at rank " + rank);
                check(Near(wound.Severity, rank == 1 ? 77f : 69.2f) && wound.TendCalls == 1 &&
                    Near(heal.bloodLoss, before), spell + " preserves original injury healing, tending and shared effect");
            }
        }
        finally { HediffDefOf.BloodLoss = old; }
    }

    private sealed class TestBloodLoss : Hediff
    {
        public override float Severity { get; set; }
        public override bool TendableNow(bool ignoreTimer = false) => false;
    }

    private static void TestNutrition(Action<bool, string> check)
    {
        var feed = new SpellEffect_Feed { nutrition = .9f };
        var patient = Patient();
        patient.needs = new Pawn_NeedsTracker { food = (Need_Food)RuntimeHelpers.GetUninitializedObject(typeof(TestNeedFood)) };
        var food = patient.needs.food;
        food.CurLevelPercentage = .05f;
        var direct = Cast(Sap, patient);
        var drop = new SpellMoment { thing = patient };

        foreach (bool summoned in new[] { false, true })
        {
            direct.source = summoned ? new Pawn { kindDef = new PawnKindDef { defName = Sproutling } } : null;
            foreach (int rank in new[] { 1, 2, 3, 4, 5 })
            {
                direct.level = rank;
                foreach (float power in new[] { .5f, 1f, 1.5f, 2f, 5f })
                {
                    direct.potency = power;
                    direct.damage = 10f;
                    food.CurLevelPercentage = .05f;
                    feed.Apply(direct, drop);
                    float expected = .10f * power * (1f + .2f * (rank - 1));
                    check(Near(food.CurLevelPercentage, .05f + expected),
                        $"Native power applied once, rank {rank}, potency {power}, summon {summoned}");
                }
            }
        }
        check(Near(feed.nutrition, .9f), "Shared native effect remains unchanged");
        food.CurLevelPercentage = .96f;
        feed.Apply(direct, drop);
        check(Near(food.CurLevelPercentage, 1f), "Stop at a full stomach");
        Options.BaseFood = 0;
        food.CurLevelPercentage = .05f;
        feed.Apply(direct, drop);
        check(Near(food.CurLevelPercentage, .05f), "Zero base opts out of food");
        Options.BaseFood = 10;
        direct.level = 5;
        direct.potency = 2f;
        feed.Apply(direct, drop);
        check(Near(food.CurLevelPercentage, .41f), "Rank five at double potency restores 36 percentage points");
        direct.potency = 10f;
        check(Near(SapNutrition.Amount(.9f, direct), 1.8f), "No rebalance ceiling, even above a full bar");
        feed.Apply(direct, drop);
        check(Near(food.CurLevelPercentage, 1f), "The original Feed effect stops overflow");

        food.CurLevelPercentage = .05f;
        Options.ScaleFood = false;
        feed.Apply(direct, drop);
        check(Near(food.CurLevelPercentage, .95f), "food option restores native nutrition on the same spell instance");

        food.CurLevelPercentage = .05f;
        Options.ScaleFood = true;
        feed.Apply(Cast("MO_Spell_Other_Feed", patient), drop);
        check(Near(food.CurLevelPercentage, .95f), "unrelated spells continue providing nutrition");

        food.CurLevelPercentage = .05f;
        Options.Enabled = false;
        feed.Apply(direct, drop);
        check(Near(food.CurLevelPercentage, .95f), "master switch restores native nutrition");
        Options.Enabled = true;
    }

    private static void TestVariants(Action<bool, string> check)
    {
        var feed = new SpellEffect_Feed { nutrition = .9f };
        var heal = new SpellEffect_Heal { amount = 5f };
        var source = new Pawn { kindDef = new PawnKindDef { defName = Sproutling } };
        Current.Game = (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
        Current.Game.tickManager = new TickManager();
        Options.LimitSummons = true;
        foreach (string name in new[] { "PetrifiedWood", "Mycelium", "Blossom" })
        {
            var patient = Patient();
            patient.needs = new Pawn_NeedsTracker { food = (Need_Food)RuntimeHelpers.GetUninitializedObject(typeof(TestNeedFood)) };
            patient.needs.food.CurLevelPercentage = .05f;
            var injury = Wound(patient, 10f, 0);
            var run = Cast("MO_Spell_" + name + "_HealingSap", patient, source);
            feed.Apply(run, new SpellMoment());
            heal.Apply(run, new SpellMoment());
            check(Near(patient.needs.food.CurLevelPercentage, .15f), name + " Healing Sap grants scaled nutrition");
            check(Near(injury.Severity, 7f), name + " Sproutling's variant spell is eligible for the shared cap");
        }
        Options.LimitSummons = false;
    }
    private static void TestSummonHealing(Action<bool, string> check)
    {
        Current.Game = (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
        Current.Game.tickManager = new TickManager();
        var clock = Current.Game.tickManager;
        clock.DebugSetTicksGame(1000);
        var patient = Patient();
        var firstWound = Wound(patient, 10f, 60000);
        var secondWound = Wound(patient, 15f, 60001);
        var otherPatient = Patient();
        var otherWound = Wound(otherPatient, 10f, 1);
        var poison = new HediffDef { defName = "FoodPoisoning" };
        var condition = new TestPoison { def = poison, pawn = patient };
        patient.health.hediffSet.hediffs.Add(condition);

        var sourceA = new Pawn { kindDef = new PawnKindDef { defName = Sproutling } };
        var sourceB = new Pawn { kindDef = sourceA.kindDef };
        var native = new SpellEffect_Heal { amount = 5f, cure = new List<HediffDef> { poison }, tend = true };
        var first = Cast(Sap, patient, sourceA);
        var second = Cast("MO_Spell_Blossom_HealingSap", patient, sourceB);

        Options.LimitSummons = true;
        Options.ManualCureOnly = false;
        first.level = 4;
        first.potency = 2f;
        native.Apply(first, new SpellMoment { thing = patient });
        check(Near(firstWound.Severity, 7f), "limited Sproutling heals three recent HP, independent of rank and potency");
        check(Near(secondWound.Severity, 15f), "limited Sproutling excludes injuries older than one in-game day");
        check(!condition.CureAttempted, "limited Sproutling does not cure food poisoning");
        check(firstWound.TendCalls == 0, "limited Sproutling does not tend");

        clock.DebugSetTicksGame(2199);
        native.Apply(second, new SpellMoment());
        check(Near(firstWound.Severity, 7f), "different Sproutlings share a patient's cooldown up to the exact boundary");
        native.Apply(Cast(Sap, otherPatient, sourceB), new SpellMoment());
        check(Near(otherWound.Severity, 7f), "another patient has an independent cooldown");

        clock.DebugSetTicksGame(2200);
        native.Apply(second, new SpellMoment());
        check(Near(firstWound.Severity, 4f), "the patient can receive another heal after 1200 ticks");
        check(native.cure.Count == 1 && native.tend && native.amount == 5f, "the native heal effect remains intact");
    }

    private static void TestManualCure(Action<bool, string> check)
    {
        Options.LimitSummons = false;
        Options.ManualCureOnly = true;
        var patient = Patient();
        var wound = Wound(patient, 20f, 0);
        var poison = new TestPoison { def = new HediffDef { defName = "FoodPoisoning" }, pawn = patient };
        patient.health.hediffSet.hediffs.Add(poison);
        var native = new SpellEffect_Heal { amount = 5f, cure = new List<HediffDef> { poison.def } };
        var impact = new SpellMoment { thing = patient };

        var automatic = Cast(Sap, patient);
        check(!AttemptsCure(native, automatic, impact, poison), "automatic Healing Sap cannot cure poisoning");
        check(Near(wound.Severity, 15f), "restricting automatic cure preserves the native five point direct heal");

        var unfunded = Cast(Sap, patient);
        var release = AccessTools.Method(typeof(SapPayment), "Release");
        var manual = new Job { playerForced = true };
        release.Invoke(null, new object[] { unfunded, manual, (Action)(() => {}) });
        check(!AttemptsCure(native, unfunded, impact, poison), "manual Healing Sap with no payment cannot cure poisoning");

        var direct = Cast(Sap, patient);
        var charm = new CompArtefact();
        charm.Initialize(new CompProperties_Artefact { charges = 1, spells = new List<SpellDef> { direct.spell } });
        release.Invoke(null, new object[] { direct, manual, (Action)(() => check(charm.Spend(), "artefact decrements its charge")) });
        check(AttemptsCure(native, direct, impact, poison), "paid direct manual cast can cure at its delayed impact");

        var echo = Cast(Sap, patient);
        echo.echo = true;
        check(!AttemptsCure(native, echo, impact, poison), "an echo receives no payment evidence from the original");
        var summon = Cast(Sap, patient, new Pawn { kindDef = new PawnKindDef { defName = Sproutling } });
        check(!AttemptsCure(native, summon, impact, poison), "manual-cure option also covers an unlimited Sproutling");

        Options.ManualCureOnly = false;
        check(AttemptsCure(native, automatic, impact, poison), "disabling the optional cure setting restores the native cure");
    }

    private static bool AttemptsCure(SpellEffect_Heal effect, SpellRun run, SpellMoment impact, TestPoison poison)
    {
        poison.CureAttempted = false;
        try
        {
            effect.Apply(run, impact);
        }
        catch (TestPoisonRemoval)
        {
            return poison.CureAttempted;
        }
        return false;
    }
    private static SpellRun Cast(string name, Pawn patient, Thing source = null) =>
        new() { spell = new SpellDef { defName = name }, source = source, targetThing = patient, level = 1, potency = 1f };

    private static Pawn Patient()
    {
        var patient = new Pawn { def = new ThingDef { race = new RaceProperties() } };
        patient.health = new Pawn_HealthTracker(patient);
        return patient;
    }

    private static TrackedInjury Wound(Pawn pawn, float severity, int age)
    {
        var injury = new TrackedInjury
        {
            pawn = pawn,
            def = new HediffDef { defName = "NutritionTestInjury" },
            ageTicks = age,
            Severity = severity
        };
        pawn.health.hediffSet.hediffs.Add(injury);
        return injury;
    }

    private static bool Near(float actual, float expected) => Math.Abs(actual - expected) < .001f;

    // Retain the game's hediff and SpellEffect_Heal logic without bootstrapping maps, stats or assets.
    // Stop at the native removal boundary so the fixture does not need a map or body.
    private sealed class TestPoisonRemoval : Exception { }

    private sealed class TestPoison : HediffWithComps
    {
        public bool CureAttempted { get; set; }
        public override void PreRemoved()
        {
            CureAttempted = true;
            throw new TestPoisonRemoval();
        }
    }
    private sealed class TestNeedFood : Need_Food
    {
        private TestNeedFood(Pawn pawn) : base(pawn) { }
        public override float MaxLevel => 1f;
    }

    private sealed class TrackedInjury : Hediff_Injury
    {
        public override float Severity { get; set; }
        public int TendCalls { get; private set; }
        public override float BleedRate => .1f;
        public override bool TendableNow(bool ignoreTimer = false) => true;
        public override void Tended(float quality, float maxQuality, int batchPosition = 0) => TendCalls++;
        public override void Heal(float amount) => Severity -= amount;
    }
}
