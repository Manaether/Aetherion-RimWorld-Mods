using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Aetherion.ManaOdysseyRebalance.Nutrition;

internal sealed class SpellTabs
{
    internal static readonly string[] Names = { "Harvest", "Farms", "Engineering", "Sap", "Care", "Combat" };
    internal string Section { get; private set; } = Names[0];

    internal void Draw(ref Rect rect, ref Vector2 scroll, Func<string, string> label)
    {
        const int row = 34;
        int columns = rect.width >= 870 ? 6 : rect.width >= 470 ? 3 : 2;
        float width = rect.width / columns;
        var color = GUI.color;
        for (int i = 0; i < Names.Length; i++)
        {
            var bounds = new Rect(rect.x + (i % columns) * width, rect.y + 48f + i / columns * row, width - 4f, row - 3f);
            GUI.color = Names[i] == Section ? new Color(.56f, .91f, 1f) : color;
            if (Widgets.ButtonText(bounds, label("Tab" + Names[i])))
            {
                Section = Names[i];
                scroll = Vector2.zero;
            }
        }
        GUI.color = color;
        rect.yMin += row * (Names.Length / columns) + 4f;
    }

    internal bool Visible(Rule rule, List<Rule> fields)
    {
        if (rule.section != null && rule.section != Section) return false;
        if (rule.parent == null) return true;
        bool invert = rule.parent[0] == '!';
        var parent = invert ? rule.parent.Substring(1) : rule.parent;
        return (fields.Find(f => f.key == parent).value != 0) != invert;
    }
}
