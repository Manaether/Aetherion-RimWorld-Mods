using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ManaOdyssey.Core;
using ManaOdyssey.Hud;
using Verse;

namespace Aetherion.ManaOdysseyRebalance;

[HarmonyPatch(typeof(Window_MagicTree), "ShownLevel")]
internal static class TreeBadge
{
    private static void Postfix(CompManaCore ___core, MagicTree.Node n, ref int __result)
    {
        if (__result <= 0 || !n.IsSpell) return;
        // The graph also calls ShownLevel to follow learned prerequisites.
        // Dormant nodes still connect their children. StateOf hides their pips.
        int cap = Mastery.Cap(___core, n.spell);
        if (cap > 0) __result = Math.Min(__result, cap);
    }
}

[HarmonyPatch(typeof(Window_MagicTree), "StateOf")]
internal static class TreeHighlight
{
    private static void Postfix(CompManaCore ___core, MagicTree.Node n, ref int __result)
    {
        if (__result > 0 && n.IsSpell && Mastery.Cap(___core, n.spell) == 0) __result = 0;
    }
}

[HarmonyPatch(typeof(Window_MagicTree), "Panel")]
internal static class TreePanel
{
    private static readonly Type Window = typeof(Window_MagicTree);
    private static readonly FieldInfo Core = AccessTools.Field(Window, "core");
    private static readonly FieldInfo Shown = AccessTools.Field(Window, "shown");
    private static readonly FieldInfo Panel = AccessTools.Field(Window, "panel");
    private sealed class LastStage { internal int value = -1; }
    private static readonly ConditionalWeakTable<Window_MagicTree, LastStage> Previous = new();

    private static void Prefix(Window_MagicTree __instance, CompManaCore ___core)
    {
        // The native panel cache checks points and rank, but a borrowed or
        // restored stage can change without altering either.
        int stage = Mastery.Permanent(___core);
        LastStage last = Previous.GetOrCreateValue(__instance);
        if (last.value == stage) return;
        last.value = stage;
        Panel.SetValue(__instance, null);
    }

    private static int Visible(CompManaCore core, MagicTree tree, MagicTree.Node node)
    {
        int stored = core.LevelOf(tree, node);
        return node.IsSpell ? Math.Min(stored, Mastery.Cap(core, node.spell)) : stored;
    }

    private static bool Open(MagicTree tree, Func<MagicTree.Node, int> learned, MagicTree.Node node) =>
        (node.IsSpell && learned(node) > 0) || tree.Open(learned, node);

    private static int Current(CompManaCore core, MagicTree.Node node) =>
        node.IsSpell ? Mastery.Permanent(core) : core.Stage;

    private static int Required(MagicTree.Node node, CompManaCore core) =>
        node.IsSpell ? Mastery.Required((int)node.spell.tier, Visible(core, null, node) + 1) : MagicTree.StageFor(node);

    private static string LevelLine(string original, CompManaCore core, MagicTree.Node node)
    {
        if (!node.IsSpell) return original;
        int known = core.LevelOf(node.spell);
        int usable = Math.Min(known, Mastery.Cap(core, node.spell));
        if (known == usable) return original;
        return "Aetherion_MO_Stored".Translate(known.Named("KNOWN"), usable.Named("USABLE"));
    }

    // The native detail panel calculates its own price, eligibility, layout and
    // localized reason. Change only the rank and stage inputs to those calculations.
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var level = AccessTools.Method(typeof(CompManaCore), nameof(CompManaCore.LevelOf),
            new[] { typeof(MagicTree), typeof(MagicTree.Node) });
        var open = AccessTools.Method(typeof(MagicTree), nameof(MagicTree.Open));
        var stage = AccessTools.PropertyGetter(typeof(CompManaCore), nameof(CompManaCore.Stage));
        var need = AccessTools.Method(typeof(MagicTree), nameof(MagicTree.StageFor));
        var line = AccessTools.Field(Panel.FieldType, "levelLine");
        int opens = 0, levels = 0, stages = 0, needs = 0, lines = 0;
        foreach (var op in instructions)
        {
            if (op.Calls(level))
            {
                levels++;
                op.opcode = OpCodes.Call;
                op.operand = AccessTools.Method(typeof(TreePanel), nameof(Visible));
            }
            else if (op.Calls(open))
            {
                opens++;
                op.opcode = OpCodes.Call;
                op.operand = AccessTools.Method(typeof(TreePanel), nameof(Open));
            }
            else if (op.Calls(stage) || op.Calls(need))
            {
                bool current = op.Calls(stage);
                if (current) stages++;
                else needs++;
                yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(op);
                yield return new CodeInstruction(OpCodes.Ldfld, current ? Shown : Core);
                op.opcode = OpCodes.Call;
                op.operand = AccessTools.Method(typeof(TreePanel), current ? nameof(Current) : nameof(Required));
            }
            else if (op.StoresField(line))
            {
                lines++;
                yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(op);
                yield return new CodeInstruction(OpCodes.Ldfld, Core);
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Ldfld, Shown);
                yield return CodeInstruction.Call(typeof(TreePanel), nameof(LevelLine));
            }
            yield return op;
        }
        if (opens != 1 || levels != 1 || stages != 3 || needs != 1 || lines != 2)
            throw new InvalidOperationException($"Unexpected Mana Odyssey tree panel layout ({opens}/{levels}/{stages}/{needs}/{lines}).");
    }
}
