using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml;
using System.Xml.Linq;
using ManaOdyssey.Variants;
using HarmonyLib;
using ManaOdyssey;
using RimWorld;
using UnityEngine;
using Verse;

public static class AgricultureTests
{
    private static readonly IntVec3 Target = new(12, 0, 12);
    private static SpellMoment Impact()
    {
        var moment = new SpellMoment();
        AccessTools.Field(typeof(SpellMoment), "pos").SetValue(moment, Target.ToVector3Shifted());
        return moment;
    }
    private static readonly FieldInfo Clock = AccessTools.Field(typeof(TickManager), "ticksGameInt");

    public static void Run(Action<bool, string> check)
    {
        var oldGame = Current.Game;
        var prefsField = AccessTools.Field(typeof(Prefs), "data");
        var oldPrefs = prefsField.GetValue(null);
        if (oldPrefs == null) prefsField.SetValue(null, RuntimeHelpers.GetUninitializedObject(prefsField.FieldType));
        var game = (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
        game.tickManager = new TickManager();
        Current.Game = game;
        try
        {
            Growth(check);
            Grove(check);
            Freeze(check, 1f, 7200);
            Freeze(check, 4f, 14400);
            Variants(check);
            Stasis(check);
            DisabledRule(check);
        }
        finally
        {
            Current.Game = oldGame;
            prefsField.SetValue(null, oldPrefs);
        }
    }

    private static void Growth(Action<bool, string> check)
    {
        var map = CreateMap();
        var crop = CreateCrop(map, Target, .01f);
        var outside = CreateCrop(map, Target + new IntVec3(4, 0, 0), .01f);
        var spell = ReadSpell("Time", "Ripen");
        var grow = (SpellEffect_Grow)spell.cast.effects.Single();
        grow.Apply(Cast(spell, map), Impact());
        check(Near(crop.Growth, .05f), "Ripen uses native growth math without the harvest threshold");
        check(Near(outside.Growth, .01f) && grow.radius == 3f, "Ripen leaves plants four tiles from the center alone");
        check(spell.cast.cooldown == 180f, "Ripen starts with a 180 second base cooldown");
        grow.Apply(Cast(spell, map), Impact());
        check(Near(crop.Growth, .09f), "A second Ripen cast adds another growth increment");

        var channelMap = CreateMap();
        var field = CreateCrop(channelMap, Target, .01f);
        var food = CreateFood(channelMap, Target);
        var fastForward = ReadSpell("Time", "FastForward");
        var barrage = (SpellEffect_Barrage)fastForward.cast.effects.Single();
        var run = Cast(fastForward, channelMap);
        AccessTools.Field(typeof(SpellRun), "aimPos").SetValue(run, Target.ToVector3Shifted());
        barrage.HoldStart(run);
        Clock.SetValue(Find.TickManager, 1000);
        Rand.PushState(1729);
        try
        {
            barrage.HoldTick(run);
            check(Near(field.Growth, .035f), "Native Fast Forward pulse adds 0.25 growth-days");
            check(Near(food.RotProgress, 60123f), "Native Fast Forward pulse adds one full rot day");
            Clock.SetValue(Find.TickManager, 1059);
            barrage.HoldTick(run);
            check(Near(field.Growth, .035f), "Fast Forward waits one second between pulses");
            Clock.SetValue(Find.TickManager, 1060);
            barrage.HoldTick(run);
            check(Near(field.Growth, .06f), "The second native Fast Forward pulse adds 0.25 more growth-days");
        }
        finally { Rand.PopState(); }
        check(fastForward.cast.manaHeld == 8f && fastForward.cast.channel == 15f,
            "Fast Forward retains eight base mana per second and a fifteen second channel");
    }

    private static void Grove(Action<bool, string> check)
    {
        var spell = ReadSpell("Wood", "RaiseGrove");
        var effect = (SpellEffect_Plant)spell.cast.effects.Single();
        check(Near(effect.growth, .25f) && effect.count == 8, "Raise Grove uses 25% initial growth with its native tree count");
        check(!effect.wipe, "Raise Grove uses the native planting rule that protects existing plants");
        if (effect.wipe) return;

        var map = CreateMap();
        var crops = GenRadial.RadialCellsAround(Target, effect.radius, true)
            .Select(cell => CreateCrop(map, cell, .42f)).ToArray();
        Rand.PushState(328);
        try { effect.Apply(Cast(spell, map), Impact()); }
        finally { Rand.PopState(); }
        check(crops.All(crop => !crop.Destroyed && Near(crop.Growth, .42f)),
            "A native Grove cast across fully planted ground keeps every crop intact");
    }

    private static void Freeze(Action<bool, string> check, float potency, int scaledTicks)
    {
        var map = CreateMap();
        var food = CreateFood(map, Target);
        var outside = CreateFood(map, Target + new IntVec3(7, 0, 0));
        var spell = ReadSpell("Ice", "Preserve");
        var run = Cast(spell, map);
        run.potency = potency;
        var effect = spell.cast.effects.Single();
        Clock.SetValue(Find.TickManager, 1000);
        effect.Apply(run, Impact());
        check(spell.cast.cooldown == 180f, "Ice Preserve has a 180 second base cooldown");
        check(Near(food.RotProgress, 123f), "Ice Preserve keeps prior rot at the instant of the cast");

        food.CompTickRare();
        food.CompTickInterval(77);
        outside.CompTickRare();
        check(Near(food.RotProgress, 123f), "Both native rot tick entry points pause on frozen items");
        check(Near(outside.RotProgress, 373f), "Items outside of the spell area keep their natural rot");

        var split = CreateFood();
        food.PostSplitOff(split.parent);
        split.CompTickInterval(30);
        check(Near(split.RotProgress, 123f), "A stack split carries the current rot and the remaining freeze");

        // A single frozen item must not confer a full freeze on three fresh ones.
        // Match native rot blending, regardless of which stack is the receiver.
        foreach (bool frozenReceiver in new[] { true, false })
        {
            var frozen = CreateFood();
            food.PostSplitOff(frozen.parent);
            var fresh = CreateFood();
            frozen.parent.stackCount = 1;
            fresh.parent.stackCount = 3;
            var receiver = frozenReceiver ? frozen : fresh;
            var donor = frozenReceiver ? fresh : frozen;
            receiver.PreAbsorbStack(donor.parent, donor.parent.stackCount);
            receiver.CompTickInterval((scaledTicks - 327) / 4 + 30);
            check(Near(receiver.RotProgress, 153f), "stack merge conserves remaining freeze by item count, frozen receiver " + frozenReceiver);
        }

        var restored = LoadFood(food);
        // A transfer can change the ambient game clock. Only the item's
        // subsequent rot ticks should consume its saved freeze time.
        Clock.SetValue(Find.TickManager, 500000);
        restored.CompTickInterval(scaledTicks - 250 - 77 - 1);
        check(Near(restored.RotProgress, 123f), $"Saving and reloading preserves rot and the scaled freeze duration at potency {potency}");
        restored.CompTickInterval(78);
        check(Near(restored.RotProgress, 200f), $"Natural rot resumes exactly at expiry at potency {potency}");
    }

    private static void Variants(Action<bool, string> check)
    {
        foreach (string key in new[] { "SilverHours", "Verdigris", "ObsidianHours" })
        {
            var map = CreateMap();
            var crop = CreateCrop(map, Target, .01f);
            var ripen = ReadSpell("Time", "Ripen", key);
            ripen.cast.effects.Single().Apply(Cast(ripen, map), Impact());
            check(Near(crop.Growth, .05f) && ripen.cast.cooldown == 180f, key + " uses its balanced Ripen effect and cooldown");

            var fast = ReadSpell("Time", "FastForward", key);
            var pulse = (SpellEffect_Barrage)fast.cast.effects.Single();
            var grow = pulse.effects.OfType<SpellEffect_Grow>().Single();
            var rot = pulse.effects.OfType<SpellEffect_Rot>().Single();
            check(Near(grow.days, .25f) && rot.days == 1f && fast.cast.manaHeld == 8f,
                key + " uses balanced Fast Forward growth and keeps its native rot and mana");
        }

        foreach (string key in new[] { "BlackIce", "AncientIce", "DiamondDust" })
        {
            var map = CreateMap();
            var food = CreateFood(map, Target);
            var spell = ReadSpell("Ice", "Preserve", key);
            var preserve = (SpellEffect_Preserve)spell.cast.effects.Single();
            preserve.Apply(Cast(spell, map), Impact());
            food.CompTickRare();
            check(Near(food.RotProgress, 123f) && preserve.duration == 120f && spell.cast.cooldown == 180f,
                key + " pauses natural rot with the balanced duration and cooldown");
            check(Near(preserve.radius, key == "DiamondDust" ? 1.875f : 1.5f),
                key + " keeps its native preservation radius");
        }

        foreach (string key in new[] { "PetrifiedWood", "Mycelium", "Blossom" })
        {
            var spell = ReadSpell("Wood", "RaiseGrove", key);
            var grove = (SpellEffect_Plant)spell.cast.effects.Single();
            check(Near(grove.growth, .25f) && !grove.wipe && grove.count == (key == "Blossom" ? 12 : 8),
                key + " protects crops, starts at 25% growth and keeps its native tree count");
        }
    }

    private static void Stasis(Action<bool, string> check)
    {
        var map = CreateMap();
        var food = CreateFood(map, Target);
        var spell = ReadSpell("Time", "StasisField");
        Clock.SetValue(Find.TickManager, 1200);
        ((SpellEffect_Preserve)spell.cast.effects.Single()).Apply(Cast(spell, map), Impact());
        var native = food.parent.GetComp<CompSpellPreserve>();
        check(Near(food.RotProgress, 0f) && native.until == 3000 && spell.cast.cooldown == 120,
            "Native Stasis Field still resets food and stores its own thirty second deadline");
        food.CompTickRare();
        native.CompTickRare();
        check(Near(food.RotProgress, 0f), "Native Stasis Field still resets rot on later ticks");
    }

    private static void DisabledRule(Action<bool, string> check)
    {
        var patch = AccessTools.TypeByName("Aetherion.ManaOdysseyRebalance.Nutrition.AgricultureBalance");
        if (patch == null) return;
        var options = patch.Assembly.GetType("Aetherion.ManaOdysseyRebalance.Nutrition.Options", true);
        var enabled = AccessTools.Property(options, "RipenEnabled");
        var days = AccessTools.Property(options, "RipenDaysPercent");
        var originalEnabled = enabled.GetValue(null);
        var originalDays = days.GetValue(null);
        try
        {
            enabled.SetValue(null, false);
            var unmodified = ReadSpell("Time", "Ripen");
            check(((SpellEffect_Grow)unmodified.cast.effects.Single()).harvestable && unmodified.cast.cooldown == 15,
                "The Ripen toggle restores the original spell");
            check(Near(((SpellEffect_Plant)ReadSpell("Wood", "RaiseGrove").cast.effects.Single()).growth, .25f),
                "Disabling Ripen leaves another agriculture option enabled");

            enabled.SetValue(null, true);
            days.SetValue(null, 55);
            var map = CreateMap();
            var crop = CreateCrop(map, Target, .01f);
            var adjusted = ReadSpell("Time", "Ripen");
            adjusted.cast.effects.Single().Apply(Cast(adjusted, map), Impact());
            check(Near(crop.Growth, .065f), "The Ripen slider controls the native effect");
        }
        finally
        {
            enabled.SetValue(null, originalEnabled);
            days.SetValue(null, originalDays);
        }
    }

    private static SpellDef ReadSpell(string affinity, string name, string variant = null)
    {
        string odyssey = Path.GetDirectoryName(Path.GetDirectoryName(typeof(SpellDef).Assembly.Location));
        var xd = XDocument.Load(Path.Combine(odyssey, "Defs", "Spells", affinity, $"Spells_{affinity}.xml"));
        string id = $"MO_Spell_{affinity}_{name}";
        var xml = xd.Root.Elements().Single(x => (string)x.Element("defName") == id);
        if (variant != null)
        {
            var variants = XDocument.Load(Path.Combine(odyssey, "Defs", "Variants", $"Variants_{affinity}.xml"));
            var variantDef = variants.Root.Elements().Single(x => (string)x.Element("defName") == variant);
            var fixture = new XElement("Defs", new XElement(xml), new XElement(variantDef));
            var native = new XmlDocument();
            native.LoadXml(fixture.ToString(SaveOptions.DisableFormatting));
            var pak = (ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
            pak.assemblies = new ModAssemblyHandler(pak);
            pak.assemblies.loadedAssemblies.Add(typeof(SpellDef).Assembly);
            LoadedModManager.RunningModsListForReading.Add(pak);
            GenTypes.ClearCache();
            try { new PatchOperationVariants().Apply(native); }
            finally
            {
                LoadedModManager.RunningModsListForReading.Remove(pak);
                GenTypes.ClearCache();
            }
            id = $"MO_Spell_{variant}_{name}";
            xml = XDocument.Parse(native.OuterXml).Root.Elements().Single(x => (string)x.Element("defName") == id);
        }
        var cast = xml.Element("cast");
        var spell = new SpellDef
        {
            defName = id,
            cast = new SpellCast
            {
                cooldown = (float)cast.Element("cooldown"),
                channel = (float?)cast.Element("channel") ?? 0f,
                manaHeld = (float?)cast.Element("manaHeld") ?? -1f,
                effects = cast.Element("effects").Elements().Where(IsTestedEffect).Select(ReadEffect).ToList()
            }
        };
        var patch = AccessTools.TypeByName("Aetherion.ManaOdysseyRebalance.Nutrition.AgricultureBalance");
        if (patch != null) AccessTools.Method(patch, "Apply").Invoke(null, new object[] { spell, false });
        return spell;
    }

    private static bool IsTestedEffect(XElement element) => ((string)element.Attribute("Class")) is
        "ManaOdyssey.SpellEffect_Grow" or "ManaOdyssey.SpellEffect_Rot" or "ManaOdyssey.SpellEffect_Barrage"
        or "ManaOdyssey.SpellEffect_Plant" or "ManaOdyssey.SpellEffect_Preserve";

    private static SpellEffect ReadEffect(XElement element)
    {
        float Radius() => (float)element.Element("radius");
        return ((string)element.Attribute("Class")) switch
        {
            "ManaOdyssey.SpellEffect_Grow" => new SpellEffect_Grow
            {
                radius = Radius(), days = (float?)element.Element("days") ?? 2f,
                harvestable = (bool?)element.Element("harvestable") ?? false,
            },
            "ManaOdyssey.SpellEffect_Rot" => new SpellEffect_Rot { radius = Radius(), days = (float)element.Element("days") },
            "ManaOdyssey.SpellEffect_Plant" => new SpellEffect_Plant
            {
                radius = Radius(), count = (int)element.Element("count"),
                growth = (float)element.Element("growth"), wipe = (bool)element.Element("wipe"),
                plants = element.Element("plants").Elements().Select(plant => new ThingDef
                {
                    defName = plant.Value, plant = new PlantProperties(),
                }).ToList(),
            },
            "ManaOdyssey.SpellEffect_Preserve" => new SpellEffect_Preserve
            {
                on = (string)element.Element("on"), radius = Radius(), duration = (float)element.Element("duration"),
            },
            "ManaOdyssey.SpellEffect_Barrage" => new SpellEffect_Barrage
            {
                radius = Radius(), interval = (float)element.Element("interval"), seek = (float)element.Element("seek"),
                bound = (bool)element.Element("bound"), effects = element.Element("effects").Elements().Select(ReadEffect).ToList(),
            },
            _ => throw new InvalidOperationException(element.ToString()),
        };
    }

    private static SpellRun Cast(SpellDef spell, Map map) => new() { spell = spell, map = map };

    private static Map CreateMap()
    {
        var map = new Map();
        map.info.Size = new IntVec3(25, 1, 25);
        map.cellIndices = new CellIndices(map);
        map.thingGrid = new ThingGrid(map);
        return map;
    }

    private static Plant CreateCrop(Map map, IntVec3 position, float growth)
    {
        var plant = new Plant
        {
            def = new ThingDef
            {
                category = ThingCategory.Plant, drawerType = DrawerType.RealtimeOnly,
                plant = new PlantProperties { growDays = 10f, harvestMinGrowth = .65f },
            },
            Position = position,
            Growth = growth,
            sown = true,
        };
        map.thingGrid.Register(plant);
        return plant;
    }

    private static CompRottable CreateFood(Map map = null, IntVec3 pos = default)
    {
        var thing = new ThingWithComps
        {
            def = new ThingDef { category = ThingCategory.Item, comps = new() },
            Position = pos,
        };
        thing.def.comps.Add(new CompProperties_Rottable { daysToRotStart = 20f, compClass = typeof(CompRottable) });
        thing.def.comps.Add(new CompProperties(typeof(CompSpellPreserve)));
        thing.InitializeComps();
        var rot = thing.GetComp<CompRottable>();
        rot.RotProgress = 123f;
        map?.thingGrid.Register(thing);
        return rot;
    }

    private static CompRottable LoadFood(CompRottable food)
    {
        string path = Path.GetTempFileName();
        try
        {
            Scribe.saver.InitSaving(path, "testGame");
            food.PostExposeData();
            Scribe.saver.FinalizeSaving();
            var restored = CreateFood();
            restored.RotProgress = 20f;
            Scribe.loader.InitLoading(path);
            restored.PostExposeData();
            return restored;
        }
        finally
        {
            Scribe.ForceStop();
            File.Delete(path);
        }
    }

    private static bool Near(float a, float b) => Math.Abs(a - b) < 0.0001f;
}
