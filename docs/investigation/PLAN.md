# Migration, risks and queue decisions

## Package and asset constraints

Packages/manifest.json and packages-lock.json start with URP/Core 11.0.0, Visual Scripting 1.6.1, TMP 3.0.6, uGUI 1.0.0, Test Framework 1.1.27, Timeline 1.5.6, Pixel Perfect 5.0.1, SpriteShape 6.0.1, Sprite and Tilemap 1.0.0. Audit Collab Proxy 1.7.1, Rider 3.0.7, Visual Studio 2.0.11 and VS Code 1.2.3 separately. Installed editor bundles URP 17.7.0, uGUI 2.7.0 and Test Framework 1.9.0. Use actual package resolution evidence and review lockfile churn. Keep the embedded graphs, TMP resources and ForwardRenderer. A 2D game does not imply a Renderer2D asset.

PlayersManager imports UnityEditor and PlayingBlock imports UnityEditor.Experimental unconditionally. FrogPlayer imports System.Diagnostics.Eventing.Reader. Check player compilation too. Inspect Inspector Gadgets Lite's two DLLs, asmdef and guarded FixProjectDefinition, TutorialInfo/Editor and Visual Scripting generated stubs before deleting anything. SampleScene exclusion alone does not prove an asset unused. Confirm reuse rights for Inspector Gadgets, music, shots, fonts including Josefin Sans, sprites and example content before distribution.

## Verification sequence for #1

1. Preserve final and start from the committed local audit in a clean clone. [Unity upgrade guidance](https://docs.unity3d.com/Manual/upgrade-project.html) favors incremental major upgrades. Only the target editor is available. Evaluate a direct isolated import, preserve failures and consider intermediate editors if serialization or packages break. Avoid unrelated re-saves and do not open the integration tree for experiments.
2. From the worker root use `"$U" -batchmode -nographics -quit -projectPath "$PWD/Overlap" -logFile "$OUT/import.log"` with OUT outside Git. Check process exit AND package, compiler, asset and exception messages. Inspect diffs, GUIDs, prefab overrides, scene list, renderer, tags, input and plugin references. Repeat on the candidate as needed to exclude untracked dependencies. Never stage caches or editor user state.
3. For project tests use `"$U" -batchmode -projectPath "$PWD/Overlap" -runTests -testPlatform EditMode -testResults "$OUT/edit.xml" -logFile "$OUT/edit.log"`. Use PlayMode separately. Count actual XML results. A zero-test run proves no mechanics.
4. Use graphics-backed Play Mode. Capture opening, Space → Tutorial, skip and goal paths, Game, legal support/carry and unsupported step, both fire directions, falling cadence, Win and swapped keys/sprites. Check edge reset, death, pause/resume, R, direct End screen and console. Compare screen contents and track any synthetic inputs or forced positions. Keep local evidence, exact commands, build recipe and limitations. No screenshot of an upgraded player is evidence of an original 2021 run.

## Risks to reproduce separately

- BlockSpawner.cs:47 indexes five groups by uncapped GameManager.cs:98 streak. Spawn after fifth win risks out-of-range. Verify repeated wins and duplicate Win contacts in #5.
- MenuController.Pause writes global time scale before touching PauseImage (unassigned in Tutorial). R loads index 0 without restoring it. Persistent music graph also listens for Escape. Reproduce pause, restart and subsequent scaled timer. Tutorial switchPlayers and cameraShake are null. Check reachable triggers before claiming an observed failure.
- FrogPlayer.cs:127–140 reparents on physics callbacks. Multiple supports or recycled parents can move or deactivate a player. Pool requeues active objects, PlayingBlock does not explicitly restore disabled cells or all rotation, OnLevelStart does not clear both actors' flags. Capture overlapping supports, edge travel, swap with pending input and pool wrap in #3–5.
- Legacy key-triggered sound may disagree with cooldown and swapped controls. Score is separate from streak. Neither these observations nor feature proposals authorize behavior changes in #1.

## GitHub dependency review

All open on review. Only #1 initially labeled. GitHub owns acceptance. Require reviewed, tested local integration of every prerequisite. Do not infer completion from an open issue's label.

| Issue | Needs | Scope derived from inspection |
| --- | --- | --- |
| 1 | audit | Preserve exact flow including death reload, legacy input, graphics and credits. Record patch and package deltas. |
| 2 | 1 | Reuse installed tools. Prove capture, tests, Rive round-trip and minimal setup before adding packages. |
| 3 | 1, 2 | Extract explicit support, tick ordering and seeded replay from separate clocks. Check parity with #1. |
| 4 | 3 | Buffer, bounds, cooldown, physical keyboard and two-controller verification. |
| 5 | 3, 4 | Round guards, pause cleanup, pooling and five-layout limit. |
| 6 | 5 | Active and adjusted clocks are new experiments. |
| 7 | 3, 6 | Test one collection per moving cell, reset and anti-farming. |
| 8 | 3, 4, 6 | Shared Focus changes board clock only. Keep real timer and players independent. |
| 9 | 5, 7, 8 | Configurable stages and reward caps. No approved rescue tuning. |
| 10 | 3, 9 | One expansion replaces repeated widening. Check reachability separately from human difficulty. |
| 11 | 1 | Compare two directions at gameplay scale. Human approval before production. |
| 12 | 2, 3, 11 | Separate motion lab, interruptible visual effects, reduced motion. |
| 13 | 5, 6, 7, 8, 11, 12 | HUD and swap presentation, visual checkpoint. |
| 14 | 4, 5, 7, 8, 13 | Preserve skip, observe a fresh pair. |
| 15 | 3–10 inclusive | Seed and latency sweeps plus real co-op gate. |
| 16 | 13, 14, 15 | Desktop verification, attribution and human playtests. No publication. |
