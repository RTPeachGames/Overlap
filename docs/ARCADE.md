# Overlap arcade playtest · 27 December 2026

This is a user-directed follow-up to the [morning handoff](symphony/MORNING-REPORT.md). The local base was `1e62e13`. The two playable checkpoints are `9933bc8` and `aa60483`. The original jam branches, credits, scene GUIDs, prefab references and package lock remain intact. No release or GitHub closure is implied.

## Play

[Local Web player](http://127.0.0.1:41738/) runs only on the host machine. Click inside the game to enable keyboard controls and audio. If the local server has stopped, run `python3 scripts/web.py serve Temp/web-arcade/Web --port 41738` from the repository root. See [rebuild instructions](DEVELOPMENT.md#local-web-player-gh-17) for a fresh checkout. A browser can reserve Escape in fullscreen. Use P in that case.

On this Mac, open `Builds/Overlap.app` in the repository root. The [development guide](DEVELOPMENT.md) covers Unity 6000.7.1f1. For a fresh desktop build use the Hub editor's `-batchmode -quit -projectPath "$P" -buildOSXUniversalPlayer "$PWD/Builds/Overlap.app" -logFile "$OUT/build.log"` with the disposable copy described there. The folder and bundle are local artifacts, outside Git.

| Action | Controls |
| --- | --- |
| Practice / skip practice | Space |
| Start directly / see original credits | Enter / C |
| Shooter at start | W and S aim. A launches from the left. D launches from the right. |
| Runner at start | Press Left twice to reach the corner. Hold Up. One left press suffices in practice. |
| First bridge | When the runner reaches the gap, fire D at row three. Hold Up to cross before the bridge moves away. |
| Shared Focus | Q or right Shift. D-pad or left stick moves on assigned pads, south button activates Focus. |
| Swap | After each gate the roles change. Each player keeps their keyboard side or gamepad. |
| Menu | Escape, P or gamepad Start. Navigate with Up / Down and confirm with Enter. R returns to title. |
| Display | Fullscreen on macOS at launch. Click the display control or use F11. Explicit player window flags take precedence. |

## What changed

- Practice uses the same deterministic steps and shots as the game, a five-row finish and no falling pieces. The first stage has just two fixed four-cell groups. Above row six the shooter and falling blocks provide the route. Subsequent stages retain only the entry ledge.
- `GridSimulation.StepSeconds` is 75 ms for the live game. Movement periods remain in 100-unit board ticks. A 700-unit move takes 525 ms at full speed. `RunScore` samples unscaled wall time and excludes pause. Shared Focus slows board time. Time pickups deduct two seconds. The existing seed policy CSV in [gameplay QA](GAMEPLAY-QA.md) measures the earlier 100 ms rules. Use `Replay.CreateGame()` to restore v6 or v7 rules and `dotnet run --project scripts/qa -- --replay path/to/trace.txt` for saved inputs.
- `Assets/Scripts/Arcade/` installs a scene-local uGUI presentation over the preserved Unity scenes. Legacy raw-key, music and delayed opening graphs are disabled for the new route. The End screen remains the original credit scene. For current visuals capture the player or the Game view with overlays. The old camera-only test artifacts still exercise the underlying scene.
- The circle and diamond, beveled square cells, shape previews, stage scenery, clock glyph, furnace and menu use Unity geometry. The furnace follows runner height without affecting support or death. The reduced-motion toggle freezes decorative animation and removes movement trails. Barlow Bold and Black Italic are from the Google Fonts Barlow directory, with the SIL OFL in `Assets/Resources/Barlow/OFL.txt`. No Rive runtime was added.
- The music is an original 16-bar loop. Desktop synthesis runs in short main-thread slices. The Web build imports the same music and effects ahead of time. One-shots follow actual game events. Audio settings last for this session. Pause controls the listener, simulation, scaled time and input queue.

## Verification

- `python3 scripts/smoke.py --gameplay` on the first square-cell build matched 53 pins and passed both smoke cases, 88 Edit Mode and 15 Play Mode cases. The final furnace code passed another 88 Edit Mode and 15 Play Mode cases via `-batchmode -projectPath "$P" -runTests -testPlatform EditMode` and `PlayMode` on the same patch. See `Temp/smoke-jtja6vfl` and `Temp/rework/Furnace*.xml`. Editor shutdown produced the known EPIPE after XML. The live Pipeline frame check advanced and returned zero Console errors. An initial inspection asked for a missing CanvasRenderer on the canvas root. Reading the child count and simulation directly succeeded.
- The route probe in `Temp/rework/verify` stepped each generated StageRoute for seeds 0 through 255, six gates apiece, and replayed all six through the parsed v7 header. Seed zero reached gate six at tick 900. This tests feasibility. Human difficulty is unmeasured.
- In the instrumented Mac player the title opened fullscreen at 3456 × 2234. Native key automation completed practice, reached the first ledge, triggered both fire keys, toggled Focus and checked Escape, menu navigation, R, skip, credits and direct play. Pause held tick 108 and music sample 194560 with zero output. Resume reached tick 112 and audio resumed. See `Temp/rework/Manual.log`. These inputs were tested before the final furnace, platform reduction and music scheduling changes.
- The final capture build replayed seed zero, compared the same ticks 83, 249, 430 and 593 against the base, and separately stepped onto a falling piece until death at tick 175. Compare `Builds/Comparison.html` and `Builds/Furnace.png`. Scripted captures use accelerated input and scene navigation. Timers reflect capture time. The benchmark and key probes exist only in disposable projects.
- No two-person difficulty signoff, physical gamepad session, Windows run, distribution signing or publishing. Keep the paired review in the QA plan.
