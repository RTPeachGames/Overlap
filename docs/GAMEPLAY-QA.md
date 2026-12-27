# Gameplay verification and balance experiments

> The [arcade playtest and Web build](ARCADE.md) supersede the player instructions and timing below. This earlier record remains available for comparison.

Run from the repository root. The CLI compiles the actual [simulation](../Overlap/Assets/Simulation) and two plain C# helpers from the Editor test assembly. It needs the .NET 10 SDK and no Unity installation or external package. Keep outputs below ignored `Temp/`.

## Seed batch

```sh
dotnet run --project scripts/qa -c Release --artifacts-path Temp/qa-build -- 0 64
```

All six positional arguments are optional. Supply preceding values to change later ones.

| Argument | Default | Meaning |
| --- | ---: | --- |
| First seed | 0 | Unsigned 32-bit, no wraparound |
| Count | 64 | Consecutive seeds, each tested at all five authored stages |
| Limit | 220 | 1–10,000 player ticks per stage, each 100 ms |
| Delay | 2 | 0–10,000 ticks between the delayed runner's decision and press |
| Focus tick | 0 | 0 disables, otherwise request once at this stage-relative tick through the limit |
| Last move ms | 650 | Override only stage 5's piece movement period, 500–700 |

For example, compare `0 64 220 2 0 550` against the defaults to vary the final speed alone. Repeat with `0 64 220 2 30 550` to spend Focus on tick 30. Settings affect only these runs. Use `0 1 124` to exercise a deadline that excludes seed zero's first possible stage 1 goal at 125. Exit 3 flags any impossible pattern within the deadline after finishing the batch. Bot deaths and timeouts on reachable patterns are measurements. An internal simulation failure exits 1 and reports the seed and stage. Invalid numeric ranges exit 2.

Each run prints its own `Temp/seeds-*` directory. In `attempts.csv` group by stage and policy. Count clear, death and timeout separately. Count impossible patterns once per seed and stage. Check `edge` (3 or 6), the actual speed and `repaired` before comparing groups. Keep the CSV with its traces. Each miss and the first seed's successful runs include a relative `trace` filename. Impossible patterns also retain a full idle-runner timeline as `SEED-STAGE-pattern.txt`. To inspect a saved miss, set OUT to the printed directory and run

```sh
dotnet run --project scripts/qa -c Release --artifacts-path Temp/qa-build -- --replay "$OUT/0-5-Delayed.txt"
```

This plays the [v6 trace](GRID.md#reproduce-a-run) from tick zero, checks that the simulation consumed the full recording and prints the final state. A timeout is a measurement cutoff and can leave the simulation Active. Subtract `start_tick` from the replay tick to get attempt duration. Rerun the same arguments with the failing seed first and count 1 to reproduce its comparison. Keep the source revision with evidence.

## What the numbers mean

Each attempt uses normal stage-start witnesses for **earlier** stages. The target starts independently with identical RNG, carried resources and clock phase across policies. This avoids filtering out difficult later stages when a bot fails early. It does not estimate full-run survival. The shooter descends to row zero, sends leftward shots one row apart, and buffers each tap a tick early. All policies see the same shooter and Focus schedule.

- **Mash** taps each tick, entering left then alternating up and right.
- **Deliberate** samples the last board every two ticks, entering left, preferring up then right on visible support, otherwise waiting.
- **Delayed** makes the same decisions with a queue before the input buffer. Delay models response latency. Tap expiry starts at delivery. All three use ControlBuffer. None models the shooter missing a cue, physical device timing or pair communication.
- **Witness** plays the earliest route with foresight, verified by stepping the actual simulation. It provides a feasibility check only.

[GoalWindows](../Overlap/Assets/Tests/Simulation/GoalWindows.cs) follows each reachable piece unit from tick to tick. Waiting carries that unit. From its new cell, try all four directions using the current ride then oldest support tie break. Spawn is always available by waiting there, including after any reset. Drops can be discarded because waiting at spawn preserves at least the same recovery options. Pickups never affect piece motion. A goal ends that path. The probe stays at spawn so alternatives can finish later on the same timeline.

`first_goal` is the earliest reachable finish tick. `goal_ticks` counts distinct legal finish ticks and `longest_window` counts the longest consecutive run of them. Different routes can contribute adjacent ticks. These are finish opportunities, not a single player's reaction allowance. Zero opportunities means **impossible_by_limit** for this precise shooter and Focus pattern within the deadline. Other shots or more time may work. A **valid_miss** has a verified winning route. The game's own restricted search may repair a playable draft. The batch tests the board actually served and reports repairs independently.

Steps, blocked moves, resets, shots, slowed player ticks and stock before/after include only the target stage. Shots count launched pieces. A fatal carry can end the tick before the shooter fires. Ending stock includes any clear grant. Stage-local RunScore applies knot credits and rescue penalties before sampling the clear. Default Second Chance is off. Adjusted milliseconds assume 100 ms per player tick, even during Focus. Actual wall time, pauses and device timing require a live session.

## Reference measurement

Replay v6, seeds 0–127, default settings, 220 ticks, Focus off and a two-tick delay. All 640 stage starts produced an earliest route that replayed. None required repair. Bot misses comprised 407 timeouts and 66 deaths. Running the same batch again produced byte-identical CSV and traces.

| Stage | Interior columns | Mash clears | Deliberate clears | Delayed clears | Median first possible tick |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 5 | 121 | 104 | 99 | 145 |
| 2 | 5 | 114 | 89 | 87 | 146.5 |
| 3 | 5 | 124 | 95 | 90 | 148 |
| 4 | 11 | 95 | 93 | 99 | 166 |
| 5 | 11 | 110 | 108 | 19 | 165 |

The delayed runner cleared six more seeds than deliberate on stage 4, then 89 fewer on stage 5. Check the timing of transfers on that final stage with real pairs. The shared shooter is precisely timed, and even mashing follows a fixed pattern. Avoid treating these rates as human targets.

## CI after licensing setup

Use two scoped jobs on a clean revision. Keep both local until the lead provisions CI. No credentials or activation steps belong in the repository.

1. For simulation, test or harness changes, run the default CLI batch above. Require exit 0. Review clear rates by policy and arena before accepting a balance change. Retain the CSV and text replays even on failure.
2. For Unity project, test or smoke script changes, use a trusted graphics-capable Mac runner with the [pinned Editor and packages](DEVELOPMENT.md#first-setup), approved terms and a working license managed by the lead. Run `python3 scripts/smoke.py --gameplay`. Keep sign-in material outside the workspace and unavailable to untrusted jobs. Do not run licensed jobs on unreviewed external code.
3. Require the smoke cases and all expected fixture groups in passing NUnit XML. Inspect logs for compile, import, package and runtime errors. Retain `results.xml`, `EditMode.xml`, `PlayMode.xml`, reviewed logs and both PNGs from the printed smoke directory in private job artifacts through review, including partial evidence on failure. Exclude project copies, caches and license data. Never publish raw Editor logs.
4. Edit Mode covers timing, input expiry, cooldown, pickups, Focus clocks, capped milestones, rescue, swaps, restart, expansion and the reachability boundary. Play Mode exercises simulated devices and Game scene adapters. The reload fixture advances seed zero synchronously, captures narrow and expanded camera views at tick 80 of stages 2 and 4 with the same role assignment, ends the paused run and reloads Game additively. Inspect both images for clipping, legibility and visible actors. These camera renders omit overlay UI.

## Required couch co-op gate

Before approving tuning or release, observe two people playing together from Opening Screen. Follow the [manual route](GRID.md#check), including shared keyboard and paired pads, both roles, repeated swaps, both widths, Escape, R from pause and Space retry from results. Check that the pair can coordinate shots, see the cooldown, predict carries, decide on knots, notice Focus and understand rewards. Collect reactions to pressure and recovery after expansion. Record build revision, devices, both seat assignments, delays noticed, elapsed and adjusted times, misses and replay text. Save HUD captures with the playtest notes. Keep the gate open until the lead reviews the pair's feedback. No bot score, screenshot or automated test approves the balance.
