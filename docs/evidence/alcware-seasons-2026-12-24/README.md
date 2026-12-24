# Alcware Seasons on RLO's calendar: test rig, 24 December 2026

Before: the season and demand contradict RLO's winter. After: they match it, day for day, through the change to spring.

**Who ran it.** The agent thread that implemented the change, not a `rig_test` session. A separate `rig_test` session repeated both flows on the Mac: [results](../alcware-seasons-2026-12-24-mac/README.md).

**Setup.** Windows agent rig (`agent1`), a disposable copy of the rig save `FT ft-f9 v1`, 60-day year, starting on day 3. RLO 0.45.0 (`2f360a365cf7915f`), Alcware - Seasons `d56a88d2c5aff831`. The two runs use the same steps and mods except for `HardModePatch.dll`:

| Run | Source | SHA-256 |
| --- | --- | --- |
| Before | `36e8eec` | `44374fae1608f9a1f87674b202e67afe0972815d3b17d0d4581e45d0f273c2ab` |
| After | `f3dba58` | `2b201b0560f6c947520720bf15ed0e9e9698b74a3642cb08ded6415d9bc64062` |

Rebuilding each commit gives the same hash.

| Check | Before | After |
| --- | --- | --- |
| Day 3, RLO winter: badge | `Spring [3/15]` | `Winter [7/15]` |
| Demand, coffee / ice cream (own ratio 0.900 / 0.350) | 0.900 / 0.350 | 0.990 / 0.280 |
| Storm set by the rig on day 3 | no snow | snow |
| Option on day 4 | not registered | registered, on by default |
| Switched off at 10:00 on day 4 | - | next reading (10:16): `Spring [4/15]`, 0.900 / 0.350, snow stops |
| Switched on at 12:00 on day 4 | - | next reading (12:15): `Winter [8/15]`, 0.990 / 0.280, snow |
| Badge count, days 3 to 11 | 3 to 11 of spring | 7 to 15 of winter, one a day |
| Save and reload on day 11 | `Spring [11/15]` | `Winter [15/15]`, 0.990 / 0.280 |
| Day 12, RLO spring | `Spring [12/15]` | `Spring [1/15]`, 0.900 / 0.350, snow stops |
| Alcware's saved calendar | unchanged | unchanged |

Day 11, before and after:

![Before: Spring 11/15, bare streets](before-day11.jpg)
![After: Winter 15/15, snow on the streets](after-day11.jpg)

Day 4 at 13:00, before and after (after the option was switched back on):

![Before: Spring 4/15](before-day04.jpg)
![After: Winter 8/15, snowing](after-day04.jpg)

Day 12, after: spring, streets clear, and RLO's forecast reads "a mild spring day".

![After: Spring 1/15](after-day12.jpg)

The live badge is the one under the date. The copies further left keep an old reading in both runs, so they are not from this change.

[before.log](before.log) and [after.log](after.log) hold the probe, RLO weather and season lines from each `Player.log`, with their line numbers. RLO's weather lines say Winter in both runs.

**Results.** The after run passed all 27 steps. The before run ended at step 25: the rig's bridge stopped answering on day 12, after every reading in the table had been logged, so it has no day 12 screenshot. An earlier after run ended the same way on day 3, when other programs were using nearly all of the PC's processor; it isn't used here. Neither log has an exception or an error from this mod.

**Not covered.**

- Day 1. The save starts on day 3, in the same RLO winter. `tools/SeasonsCheck` covers day 1 offline.
- Clicking the switch on the Mods page. The probe calls the option's own callback, as the page does.
- RLO 0.49.0, other year lengths, summer and autumn. Those were checked offline only.

**Repeat it.** `tools/SeasonsRig/make-flows.py` builds the probe and writes both flows; run each with the agent rig's `flow run`.
