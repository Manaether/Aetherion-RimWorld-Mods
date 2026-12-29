# Mana Odyssey module checks

Run each module’s Tests/Run.ps1 from a full source checkout using PowerShell and .NET 10. Standard Steam paths are the default. Override with -RimWorldDir, -Workshop, -HarmonyDir or -OdysseyDir. The test runner loads the installed assemblies and only the module under test. The -Baseline switch deliberately omits its patches.

## Offline coverage

- Core Mastery uses 524 spell definitions, all 18 permanent core stages and six stored ranks plus book, forge, transition, UI, settings and casting checks.
- Spell Balance 0.3.0 runs the Combat, Timber, Healing Sap, farming, engineering, wound-care and recreation tests in one process. Its 278 checks include low and high power, variants, opt-outs, slider activation, damage isolation, timers, native XML effects, spoilage across stack splits and merges, and a save round trip. Actual map placement, long-term colony output and full mana-paid jobs still need playtesting.

## Combined startup and settings verification

Run the isolated entry-screen probe with Harmony, the official expansions, Mana Odyssey 1.0.5.1, Core Mastery 0.2.0 and Spell Balance 0.3.0. The English pass draws both settings pages, including six Spell Balance tabs. The second launch uses French (Français) and verifies saved settings, disabled Core Mastery, configured Novice damage, adjusted Ripen, Jumpstart, Cheer and localized spell summary output. The probe draws controls offscreen and writes settings through the mod API. It does not click controls or simulate a live colony.

To reproduce, build ModuleProbe.csproj, copy only Aetherion.ModuleProbe.dll into the test Core Mastery Assemblies folder and launch the isolated game with -AetherionModulesProbe and a new -savedatafolder. This writes test settings. Use a disposable profile only. For the second launch select French (Français) in the isolated profile and pass -AetherionModulesReload. The reports module-probe.log and module-reload.log should end in COMPLETE. Keep all probes out of the playable ZIP.

Playtesting still needs actual raids, colony jobs, a save and reload of a complete colony, and three independent multiplayer factions. MPCompat owns any host authorization, synchronization, clock or transfer fixes. No such changes are bundled here.
