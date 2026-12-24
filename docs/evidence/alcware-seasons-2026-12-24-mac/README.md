# Alcware Seasons and RLO calendar · Mac rig evidence

**Verdict: passed.** The before build reproduced the calendar mismatch. The after build followed RLO through winter, the day 4 option changes, the day 11 reload and the day 12 spring boundary.

## Setup

This independent `rig_test` session ran on 24 December 2026 using Codex GPT-6.2 Sol with high reasoning effort on the isolated `agentmac` rig, an Apple M1 Pro MacBook Pro running macOS 26.5.2 (arm64). The Mac rig checkout was `f0b2067`. The detached HART. Mode Patch worktree was at `9d8e24909eb677bbc22b5b58ac3a6c7db399c24e` (the expected head). `src/` and `Core/` matched `f3dba58`. The flows used the same `FT ft-f9 v1` save copy from the isolated Mac profile, with a 60-day year. Every step, other staged DLL and retained installed package was the same in both runs. The runner staged the selected set with the installed Food Trucks bridge and rig addons. The staged Real Life Overhaul build was 0.45.0.

| Input | SHA-256 |
| --- | --- |
| Before HART. Mode Patch (`36e8eec`) | `44374fae1608f9a1f87674b202e67afe0972815d3b17d0d4581e45d0f273c2ab` |
| After HART. Mode Patch (`f3dba58`) | `2b201b0560f6c947520720bf15ed0e9e9698b74a3642cb08ded6415d9bc64062` |
| Real Life Overhaul 0.45.0 | `2f360a365cf7915f012cd62f4fd06214ef5cdaa0498331e05a7c831a3c20ab32` |
| Alcware Seasons | `d56a88d2c5aff831e03bdbe9661d86434a16db12edaadf9c351f044ac637077d` |
| HART. Mode Patch's `0Harmony.dll` | `7b9e756306fa3d7620e02a857c8927a6ab04973f9bd8a77d3866700a6deac55c` |
| Locally built `SeasonsProbe.dll` | `48bdbac913802ba2b1e303f89e4fac035ed21dc002446c236c8494e340e270ff` |
| `FT ft-f9 v1.hsg` | `073eab89d66ca8ba7c584130406864473bef7b4ddc46fb61029988a52f8ef13d` |

From the detached worktree, with `build/game-dlls` copied from the local build and `inputs/0Harmony.dll` copied to `build/deps/0Harmony.dll`:

```sh
export PATH="/opt/homebrew/bin:$PATH"
python3 tools/SeasonsRig/make-flows.py --before "$INPUTS/before.dll" \
  --after "$INPUTS/after.dll" --rlo "$INPUTS/rlo45.dll" \
  --alcware "$INPUTS/AlcwareSeasons.dll" --out "$FLOWS"
```

From the rig checkout with `BA_BRIDGE_TOOLS` set to the sibling Food Trucks `tools` directory and Homebrew .NET 10.0.400 first on `PATH`:

```sh
python3 scripts/mac-agent flow check "$FLOWS/before.json" "$FLOWS/after.json" \
  --fixture 'FT ft-f9 v1'
python3 scripts/mac-agent flow run "$FLOWS/before.json" --fixture 'FT ft-f9 v1' \
  --evidence "$RAW/before-01" --lease-wait 3600
python3 scripts/mac-agent flow run "$FLOWS/after.json" --fixture 'FT ft-f9 v1' \
  --evidence "$RAW/after-01" --lease-wait 3600
python3 scripts/mac-agent lock status
```

`flow check` accepted both documents. The lease wait applied only to acquisition. The runs used the supplied step settings. Log line numbers refer to each archived `Player.log`. JPGs are conversions of the rig's original combined game/UI captures.

## Gameplay results

Demand figures below are Alcware's live coffee and ice cream ratios, in that order. The base ratios were `0.900 / 0.350` in both runs. The probe called RLO's own `GameCalendar.SeasonOf(day)` for each observation. The extracts also include RLO's own city and weather log lines. At some midnights the probe sampled the previous day's badge for a few game minutes before the badge updated. The table records the settled badge and the snow particle states sampled with that badge.

| Game day | RLO readback in both runs | Before badge · demand · snow | After badge · demand · snow |
| --- | --- | --- | --- |
| 3 | Winter | Spring [3/15] · 0.900/0.350 · false (`622`) | Winter [7/15] · 0.990/0.280 · false/true (`951`) |
| 4 | Winter | Spring [4/15] · 0.900/0.350 · false (`1053`) | Winter [8/15] · 0.990/0.280 · false/true (`1203`) |
| 5 | Winter | Spring [5/15] · 0.900/0.350 · false (`1218`) | Winter [9/15] · 0.990/0.280 · true/false (`1358`) |
| 6 | Winter | Spring [6/15] · 0.900/0.350 · false (`1394`) | Winter [10/15] · 0.990/0.280 · false (`1574`) |
| 7 | Winter | Spring [7/15] · 0.900/0.350 · false (`1782`) | Winter [11/15] · 0.990/0.280 · true/false (`1769`) |
| 8 | Winter | Spring [8/15] · 0.900/0.350 · false (`1967`) | Winter [12/15] · 0.990/0.280 · false (`1904`) |
| 9 | Winter | Spring [9/15] · 0.900/0.350 · false (`2229`) | Winter [13/15] · 0.990/0.280 · false (`2074`) |
| 10 | Winter | Spring [10/15] · 0.900/0.350 · false (`2384`) | Winter [14/15] · 0.990/0.280 · false/true (`2376`) |
| 11 | Winter | Spring [11/15] · 0.900/0.350 · false (`2771`) | Winter [15/15] · 0.990/0.280 · true/false (`2747`) |
| 12 | Spring | Spring [12/15] · 0.900/0.350 · false (`3239`) | Spring [1/15] · 0.900/0.350 · false (`3086`) |

- **Day 3, forced rain.** The weather op confirmed `rain`, override on and intensity `1.0` in both runs. In the before log the badge showed `Spring [3/15]`, demand stayed at base and Alcware's snow emitter stayed off. After showed `Winter [7/15]`, winter demand and snow particles playing at 06:00. At 06:20 the probe also logged the transition back to snow off by the time the rain was cleared. The day 3 JPGs are heavily corrupted in the 3D view. The logs establish particle state and the readable badge establishes the season; the images cannot establish what the snow looked like.
- **Day 4, option.** The before build did not register `seasons_follow_rlo` and logged `no option to switch` twice. After registered it with default on. The probe triggered the registered callback at the 10:00 and 12:00 thresholds. The settled readback at 10:14 was `Spring [4/15]`, `0.900 / 0.350`, snow off. At 12:12 it was `Winter [8/15]`, `0.990 / 0.280`, snow on. RLO stayed in winter. The 13:00 captures show the badge after both attempts.
- **Day 11, save and reload.** Both flows saved and reloaded the checkpoint at 12:00. The before build returned to `Spring [11/15]` with base demand (before log 2771 and 2827). After returned to `Winter [15/15]` with winter demand (after log 2747 and 2797). The probe logged the same Alcware calendar save string in both runs. The day 11 JPGs were taken just before saving.
- **Day 12, spring boundary.** RLO reported spring in both runs. Before continued to `Spring [12/15]`, giving the same season by coincidence and the wrong day within it. After changed to `Spring [1/15]` with base demand and the snow emitter off. Both day 12 captures were taken at 08:00 after the reload and day change.

## Flow report and cleanup

| Attempt | Runner final status | Calendar verdict | Cleanup |
| --- | --- | --- | --- |
| `before-01` | `PASS`, exit 0. 23 passed steps, 4 notes, final log gate passed. | Red. Spring throughout RLO winter. | Player stopped, 29 DLL hashes and the install receipt restored, fixture hash unchanged, lease released. |
| `after-01` | `PASS`, exit 0. 23 passed steps, 4 notes, final log gate passed. | Green. Correct winter count, callback response, reload and spring boundary. | Player stopped, 29 DLL hashes and the install receipt restored, fixture hash unchanged, lease released. |

These were the only live attempts. There were no failed or repeated runs. The flow reports record cleanup success. A separate readback after each run matched all original DLL hashes and the original install receipt, and `lock status` returned `held: false`, `pending: 0`. The runner's checkpoint files were retained as part of the rig's documented save behavior. No HardModePatch errors, exceptions or SeasonsProbe failures appeared in either `Player.log`. Both logs contain missing asset bundle warnings with `FileNotFoundException` for Bakery and PolyModsHyperreal. Both runs completed with these messages.

## Coverage limits

The fixture started on day 3. The session did not cover day 1, a real click on the Mods page, another RLO build, other year lengths or other seasonal effects such as clothing. The probe invoked the registered option callback, and demand was read from the live ratios for two items. The captures show some duplicate, stale HUD badges and 3D rendering artifacts. The badge directly under the clock and the settled probe values were used; snow is verified through the particle state in `Player.log`.
