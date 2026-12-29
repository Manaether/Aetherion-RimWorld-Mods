using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Verse;

#if AE_Core
namespace Aetherion.ManaOdysseyRebalance;
#elif AE_Nutrition
namespace Aetherion.ManaOdysseyRebalance.Nutrition;
#elif AE_Colony
namespace Aetherion.ManaOdysseyRebalance.Colony;
#else
#error Missing module identifier
#endif

// Compiled into each assembly. No runtime dependency on another Aetherion mod.
internal sealed class Rule
{
    internal readonly string key, unit, parent;
#if AE_Nutrition
    internal string section;
#endif
    internal readonly int min, max, initial;
    internal readonly bool toggle;
    internal int value;
    internal string SaveKey { get; init; }
    internal readonly Action<int> publish;

    internal Rule(string key, int initial, int min, int max, Action<int> publish, string unit = "", string parent = null)
    {
        this.key = key;
        this.initial = value = initial;
        this.min = min;
        this.max = max;
        this.unit = unit;
        this.parent = parent;
        this.publish = publish;
    }

    internal Rule(string key, bool initial, Action<bool> publish)
        : this(key, initial ? 1 : 0, 0, 1, n => publish(n != 0)) { toggle = true; }

    internal void Expose()
    {
        if (toggle)
        {
            bool yes = value > 0;
            Scribe_Values.Look(ref yes, SaveKey ?? key, initial > 0);
            value = yes ? 1 : 0;
        }
        else
        {
            Scribe_Values.Look(ref value, SaveKey ?? key, initial);
            value = Math.Clamp(value, min, max);
        }
    }
}

public sealed class ModuleSettings : ModSettings
{
    internal readonly List<Rule> fields = Options.Create();
    internal void Activate()
    {
        foreach (var field in fields)
            field.publish(Math.Clamp(field.value, field.min, field.max));
    }

    internal void Reset()
    {
        foreach (var field in fields) field.value = field.initial;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        foreach (var field in fields) field.Expose();
    }
}

public abstract class StandaloneMod : Mod
{
    private readonly ModuleSettings settings;
    private readonly int[] running;
    private Vector2 scroll;
    private bool failed;
#if AE_Nutrition
    private readonly SpellTabs tabs = new();
#endif

    protected StandaloneMod(ModContentPack pack) : base(pack)
    {
        settings = GetSettings<ModuleSettings>();
        settings.Activate();
        running = settings.fields.Select(f => f.value).ToArray();
        if (!Options.Enabled) return;
        var harmony = new Harmony(Options.Id);
        try
        {
            harmony.PatchAll(typeof(StandaloneMod).Assembly);
            var version = typeof(StandaloneMod).Assembly.GetName().Version;
            Log.Message($"[Aetherion] {Options.Id} {version.ToString(3)} active.");
        }
        catch (Exception ex)
        {
            failed = true;
            harmony.UnpatchAll(Options.Id);
            Log.Error("[Aetherion] Could not enable " + Options.Id + ". " + ex);
        }
    }

    private static string Label(string key) => (Options.Prefix + key).Translate().ToString();
    public override string SettingsCategory() => "[Aetherion] MO · " + Label("Name");

    public override void DoSettingsWindowContents(Rect rect)
    {
        var oldFont = Text.Font;
        var oldColor = GUI.color;
        try
        {
            Text.Font = GameFont.Small;
            bool pending = settings.fields.Where((r, i) => r.value != running[i]).Any();
            string state = failed ? "Failed" : pending ? "Pending" : Options.Enabled ? "Running" : "Inactive";
            GUI.color = failed ? Color.red : pending ? new Color(1f, .8f, .46f) : new Color(.64f, .86f, .98f);
            Widgets.Label(new Rect(rect.x, rect.y + 4f, rect.width - 188f, 48f), Label(state));
            GUI.color = oldColor;
            if (Widgets.ButtonText(new Rect(rect.xMax - 178f, rect.y, 178f, 32f), Label("Reset")))
                settings.Reset();

#if AE_Nutrition
            tabs.Draw(ref rect, ref scroll, Label);
#endif
            var area = new Rect(rect.x, rect.y + 50f, rect.width, rect.height - 50f);
            float width = area.width - 22f;
#if AE_Nutrition
            string intro = Label(tabs.Section + "Intro"), help = Label(tabs.Section + "Help"), note = Label("Note");
            bool Visible(Rule rule) => tabs.Visible(rule, settings.fields);
#else
            string intro = Label("Intro"), help = Label("Help"), note = Label("Note");
            bool Visible(Rule rule) => rule.parent == null || settings.fields.Find(f => f.key == rule.parent).value != 0;
#endif
            float first = Text.CalcHeight(intro, width) + 14f;
            float last = Text.CalcHeight(help, width) + 14f;
            float footer = Text.CalcHeight(note, width) + 10f;
            float Height(Rule rule)
            {
                if (rule.toggle) return Math.Max(38f, Text.CalcHeight(Label(rule.key), width - 58f) + 10f);
#if AE_Nutrition
                return Math.Max(44f, Text.CalcHeight(Label(rule.key), width * .50f - 14f) + 14f);
#else
                return 44f;
#endif
            }
            float total = first + last + footer + 34f;
            foreach (var field in settings.fields)
                if (Visible(field)) total += Height(field);
            var view = new Rect(0f, 0f, width, total);
            Widgets.BeginScrollView(area, ref scroll, view);
            try
            {
                Widgets.Label(new Rect(0f, 0f, width, first), intro);
                float y = first;
                int index = 0;
                foreach (var field in settings.fields)
                {
                    if (!Visible(field)) continue;
                    float h = Height(field);
                    if (index++ % 2 == 0) Widgets.DrawLightHighlight(new Rect(0f, y, width, h));
                    string text = Label(field.key);
                    if (field.toggle)
                    {
                        bool on = field.value > 0;
                        Widgets.CheckboxLabeled(new Rect(10f, y + 5f, width - 20f, h - 10f), text, ref on);
                        field.value = on ? 1 : 0;
                    }
                    else
                    {
                        float start = width * .50f;
                        Widgets.Label(new Rect(10f, y + 7f, start - 14f, h), text);
                        var bar = new Rect(start, y + h / 2 - 16f, width - start - 72f, 32f);
                        field.value = Mathf.RoundToInt(Widgets.HorizontalSlider(bar, field.value,
                            field.min, field.max, middleAlignment: true, roundTo: 1f));
                        Widgets.Label(new Rect(width - 58f, y + h / 2 - 12f, 56f, 28f), field.value + field.unit);
                    }
                    y += h;
                }
                Widgets.Label(new Rect(0f, y + 14f, width, last), help);
                GUI.color = new Color(.73f, .8f, .84f);
                Widgets.Label(new Rect(0f, y + last + 18f, width, footer), note);
            }
            finally { Widgets.EndScrollView(); }
        }
        finally { Text.Font = oldFont; GUI.color = oldColor; }
    }
}
