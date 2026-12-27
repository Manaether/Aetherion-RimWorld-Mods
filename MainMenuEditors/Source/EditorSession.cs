using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Aetherion.MainMenuEditors;

internal sealed class EditorSession
{
    private static EditorSession active;
    private readonly WindowStack stack = Find.WindowStack;
    private readonly HashSet<Window> previous;
    private readonly Stack<Action> cleanups = new();
    private readonly Game original = Current.Game;
    private readonly World creating = Current.CreatingWorld;
    private readonly ProgramState state = Current.ProgramState;
    private readonly EditorKind kind;
    private readonly bool planet;
    private Game temporary;
    private Window root;
    private Exception failure;
    private bool pending = true;

    internal static bool CanOpen => active == null && Current.ProgramState == ProgramState.Entry &&
        Current.Game == null && Current.CreatingWorld == null && Find.WindowStack != null &&
        !LongEventHandler.AnyEventNowOrWaiting && Scribe.mode == LoadSaveMode.Inactive;
    internal static bool Running => active != null;

    private EditorSession(EditorKind kind, bool planet)
    {
        this.kind = kind;
        this.planet = planet;
        previous = new HashSet<Window>(stack.Windows);
    }

    internal static void Install(Harmony h)
    {
        HarmonyMethod Patch(string method) => new(typeof(EditorSession), method);
        h.Patch(AccessTools.Method(typeof(UIRoot_Entry), nameof(UIRoot_Entry.UIRootUpdate)),
            prefix: Patch(nameof(Poll)));
        h.Patch(AccessTools.Method(typeof(Game), nameof(Game.UpdateEntry)), prefix: Patch(nameof(RunGame)));
        h.Patch(AccessTools.Method(typeof(World), nameof(World.WorldUpdate)), prefix: Patch(nameof(RunWorld)));
        h.Patch(AccessTools.Method(typeof(Window), "InnerWindowOnGUI"), transpiler: Patch(nameof(GuardDrawing)));
    }

    private static bool RunGame(Game __instance) => active?.temporary != __instance;
    private static bool RunWorld(World __instance) => active?.temporary?.World != __instance;

    internal void OnClose(Action action) => cleanups.Push(action);

    internal Game NewGame()
    {
        if (kind != EditorKind.Ideo || temporary != null) throw new InvalidOperationException("Unexpected game context.");
        temporary = new Game();
        Current.Game = temporary;
        temporary.InitData = new GameInitData();
        return temporary;
    }

    internal static void Open(EditorKind kind, bool planet = false)
    {
        if (!CanOpen || !Menu.AvailableNow().Contains(kind) || (planet && kind != EditorKind.Ideo)) return;
        var session = new EditorSession(kind, planet);
        active = session;
        try
        {
            if (planet)
                LongEventHandler.QueueLongEvent(session.Start, "GeneratingWorld", false, session.Fail);
            else session.Start();
        }
        catch (Exception ex) { session.Fail(ex); }
    }

    private void Start()
    {
        if (active != this) return;
        var clock = Stopwatch.StartNew();
        try
        {
            if (Current.ProgramState != state || Current.Game != original || Current.CreatingWorld != creating ||
                Find.WindowStack != stack) throw new InvalidOperationException("Title screen changed.");
            // Never keep a Rand block pushed across Unity frames.
            Rand.PushState();
            try
            {
                root = kind switch
                {
                    EditorKind.Xenotype => GeneticsEditors.Xenotype(this),
                    EditorKind.Android => GeneticsEditors.Android(this),
                    EditorKind.Scenario => ScenarioEditor.Create(this),
                    EditorKind.Ideo when planet => IdeologyEditor.CreateWithPlanet(this),
                    EditorKind.Ideo => IdeologyEditor.Create(this),
                    _ => throw new ArgumentOutOfRangeException()
                };
                stack.Add(root);
            }
            finally { Rand.PopState(); }
            Log.Message($"[Aetherion] {kind} opened in {clock.ElapsedMilliseconds} ms (planet={planet}, through PostOpen).");
        }
        catch (Exception ex) { Fail(ex); }
        finally { pending = false; }
    }

    // Verse catches exceptions inside InnerWindowOnGUI. Observe a failing editor
    // inside that boundary, then unwind outside the current GUI iteration.
    private static IEnumerable<CodeInstruction> GuardDrawing(IEnumerable<CodeInstruction> instructions)
    {
        var draw = AccessTools.Method(typeof(Window), nameof(Window.DoWindowContents));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(draw))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(EditorSession), nameof(Draw));
            }
            yield return instruction;
        }
    }

    private static void Draw(Window window, UnityEngine.Rect rect)
    {
        var session = active;
        if (session == null || !session.Owns(window)) { window.DoWindowContents(rect); return; }
        if (session.failure != null) return;
        try { window.DoWindowContents(rect); }
        catch (Exception ex) { session.Fail(ex); }
    }

    private bool Owns(Window window) => !previous.Contains(window) && !window.IsDebug &&
        (window.layer == WindowLayer.Dialog || window is FloatMenu);

    private void Fail(Exception error)
    {
        failure ??= error;
        pending = false;
    }

    private static void Poll()
    {
        var session = active;
        if (session == null || session.pending) return;
        if (session.failure == null && session.stack.Windows.Any(w =>
            w == session.root || (w is Page && session.Owns(w)))) return;
        session.Finish();
    }

    private void Attempt(Action cleanup)
    {
        try { cleanup(); }
        catch (Exception ex) { failure ??= ex; Log.Error("[Aetherion] Cleanup: " + ex); }
    }

    private void Finish()
    {
        if (active != this) return;
        try
        {
            if (failure != null)
                foreach (var window in stack.Windows.Where(Owns).Reverse().ToArray())
                    Attempt(() => stack.TryRemove(window, false));
            while (cleanups.Count > 0) Attempt(cleanups.Pop());
            if (temporary != null)
            {
                Attempt(temporary.Dispose);
                Attempt(PawnsFinder.Clear);
                Attempt(Game.ClearCaches);
            }
        }
        finally
        {
            Current.CreatingWorld = creating;
            Current.Game = original;
            Current.ProgramState = state;
            active = null;
        }
        if (failure == null) return;
        Log.Error($"[Aetherion] Unable to run {kind}: {failure}");
        string hint = kind == EditorKind.Ideo && !planet ? "\n\n" + "AEM_Retry".Translate() : "";
        stack.Add(new Dialog_MessageBox("AEM_Error".Translate(("AEM_" + kind).Translate(),
            failure.GetBaseException().Message) + hint));
    }
}
