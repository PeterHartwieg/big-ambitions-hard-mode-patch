# HART. Mod Pack Patch changelog

## 0.6.0 (25 December 2026)

- New button: **Put back my settings from before the series settings**. **Apply HART series settings** now records what each option held before it changes it, and this button puts those values back, including for mods that aren't loaded. An option you changed yourself afterwards is left alone. Main menu only; restart the game afterwards. It can't undo a press made with 0.5.0, which kept no record.
- New button: **Compare my settings with the series**. It counts how many of the 74 series values you have and lists the differences in `Player.log`. It changes nothing and also works in a game.
- A series settings notice is no longer dropped because an earlier one is still on screen.

Peter approved shipping 0.6.0 on 25 December 2026 without independent in-game proof. So far there are only offline checks (core tests and `SettingsCheck`) and one in-game run by the change's own author, on the Mac test rig with Real Life Overhaul 0.45.0. The independent rig test is still pending, as a follow-up after 29 December 2026.

## 0.5.0 (22 October 2026), first Workshop release

- BizMan now shows RLO utility closure reasons, including pending internet installation, instead of only “temporarily closed”. This default-on display option leaves closure and billing rules unchanged; unsupported or unknown reasons keep the original message.
- First Workshop release as HART. Mod Pack Patch, the companion to HART. Mod Pack.
- Apply HART series settings enables Economy Expansion-inspired running costs on Real Life Overhaul: equipment and opening hours affect power and water; offices need internet and pay $150 per computer each game month.
- The series button explicitly switches off the former flat 2x/3x rent increase. Existing signed leases keep their stored rent; the rent multiplier remains a separate optional rule.

- New name: HART. Mod Pack Patch, formerly Hard Mode Patch. The DLL, the mod folder and the option IDs keep the old `HardModePatch` name, so settings and saves carry over.
- New button: **Apply HART series settings**. It sets the HART series values in this mod, HART. Thriving Rivals, Dynamic Rivals and Real Life Overhaul, writes each change to `Player.log`, skips and lists anything it can't find, and asks for a restart. It runs only when you press it, and only at the main menu. See `docs/series-settings.md` for every value.
- New toggle, on by default: **Prefill the custom game with the series settings**. The custom game screen opens with the series values (60 days a year, $0 starting money, tax 51%, rival attacks 150% and the rest); you can change any of them before starting.
- Real Life Overhaul 0.49.0 is reviewed and supported, and 0.45.0 stays supported. 0.41.1 is no longer accepted.
- Every Real Life Overhaul feature (factory diplomas, running costs, owner job pay, the hotel rule for "no home") now runs only on an RLO version this mod has reviewed. On any other version they switch off, with one line in `Player.log` and, if you use one of them or a save has diplomas to keep, one notice when a save loads; RLO runs as published. Running costs and owner job pay used to run on any RLO whose method names still matched.
- Under an RLO version it hasn't reviewed, the mod keeps a copy of your save's factory diploma courses and results and gives them back once a reviewed RLO is loaded; a course under way carries on where it stood, a week or less later. Before, RLO dropped them on its next save.
- Bakery's Help menu discovery and Hyperreal's street-lamp search moved to City Performance, which now owns every performance change. Their two options are gone from this mod; Bakery prices and the Hyperreal map-return fix stay here. Pair this version with City Performance 0.5.0.

Defaults: the indebted start, rent, happiness, owner job pay, running costs and factory diplomas stay off until you turn them on or press the button. The patches for other mods stay on, and only act when those mods are installed.

Checked: 170 core tests plus the full hook, scenario, factory, cost, compatibility, RLO gate and settings suite. Native Windows checks cover billing and utility closure descriptions; staffed-business balance at series settings remains unassessed. See `docs/windows-rig3-2026-10-23.md`.

## Earlier versions

0.1.0 to 0.4.2 were local test builds for the HART series pack and were never published.

- 0.4.2: Bakery Help and Hyperreal lamp discovery handed to City Performance.
- 0.4.1 and the unreleased work after it: the standalone indebted start, rent, happiness and owner job pay rules, factory diplomas for RLO, running costs on RLO's utilities, the Hyperreal map-return fix and the hotel booking watch.
- 0.1.0 to 0.3.0: patches for Hardcore Ambitions, Meaningful Ambience, Bakery, Internet Cafe, Vending Machines and Empire Bank.
