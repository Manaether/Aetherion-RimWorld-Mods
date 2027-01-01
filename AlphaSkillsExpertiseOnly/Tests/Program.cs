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
                    learnRateFactorOther = (float?)e.Element("learnRateFactorOther") ?? 1f,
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
        var critical = defs.Single(d => d.defName == "VSE_Critical");
        var apathy = defs.Single(d => d.defName == "VSE_Apathy");
        var natural = defs.Single(d => d.defName == "VSE_Natural");
        var allowed = new[] { PassionDefOf.None, PassionDefOf.Minor, PassionDefOf.Major, critical };
        PassionDefOf.None.passionToIncreaseTo = PassionDefOf.Minor;
        PassionDefOf.Minor.passionToIncreaseTo = PassionDefOf.Major;
        PassionDefOf.Major.passionToIncreaseTo = critical;
        apathy.passionToIncreaseTo = PassionDefOf.None;
        natural.passionToIncreaseTo = PassionDefOf.Major;
        other.passionToIncreaseTo = natural;
        Check(critical.IsCritical && critical.commonality == 0.25f, "VSE Critical definition and default");
        SkillsMod.Settings = new SkillsModSettings();
        var weights = SkillsMod.Settings.PassionCommonalities;
        foreach (var d in defs) weights[d.defName] = d.commonality = 2f;
        weights[apathy.defName] = apathy.commonality = 0.5f;
        weights[natural.defName] = natural.commonality = 0f;
        weights[critical.defName] = critical.commonality = 0f;
        if (dll != null)
        {
            var type = Assembly.LoadFrom(Path.GetFullPath(dll)).GetType("Aetherion.AlphaSkillsExpertiseOnly.Startup", true);
            Check(type.IsDefined(typeof(StaticConstructorOnStartup), false), "automatic startup");
            RuntimeHelpers.RunClassConstructor(type.TypeHandle);
        }
        Check(defs.Except(allowed).All(d => d.commonality == 0 && !d.randomForBabies),
            "Only vanilla and Critical passions may spawn at startup");
        Check(critical.commonality == 0.25f, "Disabled Critical restored to the VSE default at startup");
        var apply = AccessTools.Method(typeof(SkillsMod), "ApplySettings");
        apply.Invoke(null, null);
        Check(defs.Except(allowed).All(d => d.commonality == 0), "Forbidden weights remain disabled after settings reapplication");
        Check(critical.commonality == 0.25f, "Disabled Critical restored after settings reapplication");
        Check(allowed.Where(d => d != critical).All(d => d.commonality == 2), "Vanilla preferences apply");
        Check(weights[apathy.defName] == 0.5f && weights[natural.defName] == 0f &&
            weights[critical.defName] == 0f && weights[other.defName] == 2f, "Saved preferences remain intact");
        Check(before.SequenceEqual(PassionManager.Passions), "Save indices remain intact");
        weights[critical.defName] = 0.75f;
        apply.Invoke(null, null);
        Check(critical.commonality == 0.75f, "Positive custom Critical weight is respected");
        Rand.PushState(742);
        try
        {
            foreach (var choices in new[] { defs.AsEnumerable(), defs.Where(d => !d.isBad), defs.Where(d => !d.isBad && !d.IsCritical) })
            {
                var draws = Enumerable.Range(0, 1000).Select(_ => choices.RandomElementByWeight(d => d.commonality)).ToArray();
                Check(draws.All(allowed.Contains), "Generation rolls respect the allowlist");
                Check(draws.Contains(critical) == choices.Contains(critical), "Critical rolls respect the native generation filter");
            }
        }
        finally { Rand.PopState(); }
        foreach (PassionDef d in before)
        {
            Check(PassionManager.PassionToDef((Passion)d.index) == d, "Existing passions still resolve");
            foreach (int offset in new[] { -1, 1 })
                Check(allowed.Contains(PassionManager.PassionToDef(PassionUtilities.ChangePassion((Passion)d.index, offset))),
                    "Cycle skips every excluded passion in either direction");
        }
        foreach (var d in allowed)
            foreach (int offset in new[] { -1, 1 })
            {
                int next = (Array.IndexOf(allowed, d) + offset + allowed.Length) % allowed.Length;
                Check(PassionUtilities.ChangePassion((Passion)d.index, offset) == (Passion)allowed[next].index,
                    "Allowed passions cycle in native learn-rate order, including Critical");
            }
        Check(VSE_ChoiceLetter_GrowthMoment_MakeChoices_Patch.ChooseIncrementedPassion(Passion.Major) == (Passion)critical.index,
            "Growth can still upgrade Major to Critical");
        Check(VSE_ChoiceLetter_GrowthMoment_MakeChoices_Patch.ChooseIncrementedPassion((Passion)other.index) == Passion.Major,
            "Growth falls back to Major when an old passion would be upgraded to an excluded one");
        foreach (var d in defs) weights[d.defName] = 0;
        apply.Invoke(null, null);
        Check(PassionDefOf.Minor.commonality == 1f && critical.commonality == 0.25f,
            "Generation retains an eligible regular weight even after rolling a Critical passion");
        SkillsMod.Settings.GrowthMomentRandomPassionsChance = 100;
        // A missing guard would try to dereference this null letter when there are no eligible passions.
        VSE_ChoiceLetter_GrowthMoment_MakeChoices_Patch.AddRandomBadPassion(null, null);
        Check(defs.All(d => !d.randomForBabies || d.commonality == 0), "Empty growth pool handled");
        weights[apathy.defName] = 0.25f;
        weights[PassionDefOf.Major.defName] = 1f;
        apply.Invoke(null, null);
        Check(PassionDefOf.Minor.commonality == 0 && apathy.commonality == 0 && PassionDefOf.Major.commonality == 1f,
            "An eligible Major weight disables the fallback without allowing Apathy");
        Console.WriteLine($"Passed {checks} checks with {shipped} Alpha passion definitions and {expertise.Count} expertises.");
    }
}
