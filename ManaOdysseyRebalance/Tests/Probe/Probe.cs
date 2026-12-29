using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey;
using ManaOdyssey.Core;
using ManaOdyssey.Hud;
using Verse;

namespace Aetherion.MasteryProbe;

// Test-only assembly for a disposable profile. No world, colony or save is required.
[StaticConstructorOnStartup]
internal static class Probe
{
    static readonly string PathName = Path.Combine(GenFilePaths.SaveDataFolderPath, "mastery-probe.log");
    static bool ran;
    static Probe()
    {
        if (!GenCommandLine.CommandLineArgPassed("AetherionMasteryProbe")) return;
        UnityEngine.Application.runInBackground = true;
        new Harmony("manaether.aetherion.masteryprobe").Patch(
            AccessTools.Method(typeof(UIRoot_Entry), "UIRootUpdate"),
            postfix: new HarmonyMethod(typeof(Probe), nameof(Tick)));
    }

    static void Record(string text) => File.AppendAllText(PathName, text + Environment.NewLine);
    static void Check(bool success, string text)
    {
        if (!success) throw new Exception(text);
        Record("PASS " + text);
    }
    static void Set(object obj, string name, object value) => AccessTools.Field(obj.GetType(), name).SetValue(obj, value);
    static T Get<T>(object obj, string name) => (T)AccessTools.Field(obj.GetType(), name).GetValue(obj);

    static void Tick()
    {
        if (ran || LongEventHandler.AnyEventNowOrWaiting) return;
        ran = true;
        try { Verify(); Record("COMPLETE"); }
        catch (Exception ex) { Record("FAIL " + ex); }
    }

    static void Verify()
    {
        var core = new CompManaCore();
        Set(core, "rolled", true);
        Set(core, "mage", true);
        Set(core, "refined", .125f);
        Set(core, "stagePaid", 0);
        Set(core, "spellPoints", 80);
        var bolt = DefDatabase<SpellDef>.GetNamed("MO_Spell_Mana_ManaBolt");
        var tree = MagicTree.Mana;
        var node = tree.NodeOf(bolt);
        Check(core.Learn(tree, node) && core.Learn(tree, node) && !core.Learn(tree, node) &&
            core.SpellPoints == 78, "Black refuses a third point on the real Mana Bolt node");
        var refusal = core.CanRead(bolt);
        Check(!refusal.Accepted && !string.IsNullOrEmpty(refusal.Reason), "Book message · " + refusal.Reason);
        var pawn = (Pawn)RuntimeHelpers.GetUninitializedObject(typeof(Pawn));
        Set(pawn, "comps", new List<ThingComp> { core });
        var window = RuntimeHelpers.GetUninitializedObject(typeof(Window_MagicTree));
        Set(window, "pawn", pawn);
        Set(window, "core", core);
        Set(window, "tree", tree);
        Set(window, "shown", node);
        Set(window, "s", 1f);
        Set(window, "ui", 1f);
        Set(window, "tabB", true);
        Set(window, "raw", true);
        object Panel() => AccessTools.Method(window.GetType(), "Panel").Invoke(window, null);
        var panel = Panel();
        Check(!Get<bool>(panel, "can") && Get<List<string>>(panel, "needs")?.Count > 0, "tree blocks the purchase and displays the reason");
        Set(core, "refined", CoreStage.HoursTo(3) + .125f);
        Set(core, "lent", CoreStage.HoursTo(3));
        Check(!Get<bool>(Panel(), "can") && !tree.CanLearn(core, node), "temporary Red cannot buy L3");
        Set(core, "lent", 0f);
        Check(Get<bool>(Panel(), "can") && core.LearnFromGrimoire(bolt), "permanent Red reopens tree and book");
        Get<Dictionary<SpellDef,int>>(core, "spells")[bolt] = 5;
        Set(core, "bonuses", null);
        panel = Panel();
        string label = Get<string>(panel, "levelLine");
        Check(label.Contains("4") && label.Contains("5") && !Get<bool>(panel, "can"), "stored and usable · " + label);
        Check(core.SpellBonus(bolt, PassiveStat.Pierce) == 0, "Red suppresses mastery pierce");
        Set(core, "refined", CoreStage.HoursTo(6) + .125f);
        Check(core.SpellBonus(bolt, PassiveStat.Pierce) == 3 && Get<bool>(Panel(), "max") && core.SpellPoints == 78,
            "Orange restores real mastery with no new point cost");
        var sproutling = DefDatabase<SpellDef>.GetNamed("MO_Spell_Wood_Quicken");
        var summonEffect = sproutling.cast.effects.OfType<SpellEffect_Summon>().First();
        var pet = (Pawn)RuntimeHelpers.GetUninitializedObject(typeof(Pawn));
        pet.kindDef = summonEffect.kind;
        Set(core, "refined", .125f);
        var summoned = new HediffComp_Summoned { level = 5, master = pawn };
        var innate = new SummonSpell { spell = summonEffect.casts };
        SpellRun Next() => (SpellRun)AccessTools.Method(summoned.GetType(), "RunOf").Invoke(summoned,
            new object[] { innate, LocalTargetInfo.Invalid, pet });
        var auto = Next();
        auto.Throw();
        var ordered = Next();
        ordered.CastFromSource();
        Check(auto.level == 2 && ordered.level == 2 && summoned.level == 5,
            "Sproutling inherits its own Black rank for both casts");
        var copy = new SpellRun { spell = innate.spell, level = 5, caster = pawn };
        copy.Throw();
        Check(copy.level == 0, "a copy of Adept Healing Sap remains locked for the same owner");
        var sap = MagicTree.For("Wood").NodeOf(innate.spell);
        Get<Dictionary<SpellDef,int>>(core, "spells")[innate.spell] = 2;
        Set(core, "affinity", "Wood");
        Set(window, "tree", MagicTree.For("Wood"));
        Set(window, "shown", sap);
        panel = Panel();
        Check(!Get<bool>(panel, "can") && Get<int>(panel, "state") != 0 && Get<int>(panel, "level") == 0,
            "an off-path dormant grimoire rank displays its restoration gate");
    }
}
