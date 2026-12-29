using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Verse;

[assembly: InternalsVisibleTo("Aetherion.ColonyTests")]

namespace Aetherion.ManaOdysseyRebalance.Colony;

public sealed class ColonyMod : StandaloneMod
{
    public ColonyMod(ModContentPack pack) : base(pack) { }
}

internal static class Options
{
    internal const string Id = "manaether.aetherion.manaodysseycolonyautocast";
    internal const string Prefix = "Aetherion_MOColony_";
    internal static bool Enabled { get; set; } = true;
    internal static bool Stanch { get; set; } = false;
    internal static bool Mend { get; set; } = false;
    internal static bool HealingSap { get; set; } = false;
    internal static bool Quicken { get; set; } = false;
    internal static bool Cheer { get; set; } = false;
    internal static int ReservePercent { get; set; } = 40;
    internal static int EmergencyPercent { get; set; } = 15;
    internal static int Radius { get; set; } = 12;

    internal static List<Rule> Create() => new()
    {
        new("Enabled", true, v => Enabled = v),
        new("Stanch", false, v => Stanch = v),
        new("Mend", false, v => Mend = v),
        new("HealingSap", false, v => HealingSap = v),
        new("Quicken", false, v => Quicken = v),
        new("Cheer", false, v => Cheer = v),
        new("ReservePercent", 40, 0, 95, v => ReservePercent = v, "%"),
        new("EmergencyPercent", 15, 0, 95, v => EmergencyPercent = v, "%"),
        new("Radius", 12, 3, 25, v => Radius = v),
    };
}
