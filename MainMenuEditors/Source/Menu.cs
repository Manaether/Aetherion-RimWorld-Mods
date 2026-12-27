using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

[assembly: InternalsVisibleTo("Aetherion.EditorTests")]
namespace Aetherion.MainMenuEditors;

internal enum EditorKind { Xenotype, Ideo, Android, Scenario }

[StaticConstructorOnStartup]
internal static class Menu
{
    private const string Id = "manaether.aetherion.mainmenueditors";

    static Menu()
    {
        var h = new Harmony(Id);
        try
        {
            GeneticsEditors.Install(h);
            ScenarioEditor.Install(h);
            IdeologyEditor.Install(h);
            EditorSession.Install(h);
            h.Patch(AccessTools.Method(typeof(MainMenuDrawer), "DoMainMenuControls"),
                transpiler: new HarmonyMethod(typeof(Menu), nameof(Inject)));
        }
        catch (Exception ex)
        {
            h.UnpatchAll(Id);
            Log.Error("[Aetherion] Could not install Main Menu Editors. " + ex);
        }
    }

    // Only the first listing contains the main controls. Use the same button renderer
    // and positioning as the other options, leaving the web links untouched.
    private static IEnumerable<CodeInstruction> Inject(IEnumerable<CodeInstruction> instructions)
    {
        var draw = AccessTools.Method(typeof(OptionListingUtility), nameof(OptionListingUtility.DrawOptionListing));
        bool inserted = false;
        foreach (var instruction in instructions)
        {
            if (!inserted && instruction.Calls(draw))
            {
                var call = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Menu), nameof(WithEditors)));
                call.labels.AddRange(instruction.labels);
                instruction.labels.Clear();
                yield return call;
                inserted = true;
            }
            yield return instruction;
        }
        if (!inserted) throw new MissingMethodException("Main menu listing not found");
    }

    internal static List<ListableOption> WithEditors(List<ListableOption> options)
    {
        if (Current.ProgramState != ProgramState.Entry) return options;
        string label = "AEM_Editors".Translate();
        if (options.Exists(o => o.label == label)) return options;
        int pos = options.FindIndex(o => o.label == "LoadGame".Translate().ToString());
        options.Insert(pos < 0 ? Math.Min(2, options.Count) : pos + 1, new ListableOption(label, Show));
        return options;
    }

    private static void Show()
    {
        if (EditorSession.CanOpen) Find.WindowStack.Add(new EditorPicker());
    }

    internal static List<EditorKind> Available(bool biotech, bool ideology, bool android)
    {
        var kinds = new List<EditorKind>();
        if (biotech) kinds.Add(EditorKind.Xenotype);
        if (ideology) kinds.Add(EditorKind.Ideo);
        if (biotech && android) kinds.Add(EditorKind.Android);
        kinds.Add(EditorKind.Scenario);
        return kinds;
    }

    internal static List<EditorKind> AvailableNow() =>
        Available(ModsConfig.BiotechActive, ModsConfig.IdeologyActive, GeneticsEditors.AndroidAvailable);

    private sealed class EditorPicker : Window
    {
        private readonly List<EditorKind> editors = AvailableNow();
        private bool planet;
        public override Vector2 InitialSize => new(396f, 104f + 48f * editors.Count +
            (editors.Contains(EditorKind.Ideo) ? 76f : 0f));

        internal EditorPicker()
        {
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
        }

        public override void DoWindowContents(Rect rect)
        {
            using (new TextBlock(GameFont.Medium))
                Widgets.Label(new Rect(0, 0, rect.width - 30, 36), "AEM_Editors".Translate());
            float y = 44f;
            foreach (var kind in editors)
            {
                if (Widgets.ButtonText(new Rect(0, y, rect.width, 40), ("AEM_" + kind).Translate()))
                {
                    Close();
                    EditorSession.Open(kind, kind == EditorKind.Ideo && planet);
                    return;
                }
                y += 48;
            }
            if (!editors.Contains(EditorKind.Ideo)) return;
            Widgets.CheckboxLabeled(new Rect(0, y + 6, rect.width, 30), "AEM_Compat".Translate(), ref planet);
            using (new TextBlock(GameFont.Tiny))
                Widgets.Label(new Rect(0, y + 39, rect.width, 38), "AEM_CompatHint".Translate());
        }
    }
}
