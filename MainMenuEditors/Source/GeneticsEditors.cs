using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Aetherion.MainMenuEditors
{
    internal static class GeneticsEditors
    {
        private const string AndroidPackageId = "vanillaracesexpanded.android";
        private static readonly Type[] EditorParameters = { typeof(int), typeof(Action) };
        private static readonly Type[] SaveParameters = { typeof(CustomXenotype), typeof(string) };
        private static ConstructorInfo androidConstructor;
        private static Window menuAndroidWindow;

        internal static bool AndroidAvailable => ModsConfig.BiotechActive && androidConstructor != null;

        internal static void Install(Harmony harmony)
        {
            var cachePostfix = new HarmonyMethod(typeof(GeneticsEditors), nameof(AfterPresetSave));
            harmony.Patch(
                AccessTools.DeclaredMethod(typeof(GameDataSaveLoader), nameof(GameDataSaveLoader.SaveXenotype), SaveParameters),
                postfix: cachePostfix);

            ModContentPack mod = LoadedModManager.RunningMods.FirstOrDefault(pack =>
                string.Equals(pack.PackageIdPlayerFacing, AndroidPackageId, StringComparison.OrdinalIgnoreCase));
            if (mod == null)
                return;

            try
            {
                Assembly assembly = mod.assemblies.loadedAssemblies.FirstOrDefault(candidate =>
                    string.Equals(candidate.GetName().Name, "VREAndroids", StringComparison.OrdinalIgnoreCase));
                Type editorType = assembly?.GetType("VREAndroids.Window_CreateAndroidXenotype");
                Type projectUtils = assembly?.GetType("VREAndroids.AndroidProjectUtils");
                ConstructorInfo constructor = editorType?.GetConstructor(EditorParameters);
                MethodInfo save = projectUtils?.GetMethod(
                    "SaveAndroidProject", BindingFlags.Public | BindingFlags.Static, null, SaveParameters, null);
                MethodInfo label = editorType?.GetProperty(
                    "AcceptButtonLabel", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    ?.GetGetMethod(nonPublic: true);

                if (constructor == null || editorType.IsAbstract || !typeof(Window).IsAssignableFrom(editorType)
                    || save?.ReturnType != typeof(void) || label?.ReturnType != typeof(string))
                {
                    Log.Warning("[Main Menu Editors] VRE Android is active, but its editor API is unsupported. The shortcut is hidden.");
                    return;
                }

                harmony.Patch(label, postfix: new HarmonyMethod(typeof(GeneticsEditors), nameof(AfterAndroidLabel)));
                harmony.Patch(save, postfix: cachePostfix);
                androidConstructor = constructor;
            }
            catch (Exception exception)
            {
                Log.Warning("[Main Menu Editors] Could not initialize the optional VRE Android editor. " + exception);
            }
        }

        internal static Window Xenotype(EditorSession session)
        {
            return new MenuXenotypeDialog();
        }

        internal static Window Android(EditorSession session)
        {
            if (!AndroidAvailable)
                throw new InvalidOperationException("The VRE Android editor is unavailable.");

            // VRE skips all starting-pawn changes for a negative request index.
            Window window = (Window)androidConstructor.Invoke(new object[] { -1, null });
            session.OnClose(() => menuAndroidWindow = null);
            menuAndroidWindow = window;
            return window;
        }

        private static void AfterPresetSave()
        {
            // The native save runs in a queued long event after the dialog's callback and close.
            // VRE Android adds its projects to this same cache.
            if (Current.ProgramState == ProgramState.Entry)
                CharacterCardUtility.cachedCustomXenotypes = null;
        }

        private static void AfterAndroidLabel(Window __instance, ref string __result)
        {
            if (ReferenceEquals(__instance, menuAndroidWindow))
                __result = "Save".Translate().CapitalizeFirst();
        }

        private sealed class MenuXenotypeDialog : Dialog_CreateXenotype
        {
            internal MenuXenotypeDialog() : base(-1, null)
            {
            }

            protected override string AcceptButtonLabel => "Save".Translate().CapitalizeFirst();
        }
    }
}
