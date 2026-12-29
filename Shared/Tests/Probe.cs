using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ManaOdyssey;
using UnityEngine;
using Verse;

namespace Aetherion.ModuleProbe;

// Entry screen only. Include only in a disposable copy of the game with an isolated profile.
[StaticConstructorOnStartup]
internal static class Probe
{
    static bool ran;
    static readonly bool Reload = GenCommandLine.CommandLineArgPassed("AetherionModulesReload");
    static readonly string FileName = Path.Combine(GenFilePaths.SaveDataFolderPath, Reload ? "module-reload.log" : "module-probe.log");

    static Probe()
    {
        if (!GenCommandLine.CommandLineArgPassed("AetherionModulesProbe")) return;
        Application.runInBackground = true;
        new Harmony("manaether.aetherion.moduletest").Patch(AccessTools.Method(typeof(UIRoot_Entry), "UIRootOnGUI"),
            postfix: new HarmonyMethod(typeof(Probe), nameof(Draw)));
    }

    static void Write(string line) => File.AppendAllText(FileName, line + Environment.NewLine);
    static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
        Write("PASS " + description);
    }

    static void Draw()
    {
        if (ran || LongEventHandler.AnyEventNowOrWaiting || Event.current?.type != EventType.Repaint) return;
        ran = true;
        try { Verify(); Write("COMPLETE"); }
        catch (Exception ex) { Write("FAIL " + ex); }
    }

    static object Field(object obj, string name) => AccessTools.Field(obj.GetType(), name).GetValue(obj);

    static void Verify()
    {
        var mods = LoadedModManager.ModHandles.Where(m => m.GetType().Namespace?.StartsWith("Aetherion.ManaOdysseyRebalance") == true).ToArray();
        Check(mods.Length == 3 && mods.Select(m => m.SettingsCategory()).Distinct().Count() == 3, "three independent settings categories");
        foreach (var m in mods)
        {
            var type = m.GetType();
            var options = type.Assembly.GetType(type.Namespace + ".Options", true);
            string id = (string)AccessTools.Field(options, "Id").GetValue(null);
            var expected = type.Name switch {
                "CoreMod" => new Dictionary<string, int> { ["Enabled"] = 0 },
                "NutritionMod" => new Dictionary<string, int> {
                    ["Novice"] = 73, ["LimitBomb"] = 1, ["TimberBase"] = 11, ["ScaleFood"] = 0,
                    ["BaseFood"] = 7, ["LimitSummons"] = 1, ["RipenDaysPercent"] = 55, ["JumpstartEnergy"] = 7, ["CheerBase"] = 9 },
                "ColonyMod" => new Dictionary<string, int> { ["Stanch"] = 1, ["Mend"] = 1, ["HealingSap"] = 1, ["Quicken"] = 1, ["Cheer"] = 1 },
                _ => throw new Exception(type.Name)
            };
            bool enabled = !Reload || type.Name != "CoreMod";
            Check(Harmony.HasAnyPatches(id) == enabled, "isolated patch owner " + id);
            var settings = Field(m, "settings");
            foreach (var rule in (IEnumerable)Field(settings, "fields"))
            {
                string key = (string)Field(rule, "key");
                int current = Convert.ToInt32(AccessTools.Property(options, key).GetValue(null));
                int want = Reload && expected.TryGetValue(key, out int configured) ? configured : (int)Field(rule, "initial");
                if (current != want) throw new Exception($"{key} expected {want} got {current}");
            }
            m.DoSettingsWindowContents(new Rect(-1200, 0, 760, 536));
            Write("PASS drew " + m.SettingsCategory());
            if (type.Name == "NutritionMod")
            {
                Check(m.SettingsCategory().Contains(Reload ? "Équilibrage des sorts" : "Spell Balance"), "expected language");
                var tabs = Field(m, "tabs");
                foreach (string tab in (string[])AccessTools.Field(tabs.GetType(), "Names").GetValue(null))
                {
                    AccessTools.Property(tabs.GetType(), "Section").SetValue(tabs, tab);
                    m.DoSettingsWindowContents(new Rect(-1200, 0, 760, 536));
                    Write("PASS drew tab " + tab);
                }
                var defs = DefDatabase<SpellDef>.AllDefsListForReading;
                foreach (string suffix in new[] { "_Ripen", "_FastForward", "_RaiseGrove", "_Preserve", "_Jumpstart",
                    "_FieldWeld", "_Charge", "_ArcWeld", "_MendStone", "_Reinforce", "_TurnTheVanes", "_Cheer", "_Firework",
                    "_HealingSap", "_Smelt", "_Mend", "_Stanch", "_TimberHarvest" })
                {
                    var matches = defs.Where(d => d.defName.EndsWith(suffix, StringComparison.Ordinal)).ToList();
                    Check(matches.Count >= 4, "base spell and variants present " + suffix);
                    foreach (var spell in matches)
                    {
                        var ctx = new SpellContext { spell = spell, level = 5, potency = 2f, damage = 1f };
                        var lines = SpellSummary.Lines(ctx);
                        Check(lines != null && lines.Any() && lines.All(l => !l.Contains("Aetherion_")), "localized values " + spell.defName);
                        if (suffix == "_Ripen")
                        {
                            var grow = spell.cast.effects.OfType<SpellEffect_Grow>().Single();
                            Check(!grow.harvestable && Math.Abs(grow.days - (Reload ? .55f : .4f)) < .001f, "Ripen without floor " + spell.defName);
                        }
                        if (spell.defName == "MO_Spell_Metal_Jumpstart")
                            Check(spell.cast.effects.OfType<SpellEffect_MechPower>().Single().energy == (Reload ? 7f : 5f), "Jumpstart energy");
                        if (spell.defName == "MO_Spell_Love_Cheer")
                            Check(lines.Any(l => l.Contains(Reload ? "32" : "18")), "Cheer tooltip uses calculated power");
                    }
                }
            }
            if (!Reload)
            {
                foreach (var rule in (IEnumerable)Field(settings, "fields"))
                    if (expected.TryGetValue((string)Field(rule, "key"), out int value))
                        AccessTools.Field(rule.GetType(), "value").SetValue(rule, value);
                m.WriteSettings();
            }
            if (Reload && type.Name == "ColonyMod")
            {
                var colony = type.Assembly.GetType(type.Namespace + ".ColonyCasting", true);
                var get = AccessTools.Method(colony, "Profile");
                foreach (var name in new[] { "Blood_Stanch", "Light_Mend", "Wood_HealingSap", "Time_Quicken", "Love_Cheer" })
                {
                    var spell = DefDatabase<SpellDef>.GetNamed("MO_Spell_" + name);
                    Check(get.Invoke(null, new object[] { spell }).ToString() != "None", "eligible native profile " + name);
                }
            }
        }
        var bolt = new SpellContext { spell = DefDatabase<SpellDef>.GetNamed("MO_Spell_Mana_ManaBolt"), level = 1 };
        Check(Math.Abs(bolt.Damage(100) - (Reload ? 73 : 100)) < .01f, "actual configured Novice damage");
        var sap = DefDatabase<SpellDef>.AllDefsListForReading.Where(s => s.defName.EndsWith("_HealingSap", StringComparison.Ordinal)).ToList();
        Write("Healing Sap definitions " + string.Join(", ", sap.Select(d => d.defName)));
        var timber = DefDatabase<SpellDef>.AllDefsListForReading.Where(s => s.defName.EndsWith("_TimberHarvest", StringComparison.Ordinal)).ToList();
        Write("Timber definitions " + string.Join(", ", timber.Select(d => d.defName)));
    }
}
