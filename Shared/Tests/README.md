# Mana Odyssey module checks

Run each module’s Tests/Run.ps1 from a full source checkout using PowerShell and .NET 10. Standard Steam paths are the default. Override with -RimWorldDir, -Workshop, -HarmonyDir or -OdysseyDir. The test runner loads the installed assemblies and only the module under test. The -Baseline switch deliberately omits its patches.

## Offline coverage

- Core Mastery uses 524 spell definitions, all 18 permanent core stages and six stored ranks plus book, forge, transition, UI, settings and casting checks.
- Combat exercises damage isolation, pierce ceilings and optional range limits.
- Resources covers normal and variant yields, repeat prevention, timers, cancellation and a Verse XML timer round trip. Actual map placement needs a live test.
- Healing Sap exercises scaled nutrition across all ranks and multiple potency values, zero gain, vanilla feeding, Sproutling treatment, injury age, delayed effects and payment recognition. It does not simulate a complete live mana-paid job.
- Colony Autocast checks the five installed XML profiles, including Cheer, plus effect eligibility, urgency, budget, work and order restrictions, patient guards and delayed impact checks. It does not simulate a complete live colony.

## Combined startup and settings verification

The initial 0.2.0 check with RimWorld 1.7.5041 rev1065, Harmony, all official expansions and Mana Odyssey 1.0.5.1 loaded all five modules in a separate test copy and profile. The English run drew five distinct settings panels and saved different options. A second launch in French verified each persisted value, isolated Core Mastery disablement, the four eligible support spell definitions and a real 73% Novice damage calculation. The game enumerated the base Timber Harvest and Healing Sap definitions plus three variants each. The native mastery entry-screen checks passed with all modules loaded. This tests UI methods offscreen, without clicking controls. The 0.2.1 probe also expects Cheer and the base food setting. Repeat the two launches before claiming those UI changes verified.

To reproduce, build ModuleProbe.csproj, copy only Aetherion.ModuleProbe.dll into the test Core Mastery Assemblies folder and launch the isolated game with -AetherionModulesProbe and a new -savedatafolder. This writes test settings. Use a disposable profile only. On the second launch also pass -AetherionModulesReload. The reports module-probe.log and module-reload.log should end in COMPLETE. Keep all probes out of the playable ZIP.

Playtesting still needs actual raids, colony jobs, a save and reload of a complete colony, and three independent multiplayer factions. MPCompat owns any host authorization, synchronization, clock or transfer fixes. No such changes are bundled here.
