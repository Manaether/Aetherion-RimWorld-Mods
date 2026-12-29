using System.Collections.Generic;

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

internal static partial class Options
{
    internal static bool CombatRules { get; set; } = true;
    internal static int Novice { get; set; } = 100;
    internal static int Adept { get; set; } = 100;
    internal static int Expert { get; set; } = 100;
    internal static int Saint { get; set; } = 100;
    internal static int King { get; set; } = 100;
    internal static int Emperor { get; set; } = 100;
    internal static int God { get; set; } = 100;
    internal static bool LimitPierce { get; set; } = true;
    internal static bool LimitBomb { get; set; } = false;
    internal static int BombReach { get; set; } = 58;

    internal static List<Rule> CombatOptions() => new()
    {
        new("CombatRules", true, v => CombatRules = v),
        new("Novice", 100, 25, 200, v => Novice = v, "%"),
        new("Adept", 100, 25, 200, v => Adept = v, "%"),
        new("Expert", 100, 25, 200, v => Expert = v, "%"),
        new("Saint", 100, 25, 200, v => Saint = v, "%"),
        new("King", 100, 25, 200, v => King = v, "%"),
        new("Emperor", 100, 25, 200, v => Emperor = v, "%"),
        new("God", 100, 25, 200, v => God = v, "%"),
        new("LimitPierce", true, v => LimitPierce = v),
        new("LimitBomb", false, v => LimitBomb = v),
        new("BombReach", 58, 25, 100, v => BombReach = v, "", "LimitBomb"),
    };
}
