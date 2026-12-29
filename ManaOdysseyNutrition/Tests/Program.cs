using Aetherion.ManaOdysseyRebalance.Nutrition;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

internal static class Program
{
    static int Main(string[] args)
    {
        if (args.Length != 3 && args.Length != 4)
            throw new ArgumentException("Expected RimWorld directory, Harmony assembly directory, Mana Odyssey directory, and optional patch DLL.");
        string[] paths = { args[0], args[1], Path.Combine(args[2], "Assemblies"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Assemblies") };
        AssemblyLoadContext.Default.Resolving += (ctx, name) =>
        {
            string file = paths.Select(p => Path.GetFullPath(Path.Combine(p, name.Name + ".dll"))).FirstOrDefault(File.Exists);
            return file == null ? null : ctx.LoadFromAssemblyPath(file);
        };
        // Mana Odyssey targets both versions. Resolve the legacy Unity references
        // to the same RimWorld 1.7 stubs used by the game in this test process.
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) => e.Name.StartsWith("UnityEngine.", StringComparison.Ordinal)
            ? Assembly.LoadFrom(Path.GetFullPath(Path.Combine(args[0], "UnityStubs.dll"))) : null;
        return Run(args);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Run(string[] args)
    {
        if (args.Length == 4)
        {
            var mod = Assembly.LoadFrom(Path.GetFullPath(args[3]));
            new HarmonyLib.Harmony("manaether.aetherion.masterytests").PatchAll(mod);
        }
        else Console.WriteLine("Running against the installed unpatched game assemblies.");
        int failures = 0, checks = 0;
        void Check(bool pass, string name)
        {
            checks++;
            if (!pass) { Console.Error.WriteLine("FAIL " + name); failures++; }
        }
        var settings = new ModuleSettings();
        settings.Activate();
        NutritionTests.Run(Check);
        UtilityTests.Run(Check);
        Aetherion.ManaOdysseyRebalance.Resources.TimberTests.Run(Check);
        EngineeringTests.Run(Check);
        AgricultureTests.Run(Check);
        CombatTests.Run(Check);
        settings.Activate();
        Console.WriteLine($"Spell Balance · {checks} checks, {failures} failures.");
        return failures == 0 ? 0 : 1;
    }
}
