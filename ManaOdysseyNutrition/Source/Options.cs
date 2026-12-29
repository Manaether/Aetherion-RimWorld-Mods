using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Verse;

[assembly: InternalsVisibleTo("Aetherion.NutritionTests")]

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

public sealed class NutritionMod : StandaloneMod
{
    public NutritionMod(ModContentPack pack) : base(pack) { }
}

internal static class Options
{
    internal const string Id = "manaether.aetherion.manaodysseynutrition";
    internal const string Prefix = "Aetherion_MONutrition_";
    internal static bool Enabled { get; set; } = true;
    internal static bool RemoveFood { get; set; } = true;
    internal static bool LimitSummons { get; set; } = false;
    internal static int SummonHeal { get; set; } = 3;
    internal static int PatientSeconds { get; set; } = 20;
    internal static bool ManualCureOnly { get; set; } = false;

    internal static List<Rule> Create() => new()
    {
        new("Enabled", true, v => Enabled = v),
        new("RemoveFood", true, v => RemoveFood = v),
        new("LimitSummons", false, v => LimitSummons = v),
        new("SummonHeal", 3, 1, 10, v => SummonHeal = v, "", "LimitSummons"),
        new("PatientSeconds", 20, 5, 120, v => PatientSeconds = v, "", "LimitSummons"),
        new("ManualCureOnly", false, v => ManualCureOnly = v),
    };
}
