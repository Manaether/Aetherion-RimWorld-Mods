# Core mastery verification

## Offline

Run `pwsh -File Tests/Run.ps1` from the mod directory with .NET 10 SDK. For custom paths, pass -RimWorldDir, -Workshop, -HarmonyDir or -OdysseyDir. The test executable loads the installed assemblies in its own process. It resolves legacy Unity module references to RimWorld 1.7’s UnityStubs. No game installation, config or save is written. The optional -Baseline switch deliberately omits the patches and should fail the new rules.

The reference run passed 56,648 checks using RimWorld 1.7.5041 rev1065 and Mana Odyssey 1.0.5.1. The isolated suite exercises 524 base XML spell IDs and tiers, 18 permanent stages and six stored ranks (0–5) against the original CanLearn method. It uses minimal reachable tree nodes with sufficient points to isolate rank requirements. Additional fixtures check prices, prerequisites, books, borrowed refinement, grants, the forge, passive stacking, cached mastery bonuses, the tree the independent settings, and three cast entry points. Unspawned pawns stop before map effects. The matrix alone cannot establish combat outcomes.

## Entry-screen probe

Use only a disposable copy of the game with a separate -savedatafolder and isolated mod list. Build the projects as above. Copy only `Tests/Probe/bin/Release/Aetherion.MasteryProbe.dll` next to the rebalance DLL in that test copy. Add `-AetherionMasteryProbe` to the launch arguments. The entry-screen check writes mastery-probe.log inside that profile. A successful report ends with COMPLETE. Keep the probe out of all packages, normal installations and multiplayer sessions.

With Harmony, Core, all official expansions, Mana Odyssey and this mod loaded, the probe exercised a temporary core and the real Mana Bolt definition and tree. Eleven checks passed. They cover the purchase refusal at Black, the book reason, the panel state, the temporary stage loan, Red eligibility, the learned and usable label, suppression of the pierce bonus and its restoration at Orange. The last three checks cover both Sproutling cast paths, the same Adept spell copied by its owner, and a dormant book rank learned outside the normal path. The test builds native panel data without rendering or clicking the panel. It opens no colony.

## Remaining playtests

- Load a copy of a real older save with an over-ranked mage. Compare a manual and automatic shot through a row of targets at Black, Red and Orange. Save, reload and verify rank and point totals.
- Test a previously summoned companion, a new Sproutling before and after Red, a borrowed spell, a forged spell, Shadow Keep, a charged artefact and a divine cast at stage 17.
- Check the French interface at narrow UI scales. The French probe verified the local refusal and rank label. The underlying core color names follow Mana Odyssey’s own translations. Compare clients on three independent factions with a shared mod list. Exercise reconnects and different map speeds. Keep networking changes in MPCompat.
