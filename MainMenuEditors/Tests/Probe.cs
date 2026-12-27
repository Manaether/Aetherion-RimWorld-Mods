using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Aetherion.MainMenuEditors;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Aetherion.EditorTests;

// Only copy this assembly into a disposable game, NEVER the distributed mod.
[StaticConstructorOnStartup]
internal static class Probe
{
    static readonly Queue<Action> actions = new();
    static readonly string dir = GenFilePaths.SaveDataFolderPath;
    static int delay = 50, worlds, maps, draws, errors, step;
    static int injectedErrors;
    static bool expectTheme, checkTheme;
    static Window lastThemedPage;
    static void ThemeDrawn(Window __0)
    {
        if (EditorSession.Running) lastThemedPage = __0;
    }
    static void CheckTheme(Window page)
    {
        if (!checkTheme) return;
        Assert(page != null && (lastThemedPage == page) == expectTheme &&
            page.doWindowBackground != expectTheme,
            (expectTheme ? "LFS" : "native") + " renderer " + page?.GetType().Name);
        lastThemedPage = null;
    }
    static bool stopped, menuSeen, requestedDraw;
    static ListableOption realOption;
    static int listings;
    static void CheckMenu()
    {
        if (!requestedDraw || UnityEngine.Event.current.type != UnityEngine.EventType.Repaint) return;
        requestedDraw = false;
        // A first-run notification can cover the normal title screen. Exercise the
        // actual patched drawer off-screen without clicking or dismissing it.
        MainMenuDrawer.DoMainMenuControls(new UnityEngine.Rect(-2000, -2000, 400, 520), false);
    }
    static WindowStack Stack => Find.WindowStack;
    static void Write(string line) => File.AppendAllText(Path.Combine(dir, "probe.log"), line + "\n");
    static void Assert(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
        Write("OK " + description);
    }

    static Probe()
    {
        if (!GenCommandLine.CommandLineArgPassed("AetherionTest") ||
            !File.Exists(Path.Combine(dir, "DisposableEditorTest.marker"))) return;
        try
        {
            Write("Ready " + VersionControl.CurrentVersionString);
            var harmony = new Harmony("aetherion.editortests");
            HarmonyMethod Hook(string id) => new(typeof(Probe), id);
            expectTheme = GenCommandLine.CommandLineArgPassed("TestLfs");
            checkTheme = expectTheme || GenCommandLine.CommandLineArgPassed("TestNative");
            if (checkTheme)
            {
                var pages = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("UIRethemed.Ideology.NewGamePages")).FirstOrDefault(t => t != null);
                if (pages != null)
                    foreach (var name in new[] { "DrawChoose", "DrawConfigure" })
                        harmony.Patch(AccessTools.Method(pages, name), postfix: Hook(nameof(ThemeDrawn)));
            }
            harmony.Patch(AccessTools.Method(typeof(OptionListingUtility), "DrawOptionListing"), prefix: Hook(nameof(Listing)));
            harmony.Patch(AccessTools.Method(typeof(UIRoot_Entry), "UIRootUpdate"), postfix: Hook(nameof(Tick)));
            harmony.Patch(AccessTools.Method(typeof(UIRoot_Play), "UIRootUpdate"), postfix: Hook(nameof(CheckPlay)));
            harmony.Patch(AccessTools.Method(typeof(WorldGenerator), "GenerateWorld"), prefix: Hook(nameof(WorldCall)));
            harmony.Patch(AccessTools.Method(typeof(MapGenerator), "GenerateMap"), prefix: Hook(nameof(MapCall)));
            harmony.Patch(AccessTools.Method(typeof(Window), "InnerWindowOnGUI"), postfix: Hook(nameof(Draw)));
            harmony.Patch(AccessTools.Method(typeof(Log), "Error", new[] { typeof(string) }), prefix: Hook(nameof(Record)));
            harmony.Patch(AccessTools.Method(typeof(UIRoot_Entry), "UIRootOnGUI"), postfix: Hook(nameof(CheckMenu)));
            if (GenCommandLine.CommandLineArgPassed("TestWeatherPopup"))
            {
                actions.Enqueue(() =>
                {
                    var weather = Stack.Windows.FirstOrDefault(w => w.GetType().FullName == "WeatherReimagined.ErststartFenster");
                    if (weather != null)
                    {
                        Write("Closing test profile Weather first-start overlay");
                        weather.Close(false);
                    }
                });
            }
            actions.Enqueue(() =>
            {
                Write("Entry windows: " + string.Join(", ", Stack.Windows.Select(w => w.GetType().Name)));
                Write($"Natural listings={listings} seen={menuSeen}");
                if (GenCommandLine.CommandLineArgPassed("TestWeatherPopup"))
                    Assert(menuSeen && listings > 0, "normal title screen displayed shortcut");
                if (!menuSeen)
                {
                    Write("MainMenuDrawer patches " + string.Join(", ", Harmony.GetPatchInfo(
                        AccessTools.Method(typeof(MainMenuDrawer), "DoMainMenuControls"))?.Owners.ToArray() ?? Array.Empty<string>()));
                    requestedDraw = true;
                }
            });
            actions.Enqueue(Inspect);
            foreach (var kind in Menu.AvailableNow())
                for (int i = 0; i < 2; i++) AddCase(kind, false, i);
            if (ModsConfig.IdeologyActive)
            {
                AddCustom(false);
                AddCustom(true);
            }
            if (GenCommandLine.CommandLineArgPassed("TestFailure") && ModsConfig.IdeologyActive) AddFailure();
            if (GenCommandLine.CommandLineArgPassed("TestPlanet") && ModsConfig.IdeologyActive)
                AddCase(EditorKind.Ideo, true, 2);
            actions.Enqueue(() =>
            {
                Assert(maps == 0 && worlds == (GenCommandLine.CommandLineArgPassed("TestPlanet") && ModsConfig.IdeologyActive ? 1 : 0), "generation counters");
                var normal = new Page_SelectScenario();
                Stack.Add(normal);
                Assert(Stack.IsOpen(normal), "normal New Colony page after editors");
            });
            actions.Enqueue(() =>
            {
                Stack.WindowOfType<Page_SelectScenario>()?.Close(false);
                Write($"DONE worlds={worlds} maps={maps} errors={errors}");
                if (GenCommandLine.CommandLineArgPassed("TestPlay"))
                {
                    startingPlay = true;
                    stopped = true;
                    LongEventHandler.QueueLongEvent(() =>
                    {
                        Root_Play.SetupForQuickTestPlay();
                        PageUtility.InitGameStart();
                    }, "GeneratingMap", true, GameAndMapInitExceptionHandlers.ErrorWhileGeneratingMap);
                }
            });
        }
        catch (Exception ex) { Write("INIT FAILED " + ex); }
    }

    static void Record(string __0)
    {
        if (__0.Contains("Expected test preview failure") && __0.StartsWith("[Aetherion]"))
        {
            injectedErrors++;
            Write("Expected preview failure caught");
            return;
        }
        if (errors++ < 10) Write("ERROR " + __0);
    }
    static void WorldCall() { worlds++; Write("WorldGenerator called"); }
    static void MapCall() { maps++; Write("MapGenerator called"); }
    static void Draw(Window __instance)
    {
        if (EditorSession.Running && (__instance is Page || __instance is Dialog_CreateXenotype ||
           __instance.GetType().Name == "Window_CreateAndroidXenotype")) draws++;
    }
    static void Tick()
    {
        // A visible test window may lose focus while the harness runs.
        if (delay == 50 && !LongEventHandler.AnyEventNowOrWaiting)
        {
            UnityEngine.Application.runInBackground = true;
            Write("First frame");
        }
        if (stopped || LongEventHandler.AnyEventNowOrWaiting || --delay > 0) return;
        if (actions.Count == 0)
        {
            stopped = true;
            Root.Shutdown();
            return;
        }
        try { step++; actions.Dequeue()(); delay = 8; }
        catch (Exception ex) { Write("FAILED step " + step + " " + ex); actions.Clear(); delay = 5; }
    }

    static bool startingPlay;
    static int playFrames;
    static void CheckPlay()
    {
        if (!startingPlay || LongEventHandler.AnyEventNowOrWaiting || ++playFrames < 15) return;
        startingPlay = false;
        Write($"PLAY state={Current.ProgramState} newMaps={maps} worlds={worlds} session={EditorSession.Running} errors={errors} colonists={Find.CurrentMap?.mapPawns.FreeColonistsSpawnedCount}");
        Root.Shutdown();
    }

    private sealed class BrokenPreview : Window
    {
        public override void DoWindowContents(UnityEngine.Rect rect) =>
            throw new InvalidOperationException("Expected test preview failure");
    }

    static void AddFailure()
    {
        var oldSelection = IdeoUIUtility.selected;
        actions.Enqueue(() =>
        {
            EditorSession.Open(EditorKind.Ideo);
            Assert(EditorSession.Running && Current.Game?.World != null, "context before injected failure");
            Stack.Add(new BrokenPreview());
        });
        actions.Enqueue(() =>
        {
            Assert(!EditorSession.Running && Current.Game == null && Current.CreatingWorld == null &&
                Current.ProgramState == ProgramState.Entry && IdeoUIUtility.selected == oldSelection &&
                Stack.WindowOfType<BrokenPreview>() == null && Stack.WindowOfType<Page_ChooseIdeoPreset>() == null &&
                Stack.WindowOfType<Dialog_MessageBox>() != null && injectedErrors == 1, "failed preview cleaned up");
            Stack.WindowOfType<Dialog_MessageBox>().Close(false);
        });
    }

    static void AddCustom(bool fluid)
    {
        actions.Enqueue(() => EditorSession.Open(EditorKind.Ideo));
        actions.Enqueue(() =>
        {
            var p = Stack.WindowOfType<Page_ChooseIdeoPreset>();
            CheckTheme(p);
            AccessTools.Method(typeof(Page_ChooseIdeoPreset), "DoCustomize").Invoke(p, new object[] { fluid });
            if (!fluid) Stack.WindowOfType<Page_ConfigureIdeo>().SelectOrMakeNewIdeo();
        });
        actions.Enqueue(() =>
        {
            Assert(Stack.WindowOfType<Dialog_ChooseMemes>() != null, "custom meme chooser");
            Stack.WindowOfType<Dialog_ChooseMemes>().Close(false);
            var config = Stack.WindowOfType<Page_ConfigureIdeo>();
            Assert((config is Page_ConfigureFluidIdeo) == fluid && IdeologyEditor.IsEditorPage(config),
                fluid ? "fluid page" : "fixed page");
            CheckTheme(config);
            AccessTools.Method(typeof(Page), "DoBack").Invoke(config, null);
        });
        actions.Enqueue(() =>
        {
            var page = Stack.WindowOfType<Page_ChooseIdeoPreset>();
            Assert(page != null && page.next?.prev == page, "Back restored preset navigation");
            CheckTheme(page);
            AccessTools.Method(typeof(Page), "DoBack").Invoke(page, null);
        });
        actions.Enqueue(() => Assert(!EditorSession.Running && Current.Game == null && Current.CreatingWorld == null, "custom cleanup"));
    }

    static void Listing(List<ListableOption> __1)
    {
        if (Current.ProgramState != ProgramState.Entry) return;
        listings++;
        var option = __1.FirstOrDefault(o => o.label == "AEM_Editors".Translate().ToString());
        if (option == null)
        {
            if (listings <= 2) Write("Other list: " + string.Join(" | ", __1.Select(o => o.label)));
            return;
        }
        realOption = option;
        menuSeen = true;
    }

    static void Inspect()
    {
        Write("Menu rendered with Editors: " + menuSeen + " active mods: " + LoadedModManager.RunningMods.Count());
        Write($"DLC biotech={ModsConfig.BiotechActive} ideo={ModsConfig.IdeologyActive} android={GeneticsEditors.AndroidAvailable}");
        Assert(Menu.Available(false, false, true).SequenceEqual(new[] { EditorKind.Scenario }), "base game filtering");
        Assert(Menu.Available(true, false, false).Count == 2 && Menu.Available(false, true, false).Count == 2, "optional filtering");
        Assert(Menu.AvailableNow().Count == (GenCommandLine.CommandLineArgPassed("TestBase") ? 1 : 4), "live editor count");
        var options = Menu.WithEditors(new List<ListableOption>());
        Assert(Menu.WithEditors(options).Count == 1, "unique entry");
        Assert(menuSeen && realOption != null, "title menu contains shortcut");
        realOption.action();
        Assert(Stack.Windows.Any(w => w.GetType().Name == "EditorPicker"), "menu opens picker");
    }

    static void AddCase(EditorKind kind, bool planet, int idx)
    {
        string key = "AetherionProbe" + kind + idx;
        int before = 0;
        GeneDef[] expected = null;
        actions.Enqueue(() =>
        {
            foreach (var w in Stack.Windows.Where(w => w.GetType().Name == "EditorPicker").ToArray()) w.Close(false);
            draws = 0;
            before = worlds;
            var watch = Stopwatch.StartNew();
            EditorSession.Open(kind, planet);
            Write(planet ? $"QUEUED {key} planet" : $"OPEN {key} {watch.Elapsed.TotalMilliseconds:F2}ms planet={planet}");
        });
        actions.Enqueue(() =>
        {
            Assert(EditorSession.Running && draws > 0, key + " native UI rendered " + draws);
            Assert(maps == 0 && worlds == before + (planet ? 1 : 0), key + " generation count");
            if (kind == EditorKind.Scenario)
            {
                var page = Stack.WindowOfType<Page_ScenarioEditor>();
                Assert(!(bool)AccessTools.Method(page.GetType(), "CanDoNext").Invoke(page, null), "Next disabled");
                var path = GenFilePaths.AbsPathForScenario(key);
                page.EditingScenario.name = key;
                GameDataSaveLoader.SaveScenario(page.EditingScenario, path);
                Assert(GameDataSaveLoader.TryLoadScenario(path, ScenarioCategory.CustomLocal, out var copy) && copy?.name == key, key + " edited .rsc");
            }
            else if (kind == EditorKind.Ideo)
            {
                var p = Stack.WindowOfType<Page_ChooseIdeoPreset>();
                CheckTheme(p);
                var def = GenCommandLine.CommandLineArgPassed("TestExtended")
                    ? DefDatabase<IdeoPresetDef>.GetNamed(idx == 0 ? "VME_Astrological_Corruptors" : "VME_Human_Hive")
                    : DefDatabase<IdeoPresetDef>.AllDefsListForReading.First(x => x.memes.Any(m => m.category == MemeCategory.Normal));
                Write("PRESET " + def.defName);
                AccessTools.Field(typeof(Page_ChooseIdeoPreset), "selectedIdeo").SetValue(p, def);
                AccessTools.Method(typeof(Page_ChooseIdeoPreset), "DoPreset").Invoke(p, null);
                draws = 0;
            }
            else
            {
                var w = Stack.Windows.First(x => x is Dialog_CreateXenotype || x.GetType().Name == "Window_CreateAndroidXenotype");
                Assert((string)AccessTools.PropertyGetter(w.GetType(), "AcceptButtonLabel").Invoke(w, null) == "Save".Translate().CapitalizeFirst().ToString(), "save-only label");
                var selected = (List<GeneDef>)AccessTools.Field(w.GetType(), "selectedGenes").GetValue(w);
                if (kind == EditorKind.Xenotype)
                    selected.Add(DefDatabase<GeneDef>.GetNamed("DarkVision"));
                expected = selected.ToArray();
                AccessTools.Field(w.GetType(), "xenotypeName").SetValue(w, key);
                Assert((int)AccessTools.Field(w.GetType(), "generationRequestIndex").GetValue(w) == -1, "no starting pawn");
                AccessTools.Method(w.GetType(), "AcceptInner").Invoke(w, null);
            }
        });
        if (kind is EditorKind.Xenotype or EditorKind.Android) actions.Enqueue(() =>
        {
            CustomXenotype copy;
            if (kind == EditorKind.Xenotype)
            {
                Assert(GameDataSaveLoader.TryLoadXenotype(GenFilePaths.AbsFilePathForXenotype(key), out copy), key + " native .xtp");
            }
            else
            {
                var t = AccessTools.TypeByName("VREAndroids.AndroidProjectUtils");
                var path = AccessTools.Method(t, "AbsFilePathForAndroidProject").Invoke(null, new object[] { key });
                object[] args = { path, null };
                Assert((bool)AccessTools.Method(t, "TryLoadAndroidProject").Invoke(null, args), key + " native Android .xtp");
                copy = (CustomXenotype)args[1];
            }
            Assert(copy.name == key && copy.genes.SequenceEqual(expected), key + " name and genes");
        });
        if (kind == EditorKind.Ideo) actions.Enqueue(() =>
        {
            var config = Stack.WindowOfType<Page_ConfigureIdeo>();
            Assert(draws > 0 && config?.ideo != null && IdeologyEditor.IsEditorPage(config), "configured preset drawn");
            CheckTheme(config);
            Assert(!(bool)AccessTools.Method(config.GetType(), "CanDoNext").Invoke(config, null), "colony navigation blocked");
            var path = GenFilePaths.AbsPathForIdeo(key);
            GameDataSaveLoader.SaveIdeo(config.ideo, path);
            Assert(GameDataSaveLoader.TryLoadIdeo(path, out var copy) && copy != null, key + " .rid");
            IdeoUIUtility.MakeLoadedIdeoPrimary(IdeoGenerator.InitLoadedIdeo(copy));
        });
        actions.Enqueue(() =>
        {
            foreach (var w in Stack.Windows.Where(x => x is Page || x is Dialog_CreateXenotype || x.GetType().Name == "Window_CreateAndroidXenotype").ToArray())
                w.Close(false);
        });
        actions.Enqueue(() => Assert(!EditorSession.Running && Current.Game == null && Current.CreatingWorld == null &&
            Current.ProgramState == ProgramState.Entry && maps == 0 && worlds == before + (planet ? 1 : 0), key + " clean title screen"));
    }
}
