using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ManaOdyssey;
using RimWorld;
using Verse;

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

public static class EngineeringTests
{
    public static void Run(Action<bool, string> check)
    {
        var jumpEffect = new SpellEffect_MechPower { energy = 30f };
        var jump = Spell("Metal", "Jumpstart", 10f, jumpEffect);
        var other = Spell("Metal", "Overclock", 60f, jumpEffect);
        var fakeVariant = Spell("Soot", "Jumpstart", 10f, jumpEffect);
        var sharedHeal = new SpellEffect_Heal { amount = 40f, scars = true };
        var weld = Spell("Metal", "FieldWeld", 12f, sharedHeal);
        var clean = Spell("Life", "Care", 20f, sharedHeal);
        var chargeEffect = new SpellEffect_Power { energy = 8f, radius = 1f };
        var chargePulse = Barrage(chargeEffect);
        var charge = Spell("Lightning", "Charge", 60f, chargePulse, channel: 8f);
        var variant = Spell("Plasma", "Charge", 60f, chargePulse, channel: 8f);
        variant.cast.manaFactor = 1.3f;
        var repairEffect = new SpellEffect_Repair { amount = 15f, buildings = true, mechs = true, radius = 1f };
        var arc = Spell("Lightning", "ArcWeld", 20f, Barrage(repairEffect), channel: 8f);
        var mend = Spell("Earth", "MendStone", 10f, new SpellEffect_Repair
        {
            amount = 120f, radius = 2f, on = "mend", naturalRock = true,
            stuff = new StuffCategoryDef(), things = new List<ThingDef> { new() }
        });
        var reinforce = Spell("Metal", "Reinforce", 10f,
            new SpellEffect_Fortify { points = 250f, duration = 900f, radius = 2.5f });
        var vanes = Spell("Wind", "TurnTheVanes", 180f,
            new SpellEffect_PowerBoost { duration = 250f, radius = 2.5f, plants = new List<ThingDef> { new() } });
        var affinityVariants = new[]
        {
            new AffinityVariantDef { defName = "Plasma", parent = "Lightning" },
            new AffinityVariantDef { defName = "Soot", parent = "Fire" }
        };

        EngineeringBalance.Apply(new[] { jump, other, fakeVariant, weld, clean, charge, variant, arc, mend, reinforce, vanes },
            affinityVariants);

        var mech = new Pawn
        {
            def = new ThingDef { race = new RaceProperties { intelligence = Intelligence.ToolUser, maxMechEnergy = 100 } },
            needs = new Pawn_NeedsTracker()
        };
        AccessTools.Field(typeof(RaceProperties), "fleshType").SetValue(mech.RaceProps, FleshTypeDefOf.Mechanoid);
        mech.health = new Pawn_HealthTracker(mech);
        mech.needs.energy = new Need_MechEnergy(mech);
        var jumpRun = new SpellRun { spell = jump, potency = 2f, level = 1 };
        mech.needs.energy.CurLevel = 40f;
        Effect<SpellEffect_MechPower>(jump).Apply(jumpRun, new SpellMoment { thing = mech });
        check(Near(mech.needs.energy.CurLevel, 50f), "Jumpstart restores 5 × native potency to the mech at level 1");
        mech.needs.energy.CurLevel = 95f;
        Effect<SpellEffect_MechPower>(jump).Apply(jumpRun, new SpellMoment { thing = mech });
        check(Near(mech.needs.energy.CurLevel, 100f), "Jumpstart retains the mech's full-charge cap");
        check(Near(ManaCastUtility.Cooldown(null, jump), 500f), "Jumpstart uses a 500 second base cooldown");
        check(Near(ManaCastUtility.Cooldown(null, weld), 45f), "Field Weld uses a 45 second base cooldown");
        check(Effect<SpellEffect_MechPower>(other) == jumpEffect && Effect<SpellEffect_MechPower>(fakeVariant) == jumpEffect
            && jumpEffect.energy == 30f, "a shared effect and an unrelated affinity do not inherit Jumpstart settings");

        var heal = Effect<SpellEffect_Heal>(weld);
        check(heal.amount == 10f && !heal.scars && heal.maxAge * 60f == GenDate.TicksPerDay,
            "Field Weld uses a 10 HP base and exactly one day of non-permanent injuries");
        check(Effect<SpellEffect_Heal>(clean) == sharedHeal && sharedHeal.amount == 40f && sharedHeal.scars,
            "a spell sharing Field Weld's original effect retains its heal amount and scar healing");
        NativeWounds(check, mech, weld);

        var chargeBarrage = Effect<SpellEffect_Barrage>(charge);
        check(((SpellEffect_Power)chargeBarrage.effects.Single()).energy == 2f &&
            chargeBarrage.bound && Near(chargeBarrage.interval, .5f) && charge.cast.channel == 8f,
            "Charge uses 2 energy per native half-second pulse during the eight second base channel");
        check(Effect<SpellEffect_Barrage>(variant).effects.Single() is SpellEffect_Power { energy: 2f } &&
            Near(variant.cast.manaFactor, 1.3f) && chargeEffect.energy == 8f,
            "the registered Plasma variant gets the Charge balance without changing its other modifiers");
        var arcBarrage = Effect<SpellEffect_Barrage>(arc);
        check(arcBarrage.effects.Single() is SpellEffect_Repair { amount: 5f, buildings: true, mechs: true } &&
            Near(arcBarrage.interval, .5f) && arc.cast.channel == 8f && repairEffect.amount == 15f,
            "Arc Weld uses 5 HP per native pulse and retains building and mech targets");
        check(Effect<SpellEffect_Repair>(mend) is
            { amount: 40f, radius: 2f, naturalRock: true, stuff: not null, on: "mend" } && mend.cast.cooldown == 10f,
            "Mend Stone uses 40 HP and retains native rock eligibility and effect timing");
        check(Effect<SpellEffect_Fortify>(reinforce) is { points: 100f, duration: 900f, radius: 2.5f },
            "Reinforce uses 100 base ward points and retains radius and duration");
        check(Effect<SpellEffect_PowerBoost>(vanes) is { duration: 120f, radius: 2.5f, plants.Count: 1 } &&
            vanes.cast.cooldown == 180f, "Turn the Vanes uses 120 base seconds and retains turbine targeting and cooldown");
        ConfiguredRules(check);
    }

    private static void ConfiguredRules(Action<bool, string> check)
    {
        bool enabled = Options.Enabled;
        bool fieldWeld = Options.FieldWeldEnabled;
        int energy = Options.JumpstartEnergy;
        int cooldown = Options.JumpstartCooldown;
        try
        {
            Options.Enabled = true;
            Options.FieldWeldEnabled = false;
            Options.JumpstartEnergy = 7;
            Options.JumpstartCooldown = 200;
            var jump = Spell("Metal", "Jumpstart", 10f, new SpellEffect_MechPower { energy = 30f });
            var variant = Spell("Rust", "Jumpstart", 15f, new SpellEffect_MechPower { energy = 45f });
            var nativeWeld = new SpellEffect_Heal { amount = 40f, scars = true };
            var weld = Spell("Metal", "FieldWeld", 12f, nativeWeld);
            EngineeringBalance.Apply(new[] { variant, jump, weld },
                new[] { new AffinityVariantDef { defName = "Rust", parent = "Metal" } });

            check(ManaCastUtility.Cooldown(null, jump) == 200f && Effect<SpellEffect_MechPower>(jump).energy == 7f,
                "configured Jumpstart values are used by the cast");
            check(ManaCastUtility.Cooldown(null, variant) == 300f && Effect<SpellEffect_MechPower>(variant).energy == 10.5f,
                "generated variants retain their strengths relative to their original parent");
            check(Effect<SpellEffect_Heal>(weld) == nativeWeld && ManaCastUtility.Cooldown(null, weld) == 12f,
                "the Field Weld toggle preserves its native effect while Jumpstart remains enabled");

            Options.Enabled = false;
            var nativeJump = Spell("Metal", "Jumpstart", 10f, new SpellEffect_MechPower { energy = 30f });
            EngineeringBalance.Apply(new[] { nativeJump }, Array.Empty<AffinityVariantDef>());
            check(ManaCastUtility.Cooldown(null, nativeJump) == 10f && Effect<SpellEffect_MechPower>(nativeJump).energy == 30f,
                "the module toggle preserves native engineering spells");
        }
        finally
        {
            Options.Enabled = enabled;
            Options.FieldWeldEnabled = fieldWeld;
            Options.JumpstartEnergy = energy;
            Options.JumpstartCooldown = cooldown;
        }
    }

    private static void NativeWounds(Action<bool, string> check, Pawn mech, SpellDef weld)
    {
        var recent = Wound(mech, GenDate.TicksPerDay, 65f);
        var old = Wound(mech, GenDate.TicksPerDay + 1, 45f);
        var permanent = Wound(mech, GenDate.TicksPerHour, 50f, permanent: true);
        var run = new SpellRun { spell = weld, potency = 2f, level = 1 };
        Effect<SpellEffect_Heal>(weld).Apply(run, new SpellMoment { thing = mech });
        check(recent.Severity == 45f && old.Severity == 45f && permanent.Severity == 50f,
            "native healing spends 10 × potency on a recent wound at the age boundary and leaves older injuries and scars");
    }

    private static Hediff_Injury Wound(Pawn mech, int age, float severity, bool permanent = false)
    {
        var wound = new FixtureInjury { pawn = mech, def = new HediffDef { maxSeverity = 1000f }, ageTicks = age, Severity = severity };
        if (permanent)
        {
            var scar = new HediffComp_GetsPermanent { parent = wound, isPermanentInt = true };
            wound.comps = new List<HediffComp> { scar };
        }
        mech.health.hediffSet.hediffs.Add(wound);
        return wound;
    }

    private sealed class FixtureInjury : Hediff_Injury
    {
        // The native spell still selects the injuries and allocates its healing budget.
        // A sparse pawn fixture has no body/capacity state to recalculate after healing.
        public override void Heal(float amount) => Severity -= amount;
    }

    private static T Effect<T>(SpellDef spell) where T : SpellEffect => spell.cast.effects.OfType<T>().Single();

    private static SpellEffect_Barrage Barrage(SpellEffect payload) => new()
    {
        bound = true, interval = .5f, radius = 0f, seek = 0f, effects = new() { payload }
    };

    private static SpellDef Spell(string affinity, string name, float cooldown, SpellEffect effect, float channel = 0f) => new()
    {
        defName = "MO_Spell_" + affinity + "_" + name,
        affinity = affinity,
        cast = new SpellCast { cooldown = cooldown, channel = channel, effects = new() { effect } },
    };

    private static bool Near(float left, float right) => Math.Abs(left - right) < .001f;
}
