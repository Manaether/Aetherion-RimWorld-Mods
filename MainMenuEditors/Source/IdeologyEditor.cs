using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Sound;

namespace Aetherion.MainMenuEditors;

internal static class IdeologyEditor
{
    internal static Window Create(EditorSession session)
    {
        Game game = PrepareGame(session);

        // Entry still calls World.UI and checks renderer.wantedMode on every frame.
        // Leave the grid empty and avoid ConstructComponents: it instantiates every
        // mod's WorldComponent and is not sufficient to make a real planet.
        var world = new World();
        game.World = world;
        world.grid = new WorldGrid();
        world.renderer = new WorldRenderer { wantedMode = WorldRenderMode.None };
        world.UI = new WorldInterface();
        world.factionManager = new FactionManager();
        world.ideoManager = new IdeoManager();
        world.worldPawns = new WorldPawns();
        world.worldObjects = new WorldObjectsHolder();
        world.gameConditionManager = new GameConditionManager(world);
        world.storyState = new StoryState(world);
        world.ticksAbsCache = new ConfiguredTicksAbsAtGameStartCache();

        // FactionGenerator.NewGeneratedFaction normally reads WorldGrid.Surface.
        // The preset page supplies the first ideoligion itself in PostOpen.
        var part = game.Scenario.AllParts.OfType<ScenPart_PlayerFaction>().Single();
        var factionDef = (FactionDef)RequiredField(typeof(ScenPart_PlayerFaction), "factionDef").GetValue(part);
        if (factionDef == null || !factionDef.isPlayer || !factionDef.humanlikeFaction)
            throw new InvalidOperationException("The scenario requires a humanlike player faction.");

        var player = new Faction
        {
            def = factionDef,
            loadID = Find.UniqueIDsManager.GetNextFactionID(),
            colorFromSpectrum = 0.5f
        };
        player.ideos = new FactionIdeosTracker(player);
        game.InitData.playerFaction = player;
        world.factionManager.Add(player);
        return new Presets();
    }

    // Only the explicit compatibility action may enter this path.
    internal static Window CreateWithPlanet(EditorSession session)
    {
        Game game = PrepareGame(session);
        var sounds = Find.SoundRoot.sustainerManager;
        if (!sounds.SustainerExists(SoundDefOf.Ambient_Space))
        {
            // World.FinalizeInit starts this loop even with the planet view hidden.
            session.OnClose(() => sounds.AllSustainers.FirstOrDefault(
                s => s.def == SoundDefOf.Ambient_Space && !s.Ended)?.End());
        }

        try
        {
            game.World = WorldGenerator.GenerateWorld(0.05f, GenText.RandomSeedString(),
                OverallRainfall.Normal, OverallTemperature.Normal, OverallPopulation.AlmostNone,
                LandmarkDensity.Normal);
        }
        catch (Exception) when (Current.CreatingWorld is World partial)
        {
            // The filter captures the unfinished grid before the generator's
            // finally clears CreatingWorld. Let the session dispose it as usual.
            game.World = partial;
            throw;
        }
        game.World.renderer.wantedMode = WorldRenderMode.None;
        return new Presets();
    }

    private static Game PrepareGame(EditorSession session)
    {
        if (!ModsConfig.IdeologyActive)
            throw new InvalidOperationException("Ideology is not active.");

        RegisterThemedPages();
        PreserveEditorState(session);
        Game game = session.NewGame();
        game.InitData.startedFromEntry = true;
        game.Scenario = ScenarioDefOf.Crashlanded.scenario.CopyForEditing();

        // The player's faction and surface are separate fields. Keep additional
        // layers for Odyssey, but never run the scenario's starting-pawn generator
        // when vanilla calls Scenario.PostIdeoChosen on load or preset selection.
        var parts = (List<ScenPart>)RequiredField(typeof(Scenario), "parts").GetValue(game.Scenario);
        parts.RemoveAll(part => !(part is ScenPart_PlanetLayer));
        game.storyteller = new Storyteller(StorytellerDefOf.Cassandra, DifficultyDefOf.Rough);
        return game;
    }

    private static bool checkedTheme;

    // LFS only recognizes exact window types. Register these two private subclasses
    // after mod startup, before Window.PreOpen and InitialSize run. LFS retains
    // control of its settings, animations and fallback if drawing fails.
    private static void RegisterThemedPages()
    {
        if (checkedTheme) return;
        checkedTheme = true;
        var pack = LoadedModManager.RunningMods.FirstOrDefault(m =>
            string.Equals(m.PackageIdPlayerFacing, "LazyFridayStudio.UIRethemed.Ideology",
                StringComparison.OrdinalIgnoreCase));
        if (pack == null) return;

        try
        {
            var windows = pack.assemblies.loadedAssemblies
                .Select(a => a.GetType("UIRethemed.Ideology.IdeoWindows")).FirstOrDefault(t => t != null);
            var registered = windows?.GetField("types", BindingFlags.Static | BindingFlags.NonPublic)
                ?.GetValue(null) as HashSet<Type>;
            var add = windows?.GetMethod("Add", BindingFlags.Public | BindingFlags.Static,
                null, new[] { typeof(Type) }, null);
            if (registered == null || add == null || add.ReturnType != typeof(void))
            {
                Log.Warning("[Aetherion] LFS Ideology window registration unavailable. Using native pages.");
                return;
            }

            // Do not enable a page that LFS skipped on this game version.
            if (registered.Contains(typeof(Page_ChooseIdeoPreset)))
                add.Invoke(null, new object[] { typeof(Presets) });
            if (registered.Contains(typeof(Page_ConfigureIdeo)))
                add.Invoke(null, new object[] { typeof(EditPreset) });
        }
        catch (Exception ex)
        {
            Log.Warning("[Aetherion] Optional LFS Ideology theme unavailable: " + ex.GetBaseException().Message);
        }
    }

    private static void PreserveEditorState(EditorSession session)
    {
        var selection = IdeoUIUtility.selected;
        bool editMode = IdeoUIUtility.devEditMode;
        session.OnClose(() =>
        {
            IdeoUIUtility.SetSelected(selection);
            IdeoUIUtility.devEditMode = editMode;
        });
        IdeoUIUtility.UnselectCurrent();
        IdeoUIUtility.devEditMode = false;

        // Native UI scratch fields can keep a faction or sound preview alive after
        // its page closes. Isolate them, then restore the original references.
        foreach (string name in new[] { "showAll", "tmpFactions", "tmpPrecepts",
                     "fluidIdeoRituals", "currentRitualAmbiencePreviewIdeo", "currentRitualAmbiencePreview" })
        {
            FieldInfo field = RequiredField(typeof(IdeoUIUtility), name);
            object previous = field.GetValue(null);
            session.OnClose(() =>
            {
                var preview = field.GetValue(null) as Sustainer;
                field.SetValue(null, previous);
                if (preview != null && preview != previous && !preview.Ended)
                    preview.End();
            });
            field.SetValue(null, field.FieldType.IsGenericType ? Activator.CreateInstance(field.FieldType) : null);
        }
    }

    private static FieldInfo RequiredField(Type type, string name) =>
        AccessTools.Field(type, name) ?? throw new MissingFieldException(type.FullName, name);

    internal static void Install(Harmony harmony)
    {
        if (!ModsConfig.IdeologyActive) return;
        // Some themed footers invoke CanDoNext directly on fixed or fluid pages.
        harmony.Patch(AccessTools.Method(typeof(Page_ConfigureIdeo), "CanDoNext"),
            prefix: new HarmonyMethod(typeof(IdeologyEditor), nameof(AllowColonyNavigation)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(IdeoUIUtility), nameof(IdeoUIUtility.PlayerPrimaryIdeoNotShared)),
            postfix: new HarmonyMethod(typeof(IdeologyEditor), nameof(RequireReplacement)));
    }

    private static bool AllowColonyNavigation(Page_ConfigureIdeo __instance) => !IsEditorPage(__instance);

    private static void RequireReplacement(ref bool __result)
    {
        // Vanilla's DeleteCustom selects the first other visible ideoligion.
        // Without NPCs there may be none. Keep Create/Load available instead.
        if (!__result || !EditorSession.Running) return;
        var page = Find.WindowStack.WindowOfType<Page_ConfigureIdeo>();
        if (IsEditorPage(page) && !(page is Page_ConfigureFluidIdeo))
            __result = Find.IdeoManager.IdeosListForReading.Any(i => !i.hidden && i != Faction.OfPlayer.ideos.PrimaryIdeo);
    }

    internal static bool IsEditorPage(Page page) =>
        page is Page_ConfigureIdeo && page.prev is Presets;

    private sealed class Presets : Page_ChooseIdeoPreset
    {
        public override void PreOpen()
        {
            // Vanilla replaces next.prev when inserting its fixed/fluid page.
            // Back must reset that link before another preset can be chosen.
            next = new EditPreset { prev = this };
            base.PreOpen();
        }
    }

    private sealed class EditPreset : Page_ConfigureIdeo
    {
        public override void PostOpen()
        {
            if (prev is Page_ConfigureIdeo)
            {
                // A custom editor was already inserted. End here even if a mod
                // triggers Next, with no route to the colonist selection page.
                Close(false);
                return;
            }

            // Vanilla's load and preset actions only assign the faction's ideo.
            // Select it explicitly so the native configuration page can edit it.
            if (Find.IdeoManager.classicMode)
            {
                // Classic is a colony mode without memes. Offer an empty editor.
                Find.IdeoManager.classicMode = false;
                Faction.OfPlayer.ideos.RemoveAll();
            }
            IdeoUIUtility.SetSelected(Faction.OfPlayer.ideos.PrimaryIdeo);
            base.PostOpen();
        }
    }
}
