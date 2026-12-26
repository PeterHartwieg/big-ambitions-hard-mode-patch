# HART. Mod Pack Patch (`HardModePatch`)

Runtime Harmony patches for Big Ambitions Workshop mods. Read `docs/plan.md` before changing patch behavior, `docs/performance-ownership.md` for the City Performance split, and `docs/rlo-compatibility.md` for RLO updates.

## Commands
- Build: `tools/build.sh`
- Core tests: `dotnet test tests/HardModePatch.Core.Tests.csproj`
- Offline checks: `tools/check-all.sh <targetsDir> <unreviewedRloDll> <dynamicRivalsDll> <rivalBalanceDll>`
- Package: `tools/package.sh` (Workshop copy in `workshop/WORKSHOP.md`, notes in `CHANGELOG.md`)

## Constraints
- Ownership: City Performance owns performance/diagnostics (including Harmony perf fixes, Bakery Help discovery, and Hyperreal lamp discovery); this mod owns cross-mod compatibility, economy/balance, Bakery prices, and Hyperreal map-return. Preserve legacy conflict refusal. Non-Harmony fixes for other mods go upstream.
- Never commit game DLLs, Harmony, other authors' mod DLLs, or decompiled code; reference target methods by name only.
- Keep pure logic in `Core/` (no game/Unity refs) with unit tests. Use one `ITargetPatch` file per target mod in `src/`, listing every touched method in `ResolveHooks`.
- Target/RLO updates: RLO features run only on reviewed hashes (`Core/Targets.cs`, `src/RloGate.cs`). Diff updated target code against the reviewed version and run `tools/check-all.sh` before adding a hash prefix (and add a review row to `docs/rlo-compatibility.md` for RLO).
- Every behavior change gets an option defaulting to the hard value with an English label in `config/Locales/en.json`. Keep `Core/SeriesSettings.cs` and `tools/export-series-settings.ps1` in sync (`tools/SettingsCheck` enforces parity).
- Keep implemented and planned patches separate in `README.md`; don't mark behavior as in-game tested without running it in a save.
