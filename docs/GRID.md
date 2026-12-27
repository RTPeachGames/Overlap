# Overlap grid and replay v3

The rules live in `Overlap/Assets/Simulation`. The assembly has no Unity references. One `GridSimulation` covers one Game or Tutorial scene, including level changes. The seed and role inputs determine the entire run. See the [jam trace](investigation/ARCHITECTURE.md) for the source measurements and [migration](investigation/MIGRATION.md) for the observed overlap.

## Reproduce a run

In Play Mode, read `TetrisRoot.Recording.ToString()` on the live component. After scene unload, `TetrisRoot.LastRecording` holds the previous recording in memory until the next unload or domain reload. Copy the text before leaving Play Mode. There is no automatic file write. Live scenes seed from the system tick counter once. For a known seed or a test, construct the simulation directly.

```csharp
using Overlap.Simulation;

var replay = Replay.Parse("Overlap 3 0 0 21\n10 80\n");
var game = new GridSimulation(replay.Seed, replay.Tutorial);
foreach (var input in replay.Inputs())
{
    game.Step(input);
    // Inspect game.Events in order here. Step clears the previous tick's list.
}
```

The example fires right on tick 10 after moving the shooter up. Tick 20 spawns a falling piece and tick 21 advances it. The header contains `Overlap VERSION SEED MODE TICKS`. Unsigned decimal seed, mode 0 for Game or 1 for Tutorial, and total duration in 100 ms ticks. Following lines contain `TICK MASK` in strictly increasing order from tick 1. Omitted ticks are idle. Numbers are decimal with one space between fields. The parser accepts LF and CRLF and rejects incompatible versions, duplicate or out-of-range ticks, and empty or oversized masks.

| Role | Mask bits |
| --- | --- |
| Runner | Left 1, right 2, up 4, down 8 |
| Shooter | Up 16, down 32, fire right 64 (A initially), fire left 128 (D initially) |

Bits combine by OR. Recording occurs after [device mapping and buffering](#local-controls). Version 3 rejects older recordings. Each win now renews the cooldown and draws a fresh preview, changing subsequent random draws. Pause duration, scene navigation and physical key timing are outside the trace. Bump the version if changing these rules, the layout, PRNG or input encoding. The seed-zero routes in `Assets/Tests/Simulation/GridTests.cs` exercise seven swaps through tick 1160 and the tutorial goal at tick 163. The seven-goal test prints the recording in its NUnit output.

## Local controls

Keep Active Input Handling set to **Both**. The scene graphs and menu still use legacy keys. In Game and Tutorial, `Assets/Controls/LocalControls.cs` creates two Input System action maps. They share the keyboard. The first two gamepads in device order each join one map. Use the D-pad or left stick. A replacement takes the vacant spot without shifting the other pad. Swapping changes the roles of the maps and leaves their devices in place.

| Physical controls | Initial role | After one win |
| --- | --- | --- |
| WASD or first pad | Shooter | Runner |
| Arrows or second pad | Runner | Shooter |

Runner directions step one cell. Shooter up/down changes rows. Left fires **right** from the left side and right fires **left** from the opposite side. The bar beside the shooter fills from empty to ready. The shooter can move and fire in the same tick.

These timings are prototypes. Tune the constants in `Assets/Simulation` and recheck both replay routes.

| Setting | Default | Effect |
| --- | --- | --- |
| `GridSimulation.TickSeconds` | 0.1 s | Maximum one runner step per tick. Also drives the board. |
| `ShooterPeriod` | 2 ticks | One row change and one eligible shot on even ticks. |
| `CooldownTicks` | 10 ticks | First shot and minimum gap of 1 s. Use a multiple of the shooter period. |
| `ControlBuffer.RepeatDelayTicks` | 2 ticks | Wait after consuming a tap before repeating at each eligible tick. |
| `RunnerWindow`, `RowWindow`, `FireWindow` | 250, 410, 250 ms | Maximum age of a queued tap in real time. Row taps can span two shooter turns. |

Action callbacks retain press edges through release, even within one frame. The runner, rows and shots each consume their oldest fresh tap first. A blocked move uses its turn. Taps expire during long frames or cooldown. Holds keep repeating until released, with the most recently pressed direction taking precedence. Exact timestamp ties among overlapping presses choose left, right, up, down in that order for the runner, up before down for rows and fire right before fire left. Release then press counts as a new tap. Pause, resume, device changes and role swaps clear all three queues and held states. Release and press again to act.

## Tick order and boundaries

Grid X is relative to the board centre. Y is relative to the runner start. Both actors start on the edges at rows 0 and 11. Edges start at ±3 in Game and ±2 in Tutorial. The runner's starting spot is safe without a piece. The five spawn groups, shape order, offsets and rotations are pinned to the audited scene and prefab data. Never derive support from animated transforms.

1. Advance existing pieces in increasing ID order. Falling pieces move down on global multiples of seven. Shots move horizontally every seven ticks from their birth. Carry the rider exactly once with its selected piece. Retire a piece when all four units reach or pass its outgoing edge or the bottom. Pieces pass through each other without settling.
2. Resolve a carried exit before input. Either side returns the runner to spawn and consumes its move. A bottom exit at row −4 resets the tutorial runner or ends Game. Death clears the board and streak. Game shows the frozen run result with an optional camera shake.
3. Only even ticks take shooter commands. Move first within rows −3 through 16 (above death through goal), then fire the preview if the cooldown allows. A raw replay mask with both vertical bits cancels movement and both firing bits prefer right. The jam's first-frame translation becomes an immediate first cell. Preserve the original leftward muzzle offset of six plus twice the streak, including Tutorial.
4. Spawn at row 19 every 20 ticks in Game or 35 in Tutorial, relative to level start. New pieces wait for the next fall tick. Tutorial uses a vertical Row. The simulation owns one 32-bit random stream for the preview and spawns. No random calls come from views.
5. Attempt one cardinal runner step with left, right, up, down priority. Only occupied cells strictly between the edges and from −4 through 16 are candidates. Prefer the current support when present, then the oldest live ID. A blocked step leaves the ride intact. Check boundaries again after a step.
6. Reaching row 16 ends Tutorial or starts the next Game level. Clear all pieces and buffered actions, reset actors and spawn clock, widen both edges by one, and swap the two roles. Restart the shot cooldown and draw a fresh preview. Keep the PRNG stream, piece ID sequence and global fall phase. Use the last authored lane group beyond the fifth layout to avoid an invalid lookup.

`TetrisRoot` accumulates scaled frame time and applies changes every tick. `BlockSpawner` maps IDs to pooled views and returns them only on despawn. The pool grows if exhausted. Each assignment resets the displayed shape, orientation and sprite. The old trigger scripts remain inert so scene and prefab references resolve. Actors never become children of a piece.

## Round lifecycle

A new board is `Ready`. Its first tick enters `Active`. A goal records `Success` on the Goal event and `Transition` on the outgoing despawns. The same tick commits exactly one new stage and returns to `Ready`, or finishes Tutorial in `Results`. The stage parity determines controls, sprites and the Game score overlay. Repeated level notifications cannot move the edges or change the roles again. Animation is optional. A bottom exit in Game enters `Death` and ignores input until reload. Scene navigation ends the run in `Results` without appending a replay tick.

Escape toggles `Paused` in Game and Tutorial. The music graph no longer loads Game on Escape. Pause preserves the current board and freezes its clock. Resume restores the prior state. R retires all active views and returns to Opening Screen, including from pause. Scene exits restore normal time so the scaled opening timer can run.

## Run scoring prototype

Game starts a fresh `TetrisRoot.Run` when the board becomes playable. Tutorial is untimed. Death holds results until Space reloads Game or R returns to Opening Screen. Retry creates a new clock, adjustment log, stage count and board. No score is persisted.

The clock uses `Time.unscaledTimeAsDouble` and measures active intervals independently of board ticks. Both Ready and Active accept input, including during the cosmetic swap animation. Success and Transition are instantaneous in v3. A future noninteractive handoff must report its start and end to `RunScore.Observe`, just like pause. Repeated samples in one frame add no time. A slower board still costs full real time. Replay v3 reproduces the board only and cannot reconstruct real elapsed time.

Call `Run.TryAdjust(eventId, deltaMs)` once per scoring event with a stable run-unique ID. Negative milliseconds credit a collectible, positive milliseconds add a penalty. Duplicate IDs and inactive events are ignored. `Adjustments` exposes the accepted entries in order.

The HUD and results show raw elapsed time, signed bonuses and penalties, and adjusted time. Round the elapsed total to milliseconds, subtract bonuses, add penalties and floor the result at zero. Endless comparison uses `RunResult.CompareEndless` (best first). More cleared stages win. At equal progress, compare lower adjusted time through the last clear, excluding the unfinished stage. Zero-clear runs tie. The full time through death remains visible. Finite mode and official leaderboard rules are undecided.

### Time Knots experiment

The name, placement, frequency and two-second credit are prototype choices. Each Game stage offers two chances. The first falling piece carries a knot on `Unit(3)` after rotation. The third successful shot carries one at its origin, on the shooter's row. Look for the interlocked loops on the preview and the next-shot notice after firing twice. Either side can deliver the knot. Missing a carrier spends that chance. Waiting, firing more, returning to spawn or recycling views cannot raise the four-second stage limit. Only a clear renews the offers during a run. Tutorial stays untimed.

At the end of piece movement and spawning, then again after a legal step, match the runner's cell against live knots. The runner must be inside the edges and above the death row. Another piece may be supporting the runner during a crossing. Remove each matched knot and emit `KnotCollected` once for its piece ID. Apply `knot:<id>` before sampling a clear. No extra random draws or input changes are involved. Replay v3 reconstructs pickups from existing inputs but does not store the clock.

For a reproducible comparison, run `GridTests.TwoStepDetourCollectsCrossingKnotAndStillClearsAtTick125`. Seed zero takes the shot knot on tick 69. Add right on 99 and left on 100 to collect the falling knot at (0, 5) and rejoin the route. Both clear on tick 125. At exactly 100 ms per tick the adjusted times are 10.5 s and 8.5 s. A detour costing two extra active seconds breaks even for one knot. This example tests feasibility only. Check actual decisions, visibility and the chime against the music with a pair before settling on tuning.

## Check

Run the [smoke command](DEVELOPMENT.md#smoke-test), then use its disposable project with the pinned Editor. Set OUT to the printed evidence directory and U to the Editor executable.

```sh
"$U" -batchmode -nographics -projectPath "$OUT/Overlap" -runTests -testPlatform EditMode \
  -testResults "$OUT/edit.xml" -logFile "$OUT/edit.log"
"$U" -batchmode -projectPath "$OUT/Overlap" -runTests -testPlatform PlayMode \
  -testResults "$OUT/play.xml" -logFile "$OUT/play.log"
```

Check Edit Mode XML for `GridTests`, `ControlBufferTests`, `RunScoreTests` and `OverlapSmoke`. Play Mode runs `LocalControlsTests` and `SceneControlsTests` with a simulated keyboard and two gamepads. The scene tests call Pause, force both role assignments and drive a seed-zero goal with the animation reference removed and duplicate notifications. The scoring test models slow motion at quarter speed, injects adjustments and rides a falling piece to death. In Game and Tutorial compare active unit centres against `Piece.Unit(0..3)` plus the world origin, including recycled shots and rotated Squares. Check the first and second swaps, blocked input, horizontal and vertical carry, edge return, death results, Space retry and tutorial goal. Test physical keys separately, including Escape twice and R while paused followed by Space on the opening screen.
