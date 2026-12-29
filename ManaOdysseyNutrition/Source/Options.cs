using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Verse;

[assembly: InternalsVisibleTo("Aetherion.NutritionTests")]

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

// Retain the former Healing Sap package, DLL and mod handle so updates keep existing settings.
public sealed class NutritionMod : StandaloneMod
{
    public NutritionMod(ModContentPack pack) : base(pack)
    {
        if (Options.OldCombat || Options.OldResources)
            Log.Warning("[Aetherion] Spell Balance found a retired Combat or Resources DLL. Overlapping rules are inactive. Disable those older modules and restart.");
    }
}

internal static partial class Options
{
    internal const string Id = "manaether.aetherion.manaodysseynutrition";
    internal const string Prefix = "Aetherion_MONutrition_";
    private static bool Loaded(string suffix) => AppDomain.CurrentDomain.GetAssemblies()
        .Any(a => a.GetName().Name == "Aetherion.ManaOdyssey" + suffix);
    internal static readonly bool OldResources = Loaded("Resources");
    internal static readonly bool OldCombat = Loaded("Combat");
    internal static bool CombatActive => Enabled && CombatRules && !OldCombat;
    internal static bool SapActive => Enabled && SapRules;
    internal static bool TimberActive => Enabled && Timber && !OldResources;

    internal static bool Enabled { get; set; } = true;
    internal static bool SapRules { get; set; } = true;
    internal static bool ScaleFood { get; set; } = true;
    internal static int BaseFood { get; set; } = 10;
    internal static bool LimitSummons { get; set; }
    internal static int SummonHeal { get; set; } = 3;
    internal static int PatientSeconds { get; set; } = 20;
    internal static bool ManualCureOnly { get; set; }
    internal static bool Timber { get; set; } = true;
    internal static bool ScaleTimber { get; set; } = true;
    internal static int TimberBase { get; set; } = 5;
    internal static int EarlyYield { get; set; } = 6;
    internal static int MidYield { get; set; } = 8;
    internal static int MasterYield { get; set; } = 10;
    internal static int BlossomBonus { get; set; } = 2;
    internal static int WaitHours { get; set; } = 8;
    internal static bool Smelt { get; set; } = true;
    internal static int SmeltBase { get; set; } = 6;
    internal static bool Cheer { get; set; } = true;
    internal static int CheerBase { get; set; } = 5;
    internal static bool Firework { get; set; } = true;
    internal static int FireworkBase { get; set; } = 10;
    internal static bool Stanch { get; set; } = true;
    internal static int StanchBase { get; set; } = 50;
    internal static bool Mend { get; set; } = true;
    internal static int MendBase { get; set; } = 25;

    internal static List<Rule> Create()
    {
        var fields = new List<Rule> { new Rule("Enabled", true, v => Enabled = v) { SaveKey = "SpellBalanceEnabled" } };
        void Add(string page, IEnumerable<Rule> rules)
        {
            foreach (var rule in rules)
            {
                rule.section = page;
                fields.Add(rule);
            }
        }
        Add("Harvest", new Rule[] {
            new("Timber", true, v => Timber = v),
            new("ScaleTimber", true, v => ScaleTimber = v),
            new("TimberBase", 5, 1, 75, v => TimberBase = v, "", "ScaleTimber"),
            new("EarlyYield", 6, 1, 75, v => EarlyYield = v, "", "!ScaleTimber"),
            new("MidYield", 8, 1, 75, v => MidYield = v, "", "!ScaleTimber"),
            new("MasterYield", 10, 1, 75, v => MasterYield = v, "", "!ScaleTimber"),
            new("BlossomBonus", 2, 0, 15, v => BlossomBonus = v, "", "Timber"),
            new("WaitHours", 8, 1, 24, v => WaitHours = v, " h", "Timber"),
            new("Smelt", true, v => Smelt = v),
            new("SmeltBase", 6, 1, 50, v => SmeltBase = v, "", "Smelt"),
        });
        // The original module's Enabled and RemoveFood keys control Healing Sap only.
        Add("Sap", new Rule[] {
            new Rule("SapRules", true, v => SapRules = v) { SaveKey = "Enabled" },
            new Rule("ScaleFood", true, v => ScaleFood = v) { SaveKey = "RemoveFood" },
            new("BaseFood", 10, 0, 100, v => BaseFood = v, "%", "ScaleFood"),
            new("LimitSummons", false, v => LimitSummons = v),
            new("SummonHeal", 3, 1, 10, v => SummonHeal = v, "", "LimitSummons"),
            new("PatientSeconds", 20, 5, 120, v => PatientSeconds = v, " s", "LimitSummons"),
            new("ManualCureOnly", false, v => ManualCureOnly = v),
        });
        Add("Care", new Rule[] {
            new("Cheer", true, v => Cheer = v),
            new("CheerBase", 5, 0, 100, v => CheerBase = v, "%", "Cheer"),
            new("Firework", true, v => Firework = v),
            new("FireworkBase", 10, 0, 100, v => FireworkBase = v, "%", "Firework"),
            new("Stanch", true, v => Stanch = v),
            new("StanchBase", 50, 0, 500, v => StanchBase = v, "‰", "Stanch"),
            new("Mend", true, v => Mend = v),
            new("MendBase", 25, 0, 500, v => MendBase = v, "‰", "Mend")
        });
        Add("Farms", AgricultureRules());
        Add("Engineering", EngineeringRules());
        Add("Combat", CombatOptions());
        return fields;
    }
}
