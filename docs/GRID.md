# Overlap grid and replay v9

The rules live in `Overlap/Assets/Simulation`. The assembly has no Unity references. One `GridSimulation` covers one Game or Tutorial scene, including level changes. The seed, stage sequence, Focus settings and inputs determine the entire run. See the [jam trace](investigation/ARCHITECTURE.md) for the source measurements and [migration](investigation/MIGRATION.md) for the observed overlap.

## Reproduce a run

In Play Mode, read `TetrisRoot.Recording.ToString()` on the live component. After scene unload, `TetrisRoot.LastRecording` holds the previous recording in memory until the next unload or domain reload. Copy the text before leaving Play Mode. There is no automatic file write. Live scenes seed from the system tick counter once. For a known seed or a test, construct the simulation directly.

```csharp
using Overlap.Simulation;

var replay = Replay.Parse("Overlap 6 0 0 21 2 30 50 150\nStages 1 0 0 4\nSRPZH 700 20 1 0\n10 80\n");
var game = replay.CreateGame();
foreach (var input in replay.Inputs())
{
    game.Step(input);
    // Inspect game.Events in order here. Step clears the previous tick's list.
}
```

The example fires right on tick 10 after moving the shooter up. Tick 20 spawns a falling piece and tick 21 advances it. The header contains `Overlap VERSION SEED MODE TICKS CAPACITY DURATION SPEED RECHARGE`. The last four values store the [Focus settings](#shared-focus-prototype) in charges, player ticks, percent and player ticks respectively. Unsigned decimal seed, mode 0 for Game or 1 for Tutorial, and total duration in player ticks (100 ms for v6, 75 ms for v7 through v9). For Game, read a second line `Stages COUNT FINITE_TRIAL SECOND_CHANCE_ENABLED EXPANSION_STAGE` and exactly COUNT rows of `PATTERN MOVE_MS SPAWN_TICKS GRANT_FOCUS GRANT_SECOND_CHANCE`. Flags use 0 or 1. The example uses one stage. Tutorial omits the stage section. See the [stage definitions](#stage-prototype) below.

Following lines contain `TICK MASK` in strictly increasing order from tick 1. Omitted ticks are idle. Numbers are decimal with one space between fields. The parser accepts LF and CRLF and rejects incompatible versions, duplicate or out-of-range ticks, and empty or oversized masks.

| Role | Mask bits |
| --- | --- |
| Runner | Left 1, right 2, up 4, down 8 |
| Shooter | Up 16, down 32, fire right 64 (D initially), fire left 128 (A initially) |
| Shared | Focus 256 |

Bits combine by OR. Recording occurs after [device mapping and buffering](#local-controls). The reader accepts v6 through v9. Use `Replay.CreateGame()` to restore the rules encoded in the header. New Arcade runs use v9. The plain constructor without `arcade: true` still creates a v6 simulation. The ninth input bit records a shared request, including requests that the simulation ignores during the effect or at zero stock. Pause duration, scene navigation and physical key timing are outside the trace. Bump the version if changing these rules, the layout, PRNG or input encoding. The seed-zero routes in `Assets/Tests/Simulation/GridTests.cs` exercise seven swaps through tick 1152 and the tutorial goal at tick 163. The seven-goal test prints the recording in its NUnit output.

## Local controls

Keep Active Input Handling set to **Both**. The scene graphs and menu still use legacy keys. In Game and Tutorial, `Assets/Controls/LocalControls.cs` creates two Input System action maps. They share the keyboard. The first two gamepads in device order each join one map. Use the D-pad or left stick. A replacement takes the vacant spot without shifting the other pad. Swapping changes the roles of the maps and leaves their devices in place.

| Physical controls | Initial role | After one win |
| --- | --- | --- |
| WASD or first pad | Shooter | Runner |
| Arrows or second pad | Runner | Shooter |

Runner directions step one cell. Shooter up/down changes rows. Left fires **left** from the right edge and right fires **right** from the left edge. Replay masks still encode travel direction. The bar beside the shooter fills from empty to ready. The shooter can move and fire in the same tick.

These timings are prototypes. Tune the constants in `Assets/Simulation` and recheck both replay routes.

| Setting | Default | Effect |
| --- | --- | --- |
| `GridSimulation.StepSeconds` | 0.075 s Arcade, 0.1 s v6 | Maximum one runner step per tick. The board normally advances at the same rate. |
| `ShooterPeriod` | 2 ticks | One row change and one eligible shot on even ticks. |
| `CooldownTicks` | 10 ticks | First shot and minimum gap of 750 ms in Arcade or 1 s in v6. Use a multiple of the shooter period. |
| `ControlBuffer.RepeatDelayTicks` | 2 ticks | Wait after consuming a tap before repeating at each eligible tick. |
| `RunnerWindow`, `RowWindow`, `FireWindow` | 250, 410, 250 ms | Maximum age of a queued tap in real time. Row taps can span two shooter turns. |

Action callbacks retain press edges through release, even within one frame. The runner, rows and shots each consume their oldest fresh tap first. A blocked move uses its turn. Taps expire during long frames or cooldown. Holds keep repeating until released, with the most recently pressed direction taking precedence. Exact timestamp ties among overlapping presses choose left, right, up, down in that order for the runner, up before down for rows and fire right before fire left. Release then press counts as a new tap. Pause, resume, device changes and role swaps clear all three queues and held states. Release and press again to act.

## Shared Focus prototype

In Game, tap **Q** (WASD), **Right Shift** (arrows) or **button South** on either assigned gamepad. These bindings stay with the seats across swaps. The HUD below the Time Knot notice shows shared stock, the active board speed and time left, or the next recharge. Tutorial keeps its original cadence.

Tune the four fields on Game's TetrisRoot before starting a run. Defaults come from `Assets/Simulation/Focus.cs`. These values are experimental.

| Field | Default | Rule |
| --- | --- | --- |
| Focus Capacity | 2 | Start and retry with one charge. Recharge starts immediately below capacity. |
| Focus Duration Ticks | 30 | 2.25 s in Arcade or 3 s in v6, including the activation tick. |
| Focus Speed Percent | 50 | Board advances at half speed. Accepts 1 through 99. |
| Focus Recharge Ticks | 150 | Restore one charge per 11.25 s of unfocused Arcade play (15 s in v6) up to the cap. |

A press survives release for up to 250 ms. Requests from both seats merge into one bit per tick, independent of movement and fire. Holding never repeats. Spend one charge at the start of a tick. Ignore requests during Focus or when empty, including on the tick a recharge completes. Keep partial recharge progress during Focus. Pause freezes both countdowns. A win carries the shared resource and active effect through the handoff. Pause, resume and swaps discard pending presses.

Each player tick contributes 100 hundredths of a board tick normally, or the configured percentage during Focus. Keep fractions through expiry. Falling pieces, travelling shots, riders and the stage spawn schedule use this clock. Shots still launch immediately. Runner steps, shooter turns and firing cooldown use player ticks. The match timer keeps measuring real active time. Focus leaves Unity's global time scale alone.

## Stage prototype

Tune **Stages** on Game's TetrisRoot in the Inspector before Play. The simulation snapshots the list, expansion stage and both toggles once per run. Defaults live in `Assets/Simulation/Stages.cs`. All values are playtest proposals.

| Stage | Falling pattern | Move ms per cell | Spawn ticks | On clear |
| --- | --- | ---: | ---: | --- |
| 1 | SRPZH | 700 | 20 | +1 Focus |
| 2 | SRPZH | 700 | 20 | None |
| 3 | SRPZHZ | 680 | 19 | Second Chance if enabled |
| 4 | SRPZHZH | 670 | 18 | +1 Focus |
| 5 | PZHZH | 650 | 17 | None |

Each fall draws one letter uniformly with the seeded run generator. S, R, P, Z and H stand for Square, Row, Plus, ZigZag and Hook. Repeated letters increase weight. The first two stages share an introductory pace. Later rows favor irregular supports. Shots draw from all five shapes except during a route repair. Movement periods affect both axes. Spawn ticks are board ticks. Focus scales both clocks while the shooter and runner keep their original input rates.

Use 1–32 rows, 1–32 letters per pattern, 500–700 ms and 15–20 ticks. Invalid Inspector data warns and falls back to default endless settings with rescue off. Invalid replay data is rejected. The **Finite Trial** toggle ends the run at the last authored clear and shows the adjusted result with Space to retry. Default endless play repeats the last row's challenge, keeps swapping roles and renewing Time Knot offers, and stops granting authored stage rewards. Arcade heart awards follow the separate schedule below.

A clear awards its row once, after that tick's spending and recharge. Both seats share stock across swaps. A Focus grant preserves partial recharge below capacity and clears the countdown at the cap. Excess rewards are lost.

### Shared team hearts from v8

Game starts with four half-hearts in two slots. Clearing stage 3 adds one full heart, clearing 6 adds two and clearing 9 adds three. Each grant adds the same number of slots. Previous damage remains and the schedule ends after 9. These grants are independent of the authored stage table. Practice has no damage or awards.

Moving into a wall from the interior or riding out costs one half-heart. In v9 only, the exact HOME cell at row zero on the runner’s side is safe. Stepping or riding home releases the support without damage, a reset animation or a clock hold. Fire at row −4 costs two halves. The simulation emits `Damage` at the impact cell and clamps remaining health at zero. Survivors reset at the same stage entrance with the board and roles intact. Zero hearts ends the run. There is no time penalty. The Second Chance flags are retained in the header for compatibility and ignored by v8 and v9.

### Legacy rescue rules in v6 and v7

**Enable Second Chance** defaults off. When enabled, a marked clear banks one automatic rescue, capped at one. A bottom exit spends it, returns the runner to spawn and adds **+5 s** once to the penalty line. The board, roles, cooldown, pickups and clocks continue. A side exit costs nothing. New runs start without rescue.

### Earlier v6 playtest

GH-9 changes starting Focus from two to one and adds the first and fourth clear rewards alongside timed recharge. The first two stages retain the previous timing. The seed-zero input fixture clears at ticks 125, 292, 466, 640, 818, 978 and 1152. This route establishes feasibility for one seed. Human pair feedback is still pending.

Keep Second Chance off pending paired play. Compare the same seed and opening roles with the toggle off and on. Record the replay, clear times, discarded grants at full stock, first fall, whether both players noticed the penalty, and whether the rescued pair recovered or immediately fell again. Enable only if pairs understand the cost and find the recovery useful without erasing pressure. Record tuning changes with those observations.

## Arena expansion and reachability

From v8, wide boards keep the row-zero ledge and add twelve locked cells. A square spans rows 3–4, a T spans 7–8 and a hook spans 11–13. Each swap mirrors the three pieces horizontally. The spaces between them still need moving pieces. Both drawing and support checks use `GridSimulation.FixedBlock`. A moving piece wins when stepping onto a shared cell.

**Expansion Stage** is one-based, from 2 through 32. The default is 4 so a five-stage trial includes one later challenge. A shorter trial can end before the milestone. Only starting the chosen stage widens Game. A fresh retry starts narrow. Tutorial stays at ±2.

| Game | Interior and finish X | Falling origins X | Runner and shooter X before mirroring |
| --- | --- | --- | --- |
| Before expansion | −2…2 | 0 | +3 and −3 |
| Expansion stage | −5…5 | 0, ±2 | +6 and −6 |
| All later stages | −5…5 | 0, ±2, ±3 | +6 and −6 |

On even-numbered stages in v9, reverse the actor X values in this table. The runner starts on the left with a left-hand ledge. The shooter and NEXT sit on the right. Key bindings stay with the seats. Left and right still refer to the shot’s direction of travel.

A rotated fall reaches at most two cells from its origin. At row 19 its lowest cell is above the finish at 16. The shooter can reach rows −3…16. Either muzzle starts the shot one cell inside its respective edge. The Game camera follows the width change over 0.45 scaled seconds. It keeps at least 10.75 then 12.5 world units of half-height and 15 then 18 of half-width for the preview and lanes, including on resize. At 960 × 540 this gives about 25 then 22 pixels per cell. At 720 × 540 it gives 24 then 20. The camera, pause and swap effects never choose a grid coordinate. Only the playable rows need to be visible. Incoming and outgoing cells can extend beyond them.

### What the route proves

At each Game start or handoff, `StageRoute.cs` probes the actual simulation from the empty stage, copying the RNG, current preview, board phase, carried Focus and shooter parity. The shooter descends to row 0 and fires inward from the runner’s side (leftward for the original right entrance), rising one row per cooldown through row 16. No additional Focus, rescue or extra inputs are required. The search tracks reachable **piece units** each tick, including carry and the current-support tie break. It permits waiting or a left, right or up tap on even ticks. Runner choices do not affect the piece schedule. One predecessor per reachable unit suffices to reconstruct the inputs in `game.StageRoute`. Apply this list from the start of that stage. Each new stage replaces the list.

If no path is found within 183 ticks, `Repaired` marks a conservative alternative. The first 17 previews become horizontal Rows. For 183 ticks, falls retain their authored shapes but use the two columns opposite the runner’s entrance. A new Row overlaps the previous ride after at most two cells of drift per cooldown. Step up and reposition toward the entrance side before the next shot. The validator searches again before accepting the repair. Both modes consume the same number of random draws for identical actions.

A witness proves one legal cooperative route from that initial state. The restricted shooter, time limit and runner actions can reject playable candidates. Deviating changes future supports and can change the random stream. There is no guarantee of recovery from arbitrary moves or of a clear for human players.

### Timing experiment

`ArenaTests.ReactiveClimbs` measures independent attempts on seeds 0–63. Witnesses reach the target stage. The shooter follows the same staircase. The runner samples the previous board every 200, 300 or 400 ms, enters left from spawn, then prefers up, otherwise right, otherwise waits. Count clears within 220 ticks of the stage start. These are deterministic policies with perfect information about current occupancy and exact shooter timing. They omit perception errors, controller latency, communication and adaptation. They estimate sensitivity to cadence, not human win rates.

| Runner interval | Stage 1 | Stage 2 | Stage 3 | Stage 4 | Stage 5 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 200 ms | 54/64 | 46/64 | 50/64 | 47/64 | 59/64 |
| 300 ms | 54/64 | 45/64 | 49/64 | 45/64 | 59/64 |
| 400 ms | 46/64 | 44/64 | 39/64 | 43/64 | 41/64 |

At 200 ms the same final-stage policy cleared 9/64 at 600 ms per cell and 12/64 at 550 ms. Keep 650 ms as the fastest default for now. Varying arrival phases can help or hurt. Extra lanes and irregular shapes do not guarantee increasing difficulty. Compare the expansion, reaction windows and role changes with real pairs before approving balance.

## Tick order and boundaries

Grid X is relative to the board centre. Y is relative to the runner start. The runner starts at HOME on row 0. The shooter starts on the opposite edge at row 3 in the Arcade opener, row 1 in later Arcade stages and row 11 in v6. Edges start at ±3 in Game and ±2 in Tutorial. The runner's starting spot is safe without a piece. Piece order, offsets and rotations follow the audited prefabs. Game lanes come from the simulation. The old serialized spawn groups remain for reference. Never derive support from animated transforms.

1. Advance existing pieces in increasing ID order. Falling pieces move down as the global board clock crosses a multiple of the current movement period. Shots use time since birth. Tutorial uses 700 nominal units (525 ms in Arcade at normal speed). Carry the rider exactly once with its selected piece. Retire a piece when all four units reach or pass its outgoing edge or the bottom. Pieces pass through each other without settling.
2. Resolve a carried exit before input. A boundary hit consumes the runner move. Handle the v9 HOME exception first, then apply shared damage in v8 or later Game, reset in Tutorial or follow the legacy rescue rules in earlier Game recordings. Death clears the board and streak. Game shows the frozen run result with an optional camera shake.
3. Only even ticks take shooter commands. Move first within rows −3 through 16 (above death through goal), then fire the preview if the cooldown allows. A raw replay mask with both vertical bits cancels movement and both firing bits prefer right. The jam's first-frame translation becomes an immediate first cell. Fire left from the right edge in Game. Arcade practice uses its actual board width. Earlier tutorial replays keep the six-cell offset.
4. Spawn at row 19 at the configured cadence in Game or every 35 board ticks in Tutorial, relative to level start. New pieces wait for the next fall tick. Arcade practice has no falling spawns. Earlier tutorials use a vertical Row. The simulation owns one 32-bit random stream for the preview and spawns. No random calls come from views.
5. Attempt one cardinal runner step with left, right, up, down priority. From v8, a wall attempt from inside the board deals damage before checking support, except at the safe HOME cell introduced in v9. Otherwise only occupied cells strictly between the edges and from −4 through 16 are candidates. Prefer the current support when present, then the oldest live ID. A blocked step leaves the ride intact. Check boundaries again after a step.
6. Arcade practice ends at row 5. Row 16 ends earlier tutorials, completes a finite trial on its last clear or starts the next Game level. Clear all pieces and buffered actions. For a new stage reset actors and spawn clock, apply the stage width, and swap the two roles. Restart the shot cooldown and draw a fresh preview. Keep the PRNG stream, piece ID sequence and global fall phase.

`TetrisRoot` accumulates scaled frame time and applies changes every tick. `BlockSpawner` maps IDs to pooled views and returns them only on despawn. The pool grows if exhausted. Each assignment resets the displayed shape, orientation and sprite. The old trigger scripts remain inert so scene and prefab references resolve. Actors never become children of a piece.

## Round lifecycle

A new board is `Ready`. Its first tick enters `Active`. A goal records `Success` on the Goal event and `Transition` on the outgoing despawns. The same tick commits exactly one new stage and returns to `Ready`, or finishes Tutorial or the finite trial in `Results`. The stage parity determines controls, sprites and the Game score overlay. Repeated level notifications cannot move the edges or change the roles again. Animation is optional. Exhausting team hearts in v8 or v9 or falling without a rescue in older Game recordings enters `Death` and ignores input until reload. Scene navigation ends the run in `Results` without appending a replay tick.

Escape toggles `Paused` in Game and Tutorial. The music graph no longer loads Game on Escape. Pause preserves the current board and freezes its clock. Resume restores the prior state. R retires all active views and returns to Opening Screen, including from pause. Scene exits restore normal time so the scaled opening timer can run.

## Run scoring prototype

Game starts a fresh `TetrisRoot.Run` when the board becomes playable. Tutorial is untimed. Death or a completed trial holds results until Space reloads Game or R returns to Opening Screen. Retry creates a new clock, adjustment log, stage count and board. No score is persisted.

The clock uses `Time.unscaledTimeAsDouble` and measures active intervals independently of board ticks. The grid commits the new stage on the goal tick. In Arcade, `TetrisRoot` holds the next tick for 3.55 seconds across the clear and swap. Wall returns take 0.95 seconds, furnace returns 1.45 seconds and legacy rescues 1.35 seconds. These holds report Paused to `RunScore.Observe`, discard queued controls and resume without accumulating ticks. Escape freezes the hold. Death and final clears bank the result before the animation. Earlier simulations have no presentation delay. Repeated samples in one frame add no time. A slower board still costs full real time. Replays v6 through v9 reproduce board events including pickups, legacy rescues and heart changes from v8 onward. They cannot reconstruct real elapsed time.

Call `Run.TryAdjust(eventId, deltaMs)` once per scoring event with a stable run-unique ID. Negative milliseconds credit a collectible, positive milliseconds add a penalty. Duplicate IDs and inactive events are ignored. `Adjustments` exposes the accepted entries in order.

The HUD and results show raw elapsed time, signed bonuses and penalties, and adjusted time. Round the elapsed total to milliseconds, subtract bonuses, add penalties and floor the result at zero. Endless comparison uses `RunResult.CompareEndless` (best first). More cleared stages win. At equal progress, compare lower adjusted time through the last clear, excluding the unfinished stage. Zero-clear runs tie. The full time through death remains visible. The finite trial ends at its last clear. Official leaderboard rules are undecided.

### NEXT pickups in v9

Each stage offers one clock on the first successful shot, one heart on the fourth and a clock on the first falling piece. The preview marks the origin cell of the actual shot. The falling clock uses the fourth rotated cell. Firing from either side preserves the marker. `CollectBonuses` checks the runner after piece movement and spawning and again after a legal step. It consumes the marker before emitting the reward event. Missed offers expire with their carrier. Practice has no pickups.

A clock subtracts two seconds from the adjusted run time through the existing per-piece score entry. A heart adds two halves even at full health. It restores empty space first, then expands the display as needed. This is separate from stage milestones. Only successful shots count, so cooldown, pause and returning home cannot generate more offers. No extra random draws or replay input bits are needed.

### Earlier Time Knots experiment in v6 through v8

The name, placement, frequency and two-second credit are prototype choices. Each Game stage offers two chances. The first falling piece carries a knot on `Unit(3)` after rotation. The third successful shot carries one at its origin, on the shooter's row. Look for the clock on the Arcade preview and the marked bonus cell. Either side can deliver the knot. Missing a carrier spends that chance. Waiting, firing more, returning to spawn or recycling views cannot raise the four-second stage limit. Only a clear renews the offers during a run. Tutorial stays untimed.

At the end of piece movement and spawning, then again after a legal step, match the runner's cell against live knots. The runner must be inside the edges and above the death row. Another piece may be supporting the runner during a crossing. Remove each matched knot and emit `KnotCollected` once for its piece ID. Apply `knot:<id>` before sampling a clear. No extra random draws or input changes are involved. Replay v6 reconstructs pickups from existing inputs but does not store the clock.

For a reproducible comparison, run `GridTests.TwoStepDetourCollectsCrossingKnotAndStillClearsAtTick125`. Seed zero takes the shot knot on tick 69. Add right on 99 and left on 100 to collect the falling knot at (0, 5) and rejoin the route. Both clear on tick 125. At exactly 100 ms per tick the adjusted times are 10.5 s and 8.5 s. A detour costing two extra active seconds breaks even for one knot. This example tests feasibility only. Check actual decisions, visibility and the chime against the music with a pair before settling on tuning.

## Check

Run the [smoke command](DEVELOPMENT.md#smoke-test), then use its disposable project with the pinned Editor. Set OUT to the printed evidence directory and U to the Editor executable.

```sh
"$U" -batchmode -nographics -projectPath "$OUT/Overlap" -runTests -testPlatform EditMode \
  -testResults "$OUT/edit.xml" -logFile "$OUT/edit.log"
"$U" -batchmode -projectPath "$OUT/Overlap" -runTests -testPlatform PlayMode \
  -testResults "$OUT/play.xml" -logFile "$OUT/play.log"
```

Check Edit Mode XML for `ArenaTests`, `FocusTests`, `GridTests`, `ControlBufferTests`, `RunScoreTests` and `OverlapSmoke`. Play Mode runs `LocalControlsTests` and `SceneControlsTests` with a simulated keyboard and two gamepads. The scene tests call Pause, force both role assignments and drive a seed-zero goal with the animation reference removed and duplicate notifications. The Focus scene test checks real time, pause, stock and recharge text. Stage scene tests drive a one-row trial and an early rescue through the adapter, including a duplicate penalty event. The scoring test separately models slow motion at quarter speed, injects adjustments and rides a falling piece to death. In Game and Tutorial compare active unit centres against `Piece.Unit(0..3)` plus the world origin, including recycled shots and rotated Squares. Check the first and second swaps, blocked input, horizontal and vertical carry, edge return, death results, Space retry and tutorial goal. Test physical keys separately, including Escape twice and R while paused followed by Space on the opening screen.
