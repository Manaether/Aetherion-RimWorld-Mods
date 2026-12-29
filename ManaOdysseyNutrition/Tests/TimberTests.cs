using Aetherion.ManaOdysseyRebalance.Nutrition;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using Verse;

namespace Aetherion.ManaOdysseyRebalance.Resources;

public static class TimberTests
{
    public static void Run(Action<bool, string> check)
    {
        YieldsAndNativeCooldown(check);
        SharedCooldown(check);
        SaveRoundTrip(check);
        PatchedCooldown(check);
    }

    private static void YieldsAndNativeCooldown(Action<bool, string> check)
    {
        foreach (string affinity in new[] { "Wood", "PetrifiedWood", "Mycelium", "Blossom" })
        {
            var spell = Spell(affinity);
            check(Math.Abs(ManaCastUtility.Cooldown(null, spell) * 60f - 20000f) < 0.01f,
                affinity + " timber cooldown is exactly eight game hours");
            check(ManaCastUtility.ManaCost(spell) == 24f, affinity + " timber keeps its 24 base mana");
            int bonusWood = affinity == "Blossom" ? 2 : 0;
            foreach (var (level, power, expected) in new[] {
                (1, .01f, 1), (1, 1f, 5), (2, 1f, 6), (3, 1f, 7), (4, 1f, 8),
                (5, 1f, 9), (5, 2f, 18), (5, 10f, 90), (1, .5f, 2) })
            {
                var ctx = new SpellContext { spell = spell, level = level, potency = power };
                check(Timber.Yield(ctx) == expected + bonusWood, affinity + " timber at L" + level + " potency " + power);
            }
        }

        var unrelated = new SpellDef
        {
            defName = "MO_Spell_Wood_RaiseGrove",
            affinity = "Wood",
            cast = new SpellCast { cooldown = 90f },
        };
        check(ManaCastUtility.Cooldown(null, unrelated) == 90f, "Raise Grove keeps its native cooldown");

        var repeat = AccessTools.PropertyGetter(typeof(SpellRun), "MayRepeat");
        var harvest = new SpellRun { spell = Spell("Wood") };
        check(repeat.Invoke(harvest, null) is false, "Timber does not trigger native Echo, Magnum Opus or Euterpe");
        check(repeat.Invoke(new SpellRun { spell = unrelated }, null) is true, "Unrelated spells can still repeat");

        bool enabled = Options.Enabled;
        int hours = Options.WaitHours;
        int early = Options.EarlyYield;
        bool scale = Options.ScaleTimber;
        int wood = Options.TimberBase;
        int bonus = Options.BlossomBonus;
        try
        {
            Options.Enabled = false;
            check(ManaCastUtility.Cooldown(null, harvest.spell) == 90f && repeat.Invoke(harvest, null) is true,
                "Disabling Resources restores native timber cooldown and repetition");
            Options.Enabled = true;
            Options.WaitHours = 4;
            Options.ScaleTimber = false;
            Options.EarlyYield = 3;
            Options.BlossomBonus = 1;
            var custom = new SpellContext { spell = Spell("Blossom"), level = 2 };
            check(Math.Abs(ManaCastUtility.Cooldown(null, custom.spell) * 60f - 10000f) < 0.01f
                && Timber.Yield(custom) == 4, "Resources settings feed both the runtime yield and cooldown");
            Options.ScaleTimber = true;
            Options.TimberBase = 7;
            custom.potency = 2f;
            check(Timber.Yield(custom) == 18, "configured yield scales before the flat Blossom bonus");
            Options.Timber = false;
            check(ManaCastUtility.Cooldown(null, custom.spell) == 90f && repeat.Invoke(harvest, null) is true,
                "disabling only timber restores native cooldown and repeats");
        }
        finally
        {
            Options.Enabled = enabled;
            Options.WaitHours = hours;
            Options.ScaleTimber = scale;
            Options.Timber = true;
            Options.TimberBase = wood;
            Options.EarlyYield = early;
            Options.BlossomBonus = bonus;
        }
    }

    private static void SharedCooldown(Action<bool, string> check)
    {
        var clock = new TimberCooldowns(null);
        var mage = new Pawn { thingIDNumber = 11 };
        var other = new Pawn { thingIDNumber = 12 };
        var first = Cast(mage, "Wood");
        var copied = Cast(mage, "Blossom");
        copied.source = other;
        copied.echo = true;

        check(clock.TryReserve(first, 5100), "Direct casting reserves the harvest for the mage");
        check(!clock.TryReserve(copied, 5101), "An echo cannot start before the reserved direct harvest lands");
        check(!clock.TryHarvest(copied, 5102, () => throw new InvalidOperationException()),
            "An echo reaching the wood effect directly cannot take the reservation");
        check(clock.TryHarvest(first, 5160, () => true), "The reserved harvest may place wood");
        check(clock.Remaining(mage, 5160) == 20000, "Wait begins when the wood lands");
        check(!clock.TryReserve(copied, 25159), "An echo cannot switch variants to bypass the same mage's wait");
        check(!clock.TryHarvest(copied, 25159, () => throw new InvalidOperationException()),
            "A bypass into the copied effect still cannot place wood one tick early");

        var independent = Cast(other, "Mycelium");
        check(clock.TryReserve(independent, 5161), "Another mage can harvest independently");
        check(!clock.TryHarvest(independent, 5162, () => false)
            && clock.Remaining(other, 5162) == 0, "A failed placement starts no wait and releases the mage");
        var interrupted = Cast(other, "PetrifiedWood");
        check(clock.TryReserve(interrupted, 5163), "Another attempt may start after failed placement");
        interrupted.cancelled = true;
        check(clock.Remaining(other, 5164) == 0, "An interrupted cast does not hold a reservation");
        check(clock.TryReserve(copied, 25160) && clock.TryHarvest(copied, 25160, () => true),
            "An alternate version can place wood exactly at the boundary");
        check(new TimberCooldowns(null).Remaining(mage, 5160) == 0, "A separate game has an independent cooldown");
    }

    private static void SaveRoundTrip(Action<bool, string> check)
    {
        var original = new TimberCooldowns(null);
        var first = Cast(new Pawn { thingIDNumber = 21 }, "Blossom");
        var unfinished = Cast(new Pawn { thingIDNumber = 22 }, "Wood");
        original.TryHarvest(first, 400, () => true);
        original.TryReserve(unfinished, 500);

        string path = Path.GetTempFileName();
        try
        {
            Scribe.saver.InitSaving(path, "testGame");
            original.ExposeData();
            Scribe.saver.FinalizeSaving();

            var loaded = new TimberCooldowns(null);
            Scribe.loader.InitLoading(path);
            loaded.ExposeData();
            // Both dictionary keys and values are read in LoadingVars. Stop
            // before Verse asks for the graphical client preferences.
            Scribe.ForceStop();

            var reloadedMage = new Pawn { thingIDNumber = 21 };
            var reloadedCast = Cast(reloadedMage, "PetrifiedWood");
            check(loaded.Remaining(reloadedMage, 1000) == 19400
                && !loaded.TryReserve(reloadedCast, 20399)
                && loaded.TryReserve(reloadedCast, 20400), "Scribing restores the same mage's exact timer across variants");
            check(loaded.Remaining(new Pawn { thingIDNumber = 22 }, 600) == 0,
                "Unfinished native callbacks do not hold the mage after reload");
        }
        finally
        {
            Scribe.ForceStop();
            File.Delete(path);
        }
    }

    private static void PatchedCooldown(Action<bool, string> check)
    {
        // A full Game constructor loads Def databases; the cooldown methods
        // only need its tick manager and component list in this test process.
        var game = (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
        var clock = new TimberCooldowns(game);
        AccessTools.Field(typeof(Game), "components").SetValue(game, new List<GameComponent> { clock });
        AccessTools.Field(typeof(Game), "tickManager").SetValue(game, new TickManager());
        Game previousGame = Current.Game;
        bool enabled = Options.Enabled;
        try
        {
            Current.Game = game;
            var pawn = new Pawn { thingIDNumber = 31 };
            var comp = new CompManaCast { parent = pawn };
            var first = Cast(pawn, "Wood");
            var next = Cast(pawn, "Blossom");
            int now = Find.TickManager.TicksGame;

            comp.StartCooldown(first.spell);
            check(comp.CooldownLeft(first.spell) == 0, "The native cooldown does not start before wood lands");
            clock.TryHarvest(first, now, () => true);
            check(comp.CooldownLeft(next.spell) == 20000, "The native cooldown HUD reads the shared timber timer");

            Options.Enabled = false;
            check(comp.CooldownLeft(next.spell) == 0, "Turning Resources off bypasses its timer immediately");
            Options.Enabled = true;
            check(comp.CooldownLeft(next.spell) == 20000, "Reenabling Resources recovers its unexpired timer");
        }
        finally
        {
            Options.Enabled = enabled;
            Current.Game = previousGame;
        }
    }

    private static SpellRun Cast(Pawn caster, string affinity) => new() { caster = caster, spell = Spell(affinity) };

    private static SpellDef Spell(string affinity) => new()
    {
        defName = "MO_Spell_" + affinity + "_TimberHarvest",
        affinity = affinity,
        cast = new SpellCast { cooldown = 90f, mana = 24f },
    };
}
