# Overlap · morning handoff · 27 December 2026 EET

> The [arcade playtest and Web build](../ARCADE.md) supersede the player instructions and timing below. This earlier record remains available for comparison.

Local branch `modernization` contains the verified game through #10 and the #15 QA tools. **Stage five needs a paired playtest.** Adding 200 ms of response delay dropped the scripted deliberate runner from 108 clears to 19 across the same 128 seeds. **Play the local Apple Silicon build first.** The two-player runner/shooter swap, Opening, Tutorial, credits and original art are retained. The stages, pickup value and slowdown are experiments. The independent visual studies need review. The lead recommends testing Neon Arcade first, with glow off.

## Play or inspect

In the repository root, locate this session's sibling evidence directory. Nothing from it needs to be copied into Assets.

```sh
session="$(dirname "$PWD")/Overlap-night.8sRHi2"
open "$session/Verify10/recheck/build/Overlap.app"
```

- Space starts Opening and can skip Tutorial. In Game the first shooter uses W/S to aim and A/D to fire from opposite sides. The runner uses arrows to step onto occupied cells. The seats exchange roles on a goal. Alternatively use two gamepads with D-pad or left stick. Focus uses Q, Right Shift or either pad's south button. Escape pauses. R returns to Opening. Space retries from results.
- Look for two loop markers per stage, one on the first falling piece and one on the third shot. Each pickup credits two seconds. Start with one shared Focus. Focus halves board speed for three seconds while the timer runs at normal speed. The arena widens once on entering stage four. Endless repeats the fifth challenge. Finite Trial and Second Chance default off. See [current rules, tuning and replay v6](../GRID.md). Older recordings need the matching checkout.
- For Editor work use Unity Hub, version **6000.7.1f1 (d6f3d73be958)**, project `Overlap/`, then `Assets/Scenes/Opening Screen.unity`. Unity CLI reported unaccepted Software Terms for the interactive Editor. Owner review remains outstanding. The licensed batch Editor worked. No terms accepted on the owner's behalf. The 2021.1.16f1 Editor was unavailable. The [baseline](../investigation/BASELINE.md) distinguishes static jam evidence from [migration runs](../investigation/MIGRATION.md).

## Local integrations

The [ledger](LEDGER.md) has bases, test counts, failures and limitations per ticket. The audit was committed first at `7f4ba40b67a64efe6d8c183e2bd1fc777698dc23`. Runner isolation at `5109ebf6f7e034f404597932f20fcc6dfaa3979e` allowed the existing PuzzleMaker watchers to keep their ports. Symphony v0.0.3 used loopback 41733, one issue at a time. The lead made local checkpoints in isolated checkouts where worker Git metadata was read-only and used fast-forward integration after review.

| Issue | Dependencies | Local commit | Verified scope |
| --- | --- | --- | --- |
| #1 | Audit | `e880092fa198be323f23cdbe19aad046cfc18a9e` | Unity migration, Metal scene flow, arm64 build |
| #2 | #1 | `fbcbbbed17db37ee36d0e9c95ccc104a4ae242c7` | Pipeline, AI-infra skills, isolated smoke tests and Rive preview |
| #3 | #1, #2 | `85ea6493f362ffd0e117446d32ff92d3f4c85326` | Seeded grid and replay |
| #4 | #3 | `746239886bd92e553212f7239ace6d4599085bb4` | Keyboard and paired Input System devices |
| #5 | #3, #4 | `e558e56d5eebb9b33eaa2bee5cbcb54abece3501` | Swaps, pause, pooled reuse and restart |
| #6 | #5 | `e5d431c14613321f9d52bd19e487808ccc0883ce` | Active clock, adjustments, results and retry |
| #7 | #3, #6 | `03e40fb29de608c89d79cd897d863a568cf666f7` | Two capped Time Knot offers and chime |
| #8 | #3, #4, #6 | `90f1f5a51f654de6722bf83142b4b4eefa9157b7` | Shared Focus and independent timing |
| #9 | #5, #7, #8 | `5c98b882819d81f530d8395e0088b0fc4c9f651d` | Configurable stages, capped rewards and opt-in rescue |
| #10 | #3, #9 | `462d04726bf07f08aaba600670fc18cf29d7b15d` | One expansion, framing and route validation |
| #15 | #3–10 | `c5877f44a11ee83c4354f0ce6c0bb36f96dbe9b9` | Automated QA integrated. Human co-op gate open. |

## QA and the next playtest

Final clean check with `python3 scripts/smoke.py --gameplay` passed **83 Edit Mode cases including the two smoke tests, and 14 Play Mode cases**. Play Mode passed a second time. No skips. Compare Verify15/final-source/Temp/smoke-lnrkvxlc/narrow.png with repeat/narrow.png. The first lead capture washed out. The repeat and worker capture were clear. Check visibility on hardware. Only documentation and QA changes followed the local build.

Run `dotnet run --project scripts/qa -c Release --artifacts-path Temp/qa-build -- 0 128` for the [headless comparison](../GAMEPLAY-QA.md). All 640 seed-stage combinations had a route under the specified shooter policy and 220-tick limit. The three runner policies produced 1,447 clears, 407 timeouts and 66 deaths. The same delay that hurt stage five improved the stage-four count from 93 to 99. Ask two players where the transfer timing breaks down before changing the speed. The tests omit human communication and shooter mistakes.

Lead replay validation caught a fatal-tick overcount of launched shots. A regression now covers seed 34. Final default exports repeated byte for byte. Across four batches the independent checker matched all 628 saved attempts, including 570 misses. See Verify15/validation.log and the directory printed in Verify15/verified/default.log. CI is documented for a licensed runner only.

## Game verification

Before the QA additions, clean Unity suites passed **78/78 Edit Mode and 13/13 Play Mode**. The build finished successfully before temporary probes were added to the disposable copy. Verify10/recheck contains edit and play results.xml, build/Editor.log, play-zoom and play-flow. Each independent Play Mode probe passed 1/1.

- At 16:9 seed 0 cleared eight stages using keyboard events. At 4:3 seed 201 cleared eight on paired software gamepads at 500 ms per cell. Both reproduced the exact recorded inputs. Checked cooldown endpoints and playable bounds throughout each zoom. Across 420 seeds and 3,360 stages the scripted routes produced 420 expansions and 11 conservative pattern repairs. A repair means the bounded search found no witness with its chosen shooter. It does not prove impossibility.
- The separate opening-to-retry check triggered the Space graph outputs, completed Tutorial on tick 163, paused and resumed, rode a falling piece to death on tick 161, retried, restarted while paused and skipped Tutorial into a ticking Game. This used direct callbacks and simulated input. The lead used native keyboard input on the migration build before #5 fixed the Escape/restart conflict. Subsequent desktop access timed out. No physical gamepads were connected.
- Check the swap flash, chime against music, HUD, difficulty and physical controls with two people. A rescue capture was washed out during the flash. No human co-op verdict, Windows build, release QA or asset-rights clearance. Worker UPM sandbox failures, Editor reload ThreadAbort and shutdown EPIPE diagnostics are recorded in the ledger. The first worker and its retry were interrupted by Computer Use. The lead completed its checks and took over interactive work.
- Reproduce with [setup and smoke](../DEVELOPMENT.md) then [Unity test commands](../GRID.md#check). To rebuild in a scratch directory, set U to the pinned Editor executable. From the repository root, copy the three project folders into a new disposable project and run the following. Logs and player land beside that copy. The session also retains Symphony/logs and worker reports and images under Symphony/workspaces/Overlap/GH-*/Temp.

```sh
export U
work="$(mktemp -d "$session/rebuild.XXXXXX")"
mkdir "$work/Overlap"
cp -R Overlap/Assets Overlap/Packages Overlap/ProjectSettings "$work/Overlap/"
"$U" -batchmode -quit -projectPath "$work/Overlap" -buildOSXUniversalPlayer "$work/Overlap.app" -logFile "$work/build.log"
```

Use stage4.png and four4.png under GH-10/Temp/smoke-2s94d920 for the expanded camera, excluding screen overlay. Rive export and live rendering were tested in a separate project. The game project has no Rive runtime. See [tools and decisions](../investigation/TOOLS.md).
- Verify10/live/show-593.png includes the HUD on the expanded board. Pipeline captured the seed-zero route with controlled steps. Initial Console cursor 77, zero new errors and no compilation failure. Import warnings include UAC1015 on the jam audio dictionary and unsupported terrain/VR shaders. The live Editor closed through the CLI. Its Package Manager logged a shutdown EPIPE.

## Remaining decisions and dependencies

All 16 GitHub issues remain open. No labels remain. Only the dispatch label was added and removed. No remote commits, merges, PRs, deployments, releases or uploads. Main, final, New-branch and remote modernization retained tips 94fe70f, 60c3e2a, 4cc6c05 and 0d2c3dc. The Overlap watcher stopped. No further safe dispatch is ready.

| Issue | Needs | State and next action |
| --- | --- | --- |
| #11 | #1 | Human art review. Isolated commit `93c904cf81b41ba12c72f169a238784931bf2cdb` in GH-11. Compare docs/art/boards.svg and Temp/gh11/boards.png. Test A, Neon Arcade, with glow off against B, geometric glass. Verify dense action and the small role indicators before choosing. No production changes. |
| #12 | #2, #3, #11 | Next after #11 approval, review and integration. Keep the motion lab separate. |
| #13 | #5, #6, #7, #8, #11, #12 | Wait for visual direction and motion work. Inspect flash, timer and role labels at gameplay scale. |
| #14 | #4, #5, #7, #8, #13 | Wait for HUD and observe the tutorial with a fresh pair. |
| #16 | #13, #14, #15 | Presentation, tutorial and real two-player validation still required. No publishing. |

Resume from the local branch and ledger. Do not select issues solely because they remain open or redispatch an existing workspace. The [overnight procedure](README.md) explains the isolated clones and safeguards.
