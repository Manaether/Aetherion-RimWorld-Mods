# [AE] - Alpha Skills Expertise Only

Version 1.1.0 for RimWorld 1.7. Keep Harmony, Vanilla Expanded Framework, Vanilla Skills Expanded (VSE) and Alpha Skills enabled. Load this mod after Alpha Skills on the server and every client. In RimWebSort, sync the Aetherion Multiplayer list or install `manaether.aetherion.alphaskillsexpertiseonly` from Local Mods. Save the draft and restart RimWorld.

## What changes

- All 19 Alpha Skills expertises remain available under the usual VSE rules.
- Normal pawn generation, childhood growth and VSE cycling use None, Minor, Major and VSE Critical. Critical uses its default weight of 0.25 when disabled in VSE settings and uses any positive weight you set. VSE still applies its own rules for Critical generation.
- Existing pawns retain their passions and active/inactive effects. The mod leaves save IDs, definitions and settings files in place. Editors, developer commands and other mods that assign a passion directly can still do so.
- VSE's sliders still show saved preferences. Passion weights are overridden in memory at startup and when VSE applies settings. Keep the remaining VSE settings consistent across players. If every ordinary positive choice is disabled, Minor receives a runtime weight of 1 so VSE can still roll a passion. An empty growth pool skips the optional roll.

To restore the usual distribution, disable this add-on on all machines and restart. Keep Alpha Skills installed for existing saves.

## Offline verification

Build with .NET 10 from this folder. Set `RW_GAME` to the game directory and `RW_WS` to the Steam Workshop directory for app 294100 when using custom paths.

```powershell
dotnet build Source -c Release
dotnet run --project Tests -c Release -- "Assemblies/Aetherion.AlphaSkillsExpertiseOnly.dll"
```

The test uses the installed 1.7 assemblies and definitions in a separate process. It covers registry identity, weighted selections, growth rolls and upgrades, cycling and settings changes. It reads all DLC variants. Omit the DLL argument for the intentionally failing unpatched baseline.

Before continuing a campaign, test a copy of the save with the same mod list on both peers. Check recruitment, a growth moment, an existing Alpha passion, expertise selection and reconnecting. Live multiplayer and save reload remain unverified.
