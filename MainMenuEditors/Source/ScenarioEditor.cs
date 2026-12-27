using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.Steam;

namespace Aetherion.MainMenuEditors;

internal static class ScenarioEditor
{
    internal static Window Create(EditorSession session)
    {
        FieldInfo generatingScenario = AccessTools.Field(typeof(ScenarioMaker), "scen")
            ?? throw new MissingFieldException(typeof(ScenarioMaker).FullName, "scen");
        Scenario previousScenario = ScenarioMaker.GeneratingScenario;
        session.OnClose(() => generatingScenario.SetValue(null, previousScenario));
        generatingScenario.SetValue(null, null);

        // Find.Scenario can use the editor itself, even for editable planet layers.
        // Clear any game left by a canceled colony setup. The session restores it.
        Current.Game = null;
        return new MenuScenarioPage();
    }

    internal static void Install(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(Page), "DoBottomButtons"),
            prefix: new HarmonyMethod(typeof(ScenarioEditor), nameof(HideNextButton)));
        harmony.Patch(
            AccessTools.Method(typeof(Page_ScenarioEditor), "DoConfigControls"),
            transpiler: new HarmonyMethod(typeof(ScenarioEditor), nameof(SuppressWorkshopButton)));
    }

    private static void HideNextButton(Page __instance, ref bool showNext)
    {
        if (__instance is MenuScenarioPage || IdeologyEditor.IsEditorPage(__instance))
        {
            showNext = false;
        }
    }

    private static IEnumerable<CodeInstruction> SuppressWorkshopButton(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo steamInitialized = AccessTools.PropertyGetter(typeof(SteamManager), nameof(SteamManager.Initialized));
        MethodInfo workshopAvailable = AccessTools.Method(typeof(ScenarioEditor), nameof(WorkshopAvailable));
        bool replaced = false;
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.Calls(steamInitialized))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_0)
                {
                    labels = instruction.labels,
                    blocks = instruction.blocks
                };
                yield return new CodeInstruction(OpCodes.Call, workshopAvailable);
                replaced = true;
            }
            else
            {
                yield return instruction;
            }
        }

        if (!replaced)
        {
            throw new InvalidOperationException("The scenario editor Workshop control could not be located.");
        }
    }

    private static bool WorkshopAvailable(Page_ScenarioEditor page)
    {
        return !(page is MenuScenarioPage) && SteamManager.Initialized;
    }

    private sealed class MenuScenarioPage : Page_ScenarioEditor
    {
        // A random scenario is independent of cached Def and Workshop scenario objects.
        internal MenuScenarioPage() : base(null)
        {
        }

        protected override bool CanDoNext()
        {
            // The base implementation begins colony configuration itself.
            return false;
        }
    }
}
