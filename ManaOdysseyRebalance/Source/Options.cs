using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Verse;

[assembly: InternalsVisibleTo("Aetherion.MasteryTests")]

namespace Aetherion.ManaOdysseyRebalance;

public sealed class CoreMod : StandaloneMod
{
    public CoreMod(ModContentPack pack) : base(pack) { }
}

internal static class Options
{
    internal const string Id = "manaether.aetherion.manaodysseyrebalance";
    internal const string Prefix = "Aetherion_MOCore_";
    internal static bool Enabled { get; set; } = true;
    internal static bool Middle { get; set; } = true;
    internal static bool Mastery { get; set; } = true;
    internal static bool Borrowed { get; set; } = false;

    internal static List<Rule> Create() => new()
    {
        new("Enabled", true, v => Enabled = v),
        new("Middle", true, v => Middle = v),
        new("Mastery", true, v => Mastery = v),
        new("Borrowed", false, v => Borrowed = v),
    };
}
