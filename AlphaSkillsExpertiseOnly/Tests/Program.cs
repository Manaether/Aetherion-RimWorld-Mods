using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Xml.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using VSE;
using VSE.Passions;

static class Program
{
    static int checks;
    static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
        checks++;
    }

    static void Main(string[] args)
    {
        string game = Environment.GetEnvironmentVariable("RW_GAME") ?? @"C:\Program Files (x86)\Steam\steamapps\common\RimWorld";
        string workshop = Environment.GetEnvironmentVariable("RW_WS") ?? @"C:\Program Files (x86)\Steam\steamapps\workshop\content\294100";
        string[] paths = { game, Path.Combine(workshop, "2009463077/1.7/Assemblies"),
            Path.Combine(workshop, "3400246558/1.7/Assemblies") };
        AssemblyLoadContext.Default.Resolving += (ctx, name) =>
        {
            string file = paths.Select(p => Path.GetFullPath(Path.Combine(p, name.Name + ".dll"))).FirstOrDefault(File.Exists);
            return file == null ? null : ctx.LoadFromAssemblyPath(file);
        };
        Run(workshop, args.Length > 0 ? args[0] : null);
    }

    static ModContentPack Pack(string id)
    {
        var pack = (ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
        AccessTools.Field(typeof(ModContentPack), "packageIdInt").SetValue(pack, id);
        AccessTools.Field(typeof(ModContentPack), "packageIdPlayerFacingInt").SetValue(pack, id);
        return pack;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run(string workshop, string dll)
    {
        var defs = DefDatabase<PassionDef>.AllDefsListForReading;
        var alpha = Pack("sarg.alphaskills");
        var vanilla = Pack("vanillaexpanded.skills");
        void Read(string file, ModContentPack pack)
        {
            foreach (var e in XDocument.Load(file).Root.Elements("VSE.Passions.PassionDef"))
                defs.Add(new PassionDef {
                    defName = (string)e.Element("defName"), modContentPack = pack,
                    commonality = (float?)e.Element("commonality") ?? 1f,
                    learnRateFactor = (float?)e.Element("learnRateFactor") ?? 1f,
                    randomForBabies = (bool?)e.Element("randomForBabies") ?? false,
                    isBad = (bool?)e.Element("isBad") ?? false
                });
        }
        Read(Path.Combine(workshop, "3400246558/1.7/Defs/PassionDefs/Passions.xml"), vanilla);
        string root = Path.Combine(workshop, "3448953006/1.7");
        foreach (string file in Directory.GetFiles(root, "Passions*.xml", SearchOption.AllDirectories)) Read(file, alpha);
        int shipped = defs.Count(d => d.modContentPack == alpha);
        Check(shipped > 25, "Alpha Skills including DLC variants");
        var alphaAssembly = Assembly.LoadFrom(Path.Combine(root, "Assemblies/AlphaSkills.dll"));
        var fields = alphaAssembly.GetType("AlphaSkills.InternalDefOf", true).GetFields()
            .Where(f => f.FieldType == typeof(PassionDef)).ToList();
        Check(fields.Count > 0 && fields.All(f => defs.Any(d => d.defName == f.Name)), "Alpha Skills DLL references");
        var expertise = XDocument.Load(Path.Combine(root, "Defs/ExpertiseDefs/Expertise.xml")).Root.Elements().ToList();
        Check(expertise.Count >= 19, "expertise definitions");
        defs.Add(new PassionDef { defName = "FuturePassion", modContentPack = alpha, randomForBabies = true });
        var other = new PassionDef { defName = "AS_OtherMod", modContentPack = Pack("other.mod") };
        defs.Add(other);
        PassionDefOf.None = defs.Single(d => d.defName == "None");
        PassionDefOf.Minor = defs.Single(d => d.defName == "Minor");
        PassionDefOf.Major = defs.Single(d => d.defName == "Major");
        var before = PassionManager.Passions.ToArray();
        SkillsMod.Settings = new SkillsModSettings();
        var weights = SkillsMod.Settings.PassionCommonalities;
        foreach (var d in defs) weights[d.defName] = d.commonality = 2f;
        if (dll != null)
        {
            var type = Assembly.LoadFrom(Path.GetFullPath(dll)).GetType("Aetherion.AlphaSkillsExpertiseOnly.Startup", true);
            Check(type.IsDefined(typeof(StaticConstructorOnStartup), false), "automatic startup");
            RuntimeHelpers.RunClassConstructor(type.TypeHandle);
        }
        Check(defs.Where(d => d.modContentPack == alpha).All(d => d.commonality == 0 && !d.randomForBabies),
            "Alpha passions must be excluded at startup");
        var apply = AccessTools.Method(typeof(SkillsMod), "ApplySettings");
        apply.Invoke(null, null);
        Check(defs.Where(d => d.modContentPack == alpha).All(d => d.commonality == 0), "settings reapplication");
        Check(defs.Where(d => d.modContentPack != alpha).All(d => d.commonality == 2), "other mods and VSE");
        Check(weights.Values.All(w => w == 2), "saved preferences intact");
        Check(before.SequenceEqual(PassionManager.Passions), "save indices intact");
        Rand.PushState(742);
        try
        {
            foreach (var choices in new[] { defs.AsEnumerable(), defs.Where(d => !d.isBad), defs.Where(d => d.randomForBabies) })
            {
                var draws = Enumerable.Range(0, 1000).Select(_ => choices.RandomElementByWeight(d => d.commonality));
                Check(draws.All(d => d != null && d.modContentPack != alpha), "weighted draws exclude Alpha");
            }
        }
        finally { Rand.PopState(); }
        foreach (PassionDef d in before)
        {
            Check(PassionManager.PassionToDef((Passion)d.index) == d, "existing passions resolve");
            foreach (int offset in new[] { -1, 1 })
                Check(PassionManager.PassionToDef(PassionUtilities.ChangePassion((Passion)d.index, offset)).modContentPack != alpha,
                    "cycle skips Alpha in either direction");
        }
        foreach (var d in defs.Where(d => d.modContentPack != alpha)) weights[d.defName] = 0;
        apply.Invoke(null, null);
        Check(PassionDefOf.Minor.commonality > 0, "safe fallback when all regular weights are disabled");
        SkillsMod.Settings.GrowthMomentRandomPassionsChance = 100;
        // A missing guard would try to dereference this null letter when there are no eligible passions.
        VSE_ChoiceLetter_GrowthMoment_MakeChoices_Patch.AddRandomBadPassion(null, null);
        Check(defs.All(d => !d.randomForBabies || d.commonality == 0), "empty growth pool handled");
        weights["VSE_Apathy"] = 0.25f;
        weights["Major"] = 1;
        apply.Invoke(null, null);
        Check(PassionDefOf.Minor.commonality == 0 && defs.Any(d => d.randomForBabies && d.commonality == 0.25f),
            "restoring valid VSE settings");
        Console.WriteLine($"Passed {checks} checks with {shipped} Alpha passion definitions and {expertise.Count} expertises.");
    }
}
