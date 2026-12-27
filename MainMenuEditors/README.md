# [Aetherion] Main Menu Editors

[Guide en français](LISEZ-MOI.md)

Standalone prototype **0.1.1** for **RimWorld 1.7.5041 rev1065** and **Harmony**. Open **Editors** from the title screen (**Éditeurs** in French). The picker uses RimWorld buttons and the existing menu listing. There is no ColonyTogether dependency, multiplayer action or in-game menu shortcut.

| Shortcut | Required content | Native output under the current RimWorld data folder |
| --- | --- | --- |
| Xenotype Editor | Biotech | `Xenotypes/*.xtp` |
| Ideoligion Editor | Ideology | `Ideos/*.rid` |
| Android Editor | Biotech and Vanilla Races Expanded – Android, with its own dependencies | `AndroidProjects/*.xtp` |
| Scenario Editor | Core | `Scenarios/*.rsc` |

## Install

1. Close RimWorld. Extract the release archive into the game's local `Mods` folder. Check that the path ends in `Mods/MainMenuEditors/About/About.xml`. For a source checkout, copy only `About`, `Assemblies` and `Languages` into that folder.
2. Enable Harmony and the add-on. Place the add-on after Core, active DLC and VRE Android if installed. Keep the original mods. The Android assembly is discovered and checked at runtime.
3. Return to the title screen and choose **Editors**. Missing dependencies hide their entries. Check the log for an unsupported Android API if that entry is missing despite VRE being active.

## Using the editors

- **Xenotypes and androids.** Pick genes or components and use **Save**. Both native dialogs use starting pawn index `-1`. The add-on invalidates the custom xenotype cache after the native write. Use the corresponding native load action to reopen it. Android projects and ordinary xenotypes have separate directories.
- **Scenarios.** The native page starts on an independent randomized scenario. Use **Load** to edit an existing scenario, enable editing, save under a fresh name, then use **Back**. This shortcut hides the continuation and Workshop publishing controls. The normal New Colony flow is unchanged.
- **Ideoligions.** Choose a preset, load an existing file or start a custom ideoligion. Use the native save control before going back. Back on the configuration page returns to presets. Back from presets returns to the title screen. An extension that draws a separate footer may still show Next. It cannot proceed into colony creation through this shortcut.
- Save dialogs write to the current profile. Choose unique names to avoid overwriting existing creations. A future game needs the DLC and mod definitions used by the creation. Saving an ordinary custom xenotype does not automatically replace a named `XenotypeDef` referenced by an older scenario.

## Optional LFS Ideology theme

With [LFS] UI Rethemed – Core and Ideology installed, place this add-on after UI Rethemed – Ideology. Enable both **Themed ideoligion windows** and **Themed when starting a game** in the LFS settings. The preset picker and the editor then use the same theme as New Colony. The **Editors** shortcut list keeps its own layout.

The optional integration registers the two shortcut page types with LFS when the corresponding native pages are supported. It leaves the global theme settings and other windows alone. If LFS is absent or disabled, the native editor remains available. The integration uses internal LFS APIs and may require review after an LFS update.

## What gets generated

The xenotype, Android and scenario paths open native windows with no temporary game. Ideology uses a temporary game, a copy of the scenario with starting-pawn generation removed, a storyteller, a player faction, an empty world grid and the managers needed by the editor. It skips simulation updates on the temporary objects. No planet tiles or playable map are requested in this mode.

If a mod needs real planet tiles, check **Ideoligion compatibility mode** in the picker before opening that editor. Only this action generates a temporary world at 5% coverage and minimum population. It can take substantially longer with world-generation mods. The checkbox starts off each time. The add-on never retries generation automatically.

On close, the session disposes the temporary world, restores the prior game and entry state, releases temporary selection and audio references and clears relevant caches. Opening and drawing failures are logged with the editor name. The session returns to the title screen on the next entry update. Third-party mods can run their own components, caches, previews and deferred actions. Other exact-type theme patches may leave a native page unthemed. A mod that replaces the main menu listing entirely may hide the shortcut.

## Testing

See [verification and reproduction steps](Tests/README.md) for measurements and test scope. The test DLL is excluded from the release. Test new mod combinations on a disposable profile first.

## Build

Use the .NET 10 SDK. `RW_GAME` points to the directory containing `Assembly-CSharp.dll` and `UnityStubs.dll`. `RW_WS` points to the Workshop directory for app 294100. The build defaults to the standard Windows Steam library. For a different Harmony location, pass `-p:HarmonyDll=...`.

```powershell
dotnet build Source/MainMenuEditors.csproj -c Release
dotnet build Tests/EditorTests.csproj -c Release
```

The runtime assembly is `Assemblies/Aetherion.MainMenuEditors.dll`. The game, Harmony, VRE Android and their assets are not bundled. Source, tests and documentation were developed with AI assistance.
