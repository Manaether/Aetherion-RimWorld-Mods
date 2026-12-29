using System;
using System.Linq;
using ManaOdyssey;

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

internal static class UtilityTests
{
    internal static void Run(Action<bool, string> check)
    {
        var settings = new ModuleSettings();
        var fields = settings.fields;
        check(fields.Select(r => r.SaveKey ?? r.key).Distinct().Count() == fields.Count, "save keys do not collide");
        check(SpellTabs.Names.All(s => fields.Exists(r => r.section == s)), "every page contains controls");
        check(fields.All(r => r.parent == null || fields.Exists(f => f.key == r.parent.TrimStart('!') &&
            f.toggle && f.section == r.section)), "all slider parents can be toggled on the same page");
        var tab = new SpellTabs();
        Rule Field(string key) => fields.Single(f => f.key == key);
        var run = new SpellRun { spell = new SpellDef { defName = "MO_Spell_Idol_Cheer" }, level = 5, potency = 2 };
        check(tab.Visible(Field("TimberBase"), fields) && !tab.Visible(Field("EarlyYield"), fields), "scaling shows a base yield");
        Field("ScaleTimber").value = 0;
        Field("CheerBase").value = 8;
        check(!tab.Visible(Field("TimberBase"), fields) && tab.Visible(Field("EarlyYield"), fields), "fixed mode shows rank bands");
        check(Math.Abs(UtilityAmounts.Joy(.15f, run) - .18f) < .001f, "menu edits wait for restart");
        settings.Activate();
        check(Math.Abs(UtilityAmounts.Joy(.15f, run) - .288f) < .001f, "custom Cheer amount scales exactly once");
        Field("Cheer").value = 0;
        Field("Smelt").value = 0;
        Field("Mend").value = 0;
        Field("SapRules").value = 0;
        settings.Activate();
        check(UtilityAmounts.Joy(.15f, run) == .15f && !Options.SapActive && Options.TimberActive, "care and sap opt-outs leave timber enabled");
        run.spell.defName = "MO_Spell_Light_Mend";
        check(UtilityAmounts.Blood(.05f, run) == .05f, "Mend opt-out leaves native loss removal");
        run.spell.defName = "MO_Spell_Metal_Smelt";
        check(UtilityAmounts.Steel(12f, run) == 12f, "Smelt opt-out retains original recipe");
        settings.Reset();
        settings.Activate();
        check(Options.SapActive && Options.ScaleTimber && UtilityAmounts.Steel(12f, run) == 15f, "restore defaults across pages");
    }
}
