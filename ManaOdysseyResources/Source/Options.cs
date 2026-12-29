using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Verse;

[assembly: InternalsVisibleTo("Aetherion.TimberTests")]

namespace Aetherion.ManaOdysseyRebalance.Resources;

public sealed class ResourcesMod : StandaloneMod
{
    public ResourcesMod(ModContentPack pack) : base(pack) { }
}

internal static class Options
{
    internal const string Id = "manaether.aetherion.manaodysseyresources";
    internal const string Prefix = "Aetherion_MOResources_";
    internal static bool Enabled { get; set; } = true;
    internal static int EarlyYield { get; set; } = 6;
    internal static int MidYield { get; set; } = 8;
    internal static int MasterYield { get; set; } = 10;
    internal static int BlossomBonus { get; set; } = 2;
    internal static int WaitHours { get; set; } = 8;

    internal static List<Rule> Create() => new()
    {
        new("Enabled", true, v => Enabled = v),
        new("EarlyYield", 6, 1, 75, v => EarlyYield = v),
        new("MidYield", 8, 1, 75, v => MidYield = v),
        new("MasterYield", 10, 1, 75, v => MasterYield = v),
        new("BlossomBonus", 2, 0, 15, v => BlossomBonus = v),
        new("WaitHours", 8, 1, 24, v => WaitHours = v),
    };
}
