using System;
using Aetherion.ManaOdysseyRebalance;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using HarmonyLib;
using ManaOdyssey;
using ManaOdyssey.Core;

internal static class MasteryTests
{
    static int checks, failures;
    static void Check(bool ok, string description)
    {
        checks++;
        if (ok) return;
        if (++failures <= 8) Console.Error.WriteLine("FAIL " + description);
    }

    static void Set(object o, string name, object value) => AccessTools.Field(o.GetType(), name).SetValue(o, value);
    static T Get<T>(object o, string name) => (T)AccessTools.Field(o.GetType(), name).GetValue(o);
    static CompManaCore Core(int stage)
    {
        var c = new CompManaCore();
        Set(c, "rolled", true);
        Set(c, "affinity", "Mana");
        Set(c, "stagePaid", stage);
        Set(c, "spellPoints", 99);
        Set(c, "refined", CoreStage.HoursTo(stage) + 0.125f);
        return c;
    }
    static void Remember(CompManaCore c, SpellDef s, int rank)
    {
        Get<Dictionary<SpellDef, int>>(c, "spells")[s] = rank;
    }
    static MagicTree.Node Node(SpellDef s) => new() { fromCore = true, spell = s, tier = (int)s.tier };
    static MagicTree Tree()
    {
        var t = (MagicTree)RuntimeHelpers.GetUninitializedObject(typeof(MagicTree));
        Set(t, "affinity", "Mana");
        return t;
    }

    // One digit per permanent stage, derived from the agreed unlock table.
    static readonly string[] Expected = {
        "222444555555555555", "000222444555555555", "000000222444555555",
        "000000000222444555", "000000000000222445", "000000000000000245", "000000000000000005"
    };

    static void Boundaries(string odyssey)
    {
        MagicTree tree = Tree();
        var spells = Directory.EnumerateFiles(Path.Combine(odyssey, "Defs", "Spells"), "*.xml", SearchOption.AllDirectories)
            .SelectMany(file => XDocument.Load(file).Root.Elements())
            .Where(x => x.Name.LocalName == "ManaOdyssey.SpellDef")
            .Select(x => new SpellDef { defName = (string)x.Element("defName"), tier = Enum.Parse<SpellTier>((string)x.Element("tier")) }).ToList();
        if (spells.Count == 0) throw new Exception("No spell definitions found");
        Console.WriteLine($"Testing {spells.Count} spells at all 18 stages and six stored ranks.");
        for (int stage = 0; stage <= 17; stage++)
        {
            var c = Core(stage);
            Check(c.Stage == stage, "Fixture stage " + stage);
            foreach (var s in spells)
            {
                var node = Node(s);
                int max = Expected[(int)s.tier][stage] - '0';
                for (int rank = 0; rank <= 5; rank++)
                {
                    Remember(c, s, rank);
                    bool can = tree.CanLearn(c, node);
                    Check(can == (rank < max), $"{s.defName} stage {stage}, stored {rank}, expected cap {max}");
                }
            }
        }
        var novice = new SpellDef { tier = SpellTier.Novice, affinity = "Mana" };
        var mage = Core(1);
        Remember(mage, novice, 2);
        Check(!mage.Learn(tree, Node(novice)) && mage.SpellPoints == 99 && mage.LevelOf(novice) == 2, "denial preserves points and knowledge");
        Set(mage, "refined", CoreStage.HoursTo(3) + .125f);
        Set(mage, "lent", CoreStage.HoursTo(3) - CoreStage.HoursTo(1));
        Check(!tree.CanLearn(mage, Node(novice)), "borrowed Red cannot unlock L3");
        Set(mage, "lent", 0f);
        Check(tree.CanLearn(mage, Node(novice)), "permanent Red unlocks L3");
        Set(mage, "spellPoints", 0);
        Check(!tree.CanLearn(mage, Node(novice)), "still need points");
        Set(mage, "spellPoints", 99);
        var disconnected = Node(novice);
        disconnected.fromCore = false;
        Check(!tree.CanLearn(mage, disconnected), "still need a path");
    }

    static void SavedRanks()
    {
        var s = new SpellDef {
            defName = "MasteryFixture", affinity = "Mana", cast = new SpellCast(),
            levels = new List<PassiveEffect> {
                new() { stat = PassiveStat.Damage, value = 20 }, new() { stat = PassiveStat.Range, value = 30 },
                new() { stat = PassiveStat.Cost, value = -20 }, new() { stat = PassiveStat.Pierce, value = 3 }
            }
        };
        var c = Core(0);
        Remember(c, s, 5);
        Check(c.SpellBonus(s, PassiveStat.Damage) == 20 && c.SpellBonus(s, PassiveStat.Range) == 0 &&
              c.SpellBonus(s, PassiveStat.Pierce) == 0, "Black has L2 only");
        Set(c, "refined", CoreStage.HoursTo(3) + .125f);
        Check(c.SpellBonus(s, PassiveStat.Range) == 30 && c.SpellBonus(s, PassiveStat.Cost) == -20 &&
              c.SpellBonus(s, PassiveStat.Pierce) == 0, "Red recovers L3 and L4 without L5");
        Set(c, "refined", CoreStage.HoursTo(6) + .125f);
        Check(c.SpellBonus(s, PassiveStat.Pierce) == 3 && c.LevelOf(s) == 5 && c.SpellPoints == 99, "Orange restores paid mastery once");
        Set(c, "refined", .125f);
        Check(c.SpellBonus(s, PassiveStat.Pierce) == 0 && c.LevelOf(s) == 5, "dropping stage masks the cached bonus");
        var forged = new SpellDef { tier = SpellTier.King };
        Check(!c.LearnForged(forged, 6) && c.SpellPoints == 99 && c.LevelOf(forged) == 0, "locked forged recipe spends nothing");
    }

    static void BooksAndCasts()
    {
        var s = new SpellDef { defName = "TestBolt", affinity = "Mana", cast = new SpellCast() };
        var tree = Tree();
        Set(tree, "bySpell", new Dictionary<SpellDef, MagicTree.Node> { [s] = Node(s) });
        var trees = (Dictionary<string, MagicTree>)AccessTools.Field(typeof(MagicTree), "trees").GetValue(null);
        trees["Mana"] = tree;
        var c = Core(0);
        Remember(c, s, 2);
        Check(!c.CanRead(s).Accepted && !c.LearnFromGrimoire(s) && c.LevelOf(s) == 2, "book cannot buy a locked level");
        Set(c, "refined", CoreStage.HoursTo(3) + .125f);
        Remember(c, s, 2);
        Check(c.LearnFromGrimoire(s) && c.LevelOf(s) == 3 && c.SpellPoints == 99, "eligible book grants one level without spending points");
        Check(c.Learn(tree, Node(s)) && c.LevelOf(s) == 4 && c.SpellPoints == 98, "eligible tree upgrade charges once");
        Check(!c.Learn(tree, Node(s)) && c.LevelOf(s) == 4 && c.SpellPoints == 98, "blocked mastery is free");

        var pawn = (Verse.Pawn)RuntimeHelpers.GetUninitializedObject(typeof(Verse.Pawn));
        Set(pawn, "comps", new List<Verse.ThingComp> { c });
        Remember(c, s, 5);
        // An unspawned pawn stops before map access. The rank must be resolved at entry, even on a copied cast.
        foreach (var method in new[] { "Begin", "Throw", "CastFromSource" })
        {
            var run = new SpellRun { spell = s, caster = pawn, level = 5 };
            AccessTools.Method(typeof(SpellRun), method).Invoke(run, null);
            Check(run.level == 4, method + " clamps mastery for a Red owner");
        }
        var weak = new SpellRun { spell = s, caster = pawn, level = 1 };
        weak.Throw();
        Check(weak.level == 1, "an explicit lower rank stays low");
    }

    static void TreeDisplay()
    {
        var core = Core(1);
        var s = new SpellDef { defName = "SavedNovice", tier = SpellTier.Novice, affinity = "Mana" };
        Remember(core, s, 5);
        var type = typeof(ManaOdyssey.Hud.Window_MagicTree);
        var view = RuntimeHelpers.GetUninitializedObject(type);
        Set(view, "core", core);
        Set(view, "tree", Tree());
        int Show(string method, MagicTree.Node node) => (int)AccessTools.Method(type, method).Invoke(view, new object[] { node });
        Check(Show("ShownLevel", Node(s)) == 2, "tree shows the usable Black rank on a saved L5");
        Set(core, "refined", CoreStage.HoursTo(3) + .125f);
        Set(core, "lent", CoreStage.HoursTo(3) - CoreStage.HoursTo(1));
        var adept = Node(new SpellDef { tier = SpellTier.Adept, affinity = "Mana" });
        Check(Show("StateOf", adept) == 0, "borrowed Red should not highlight an Adept purchase");
        var child = new MagicTree.Node { tier = 1, id = "linkedPassive" };
        child.below.Add(adept);
        Remember(core, adept.spell, 1);
        Set(view, "shownLevel", new Func<MagicTree.Node,int>(n => Show("ShownLevel", n)));
        Check(Show("StateOf", adept) == 0 && Show("StateOf", child) == 1, "dormant spell keeps its learned prerequisite connection");
        Remember(core, adept.spell, 0);
        Set(core, "lent", 0f);
        Check(Show("StateOf", adept) == 1 && Show("ShownLevel", Node(s)) == 4, "permanent Red shows newly eligible ranks");
    }

    static void GrantsAndSettings()
    {
        var s = new SpellDef { defName = "InheritedBolt", affinity = "Mana", cast = new SpellCast(),
            levels = new List<PassiveEffect> {
                new() { stat = PassiveStat.Damage, value = 20 }, new() { stat = PassiveStat.Range, value = 30 },
                new() { stat = PassiveStat.Cost, value = -20 }, new() { stat = PassiveStat.Pierce, value = 3 }
            }
        };
        var passive = new MagicTree.Node { fromCore = true, id = "sight", effects = new List<PassiveEffect> {
            new() { stat = PassiveStat.Range, value = 7 }
        }};
        var tree = Tree();
        Set(tree, "byId", new Dictionary<string, MagicTree.Node> { [passive.id] = passive });
        Set(tree, "nodes", new List<MagicTree.Node> { Node(s), passive });
        var trees = (Dictionary<string, MagicTree>)AccessTools.Field(typeof(MagicTree), "trees").GetValue(null);
        trees["Mana"] = tree;
        var donor = Core(6);
        donor.LearnWhole(tree, 5);
        var recipient = Core(1);
        Check(tree.CanLearn(recipient, passive), "passive eligibility unchanged");
        recipient.TakeLearned(donor, "Mana");
        Check(recipient.LevelOf(s) == 5 && recipient.SpellBonus(s, PassiveStat.Range) == 7 &&
              recipient.SpellBonus(s, PassiveStat.Pierce) == 0, "grants retain rank and active passives only");
        Set(recipient, "refined", CoreStage.HoursTo(6) + .125f);
        Check(recipient.SpellBonus(s, PassiveStat.Range) == 37 && recipient.SpellBonus(s, PassiveStat.Pierce) == 3,
            "restored grant stacks its own rank effect with the passive exactly once");

        var custom = ManaOdysseySettings.Current;
        bool enabled = custom.tiersNeedCore;
        int original = custom.stageForTier[1];
        try
        {
            var c = Core(3);
            var adept = new SpellDef { tier = SpellTier.Adept };
            custom.tiersNeedCore = true;
            custom.stageForTier[1] = 4;
            Set(c, "refined", CoreStage.HoursTo(4) + .125f);
            Set(c, "lent", CoreStage.HoursTo(4) - CoreStage.HoursTo(3));
            Check(!tree.CanLearn(c, Node(adept)), "stricter custom tier also requires permanent advancement");
            custom.tiersNeedCore = false;
            Check(!tree.CanLearn(c, Node(new SpellDef { tier = SpellTier.God })), "point-only mode cannot bypass the rebalance");
            Check(c.LearnForged(adept, 2) && c.SpellPoints == 97, "qualifying forged purchase charges normal cost");
        }
        finally
        {
            custom.stageForTier[1] = original;
            custom.tiersNeedCore = enabled;
        }
    }

    static void CompanionCasts()
    {
        var master = (Verse.Pawn)RuntimeHelpers.GetUninitializedObject(typeof(Verse.Pawn));
        var pet = (Verse.Pawn)RuntimeHelpers.GetUninitializedObject(typeof(Verse.Pawn));
        var c = Core(9);
        Set(master, "comps", new List<Verse.ThingComp> { c });
        var summon = new HediffComp_Summoned { master = master, level = 5 };
        var attack = new SummonSpell { spell = new SpellDef { tier = SpellTier.Novice, cast = new SpellCast() } };
        SpellRun Run() => (SpellRun)AccessTools.Method(typeof(HediffComp_Summoned), "RunOf")
            .Invoke(summon, new object[] { attack, Verse.LocalTargetInfo.Invalid, pet });
        var kind = new Verse.PawnKindDef { defName = "TestDryad" };
        pet.kindDef = kind;
        var origin = new SpellDef { tier = SpellTier.Saint, defName = "TestSaint",
            cast = new SpellCast { effects = new List<SpellEffect> { new SpellEffect_Summon { kind = kind } } } };
        var defs = Verse.DefDatabase<SpellDef>.AllDefsListForReading;
        defs.Add(origin);
        try
        {
            var auto = Run();
            auto.Throw();
            Check(auto.level == 2, "stored L5 Saint companion cannot fire L5 Novice attacks at Yellow");
            Set(c, "refined", CoreStage.HoursTo(12) + .125f);
            var manual = Run();
            manual.CastFromSource();
            Check(manual.level == 4 && summon.level == 5, "manual companion command recovers rank without altering saved companion");
            Set(c, "refined", CoreStage.HoursTo(15) + .125f);
            var restored = Run();
            restored.Throw();
            Check(restored.level == 5, "White restores full Saint companion rank");
        }
        finally { defs.Remove(origin); }
    }

    static void Selection()
    {
        var c = Core(0);
        var s = new SpellDef { tier = SpellTier.Novice };
        var tree = Tree();
        var menu = new ModuleSettings();
        var middle = menu.fields.Find(x => x.key == "Middle");
        middle.value = 0;
        Remember(c, s, 2);
        Check(!tree.CanLearn(c, Node(s)), "editing settings does not change a running game");
        menu.Activate();
        Check(tree.CanLearn(c, Node(s)), "optional middle gate");
        Remember(c, s, 4);
        Check(!tree.CanLearn(c, Node(s)), "mastery gate independent");
        menu.fields.Find(x => x.key == "Mastery").value = 0;
        menu.Activate();
        Check(tree.CanLearn(c, Node(s)), "both upgrades open with only the base tier");
        menu.Reset();
        menu.fields.Find(x => x.key == "Mastery").value = 0;
        menu.Activate();
        Check(!tree.CanLearn(c, Node(s)), "L5 never unlocks before L4");
        Set(c, "refined", CoreStage.HoursTo(3) + .125f);
        Set(c, "lent", CoreStage.HoursTo(3));
        menu.fields.Find(x => x.key == "Borrowed").value = 1;
        menu.Activate();
        Check(tree.CanLearn(c, Node(s)), "explicit borrowed stages override");
        menu.Reset();
        menu.Activate();
        Check(!tree.CanLearn(c, Node(s)), "defaults restored");
    }

    internal static int Run(string odyssey)
    {
        CompanionCasts();
        GrantsAndSettings();
        TreeDisplay();
        BooksAndCasts();
        Boundaries(odyssey);
        SavedRanks();
        Selection();
        Console.WriteLine($"{checks:N0} checks, {failures:N0} failures.");
        return failures == 0 ? 0 : 1;
    }
}
