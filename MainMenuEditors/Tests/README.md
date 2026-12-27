# Verification on RimWorld 1.7.5041 rev1065

The tests use a second installation directory, a separate `-savedatafolder`, fresh preferences, the real RimWorld UI and the Harmony assemblies from Workshop item 2009463077. The probe opens actual windows from the entry screen, waits for GUI frames, calls native methods, and compares reloaded presets. It does not simulate mouse input, compare screenshots or validate every field of every mod.

## 0.1.1 · LFS Ideology

On a disposable 1.7.5041 installation with UI Rethemed Ideology 1.6.0, Core, all DLC, VEF, VRE Android, Alpha Memes and Vanilla Ideology Expanded, the test observed the LFS drawing methods on both preset visits and both configuration pages. Both modded presets saved and reloaded. Fixed and fluid custom pages used LFS, opened their meme picker and returned to the themed preset page with Back. The shortcut blocked colony progression. Disabling the LFS window theme or removing LFS restored native rendering. The default runs generated zero worlds and maps, with no errors recorded by the probe.

Use `-TestLfs` for a themed profile or `-TestNative` for the native fallback. Both options check which renderer ran on the actual page instance. The probe allows its disposable window to keep updating in the background. A startup message covered the title menu on these profiles, so the test used the real off-screen drawer fallback. These checks cover drawing and navigation, not a visual comparison of every control or a new full-modpack run.

## Earlier 0.1.0 results

- **Core + Harmony only.** Only Scenario appeared. Two native windows rendered, saved and read back a local scenario, and returned to the title. No world or map calls.
- **All DLC, VEF and VRE Android.** All four windows rendered twice. The gene dialogs used index −1 and the native accept implementation. The saved names and genes matched on reload. The scenario and ideoligion cases used their native serialization methods. The custom meme chooser opened and closed. The separate 5% compatibility case generated exactly one planet, zero maps. Afterward the normal scenario selection opened and a disposable developer quick start reached the Playing state with three colonists and one map.
- **Extended.** Added Alpha Memes, Vanilla Ideology Expanded – Memes and Structures, Geological Landforms, UI Rethemed Core and UI Rethemed Ideology. The two preset paths used `VME_Astrological_Corruptors` and `VME_Human_Hive`. The first file included Alpha Memes and Vanilla Expanded definitions such as `AM_BiologicalCorruptors` and `VME_Mood_DictatedByStars`. The editors, including custom meme selection, completed with zero world and map calls.
- **Full list.** A disposable copy loaded all 199 active mods plus this prototype, including ColonyTogether. Two opens of each editor and the extra custom meme flow completed with zero world and map calls and no errors recorded by the probe. The first run coincided with Weather Reimagined preparing its textures. Its window covered the menu, so that run used the menu action directly. A second run identified the blocking window as WeatherReimagined.ErststartFenster. A third run closed only that overlay in the disposable profile. The normal title listing then showed Editors, the probe invoked the action attached to the live entry, and the full set of checks passed again. The release leaves the weather window alone.
- **Failure injection.** On an all-DLC profile the probe took the action from the real title listing and opened the picker. A deliberately broken preview threw while the ideoligion window was active. The temporary game, windows and selection were released, the error dialog appeared and the normal New Colony page still opened.

### Timings

Milliseconds measured on the test PC from calling the shortcut through adding the native window and finishing `PostOpen`. These numbers exclude game startup, time to the next rendered frame, later user interaction and disk writes. Each pair is the first open / second open in one process. Editor windows also had to render in subsequent frames. Sample size is small.

| Test profile | Xenotype | Ideoligion | Android | Scenario |
| --- | ---: | ---: | ---: | ---: |
| Core + Harmony | — | — | — | 15.59 / 0.70 |
| All DLC + VRE Android | 4.23 / 0.26 | 68.61 / 20.40 | 2.83 / 0.67 | 7.44 / 0.82 |
| Extended | 4.40 / 0.54 | 71.67 / 31.97 | 2.96 / 0.68 | 6.00 / 0.89 |
| Full list, first run | 13.80 / 0.36 | 256.81 / 106.39 | 5.36 / 0.98 | 21.30 / 3.66 |
| Full list, repeated with overlay | 17.44 / 0.34 | 268.52 / 129.84 | 6.08 / 1.12 | 22.22 / 2.99 |
| Full list, normal menu | 9.30 / 0.38 | 404.13 / 136.96 | 6.08 / 2.31 | 21.04 / 6.06 |

The optional queued planet operation took **572 ms** inside the long event in the all-DLC quick-start run. The two default preset opens avoided two planet generations relative to invoking that operation for every opening. The compatibility generator uses RimWorld's regular world-generation code and may take much longer elsewhere.

### Limits

Native ideoligion loading sometimes reported that it added a missing ritual seat. The engine reported persistent allocations at shutdown on the planet and quick-start runs. No leak-free guarantee is inferred from returning to the menu. A dedicated third-party pawn-preview mod was unavailable in the test list. No multiplayer session, production save or external publication was exercised. The test profile uses fresh settings, so previous settings and personal presets may expose other behavior.

## Manual acceptance procedure

1. Close the game and server. Make an isolated copy of the game with a separate local Mods directory. Start that copy with a fresh `-savedatafolder=<absolute path>`. Verify the log shows the chosen folder before testing. Enable only Harmony, Core and the release add-on for the first pass.
2. On the title screen verify a single **Editors** button. Confirm only Scenario appears. Open it, enable editing, change the name and a rule, save as a new name, reopen and load it, then use Back or Escape. Enter must never send this page to the storyteller. Start a normal New Colony flow and confirm its navigation still works.
3. Enable Biotech and Ideology, with VRE Android absent. Test Save, cancel and Load for a xenotype with distinctive genes. Check the custom gene list in ordinary character creation. Repeat with VEF and VRE Android installed and verify project and xenotype files stay separate.
4. Choose a preset, exercise custom fixed and fluid paths, change a meme or precept, use the native save control, then reload the file in another ordinary colony setup. Repeat with modded memes, UI themes, portraits and large world-generation mods. Check for title-screen errors and unwanted sounds after closing, including when a preview fails.
5. Check the compatibility box only for the explicit planet test. Reopen the picker to verify it resets. Compare the log timestamps with the default path. Cancel, open another editor, then start a disposable colony or load a disposable save. Confirm no editor buttons appear in the in-game menu.
6. Repeat in French and English and at the UI scale used for play. Inspect the label, clipping, focus and keyboard navigation. Restore only the test profile between runs.

## Reproduce the automated probe

1. Build both projects as described in the [project README](../README.md). Copy the runtime folders to the **test installation only** and add `Tests/bin/Release/Aetherion.EditorTests.dll` next to the runtime DLL **in that copy only**.
2. Configure a new disposable profile as above. Put an empty file named `DisposableEditorTest.marker` at its root. The test DLL requires both that marker and the `-AetherionTest` command line flag. It writes files with names beginning `AetherionProbe` and shuts down the test instance. Do not mix it with personal files.
3. Run the test copy from its installation directory, keeping the window visible. For a profile with all DLC, VEF and VRE Android, run the following command using a fresh absolute path.

```powershell
.\RimWorld.exe "-savedatafolder=D:\RimWorldLab\Profile" -AetherionTest -TestPlanet -TestPlay
```

4. Use `-TestBase` alone alongside `-AetherionTest` for Core + Harmony. Use `-TestExtended` for the two named modded presets. On a disposable copy with Weather Reimagined, `-TestWeatherPopup` closes the initial weather overlay and requires the normal listing to show the option. Add `-TestFailure` on an Ideology profile for an intentional rendering exception. `-TestPlanet` adds one opt-in planet run. `-TestPlay` starts an actual disposable quick-test colony after checking editor counters.
5. Read `probe.log` in the disposable profile. Check the initial windows and the `Natural listings` line. When a startup notification covers the menu, the probe can render the actual menu drawer off-screen to test the action independently. This fallback does not verify its on-screen visibility. Check every expected case, the final `DONE` counts, absence of `FAILED`, and the optional `PLAY` record. Inspect the game log separately for earlier startup errors and third-party warnings. A count of zero in the probe covers only logged errors observed while it was attached.
