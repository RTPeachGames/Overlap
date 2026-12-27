# Local integration ledger · 27 December 2026 EET

GitHub issues remain open. Local completion is tracked here. Only a verified integration unlocks dependencies. See docs/investigation/PLAN.md for the reviewed graph.

| Issue | Base | Local result | Verification and dispatch |
| --- | --- | --- | --- |
| #1 | 5109ebf | e880092fa198be323f23cdbe19aad046cfc18a9e integrated | Lead recovered the candidate after Computer Use interrupted the first worker and its single retry. Clean import, arm64 build, Metal Play Mode 1/1 with 28 checks, 602 project files matched, 312 retained GUIDs unchanged. Trial player keyboard check, pause defect recorded. Lead removed label. See [migration evidence](../investigation/MIGRATION.md). |
| #2 | b1466ae | fbcbbbed17db37ee36d0e9c95ccc104a4ae242c7 integrated | Worker removed label and left Temp/symphony-report.md because its Git metadata was read-only. Lead verified global setup and custom export, corrected guide and committed the reviewed 18 files in GH-2. Both clean imports passed 2/2, plus Pipeline 2/2. [Setup](../DEVELOPMENT.md). |

## Setup verification

On this Mac the lead installed the official Unity plugin via `unity setup codex --non-interactive --json` after a dry run. Repeat dry run reported 0.1.12-beta already installed. Unity CLI and Pipeline skills inspected. Use a fresh Codex session to load the plugin. No CLI update or LFS install. No current tracked asset needs LFS. Two historical UserSettings files remain tracked. Check for local changes before staging. No fresh OS onboarding test.

The lead repeated both smoke commands from the #2 guide. Checked candidate scripts, animation and project changes byte for byte. Unity 6000.7.1f1 matched all 52 pins. See Verify2/Temp/smoke-mcmikpsh and smoke-hxo56v0h (opt-in Rive), each with results.xml and editor.log. Both returned 0 before UPM shutdown EPIPE. License refresh diagnostic appeared, entitlement resolved. In the latter project Pipeline 1.2.0 reported ready, up to date, two live test passes and Game frames 3037 → 3338. Captured game-board.png. The default 640 × 480 Game view crops the sides. See live-aspect.png in the session root for a separate 16:9 camera check.

Verified identical RML with Rive 1.16.0 and exported locally, 10,716 bytes, no scripts to sign, watermark warning. Rive Unity 0.6.1 resolved to b2c19c636d5b98af539dcf7abb94c83f280633d4. Initial custom low-level Metal readback blank, later reads showed movement but vertical orientation differed from CLI. Use the actual widget for comparison. The guide's unmodified preview script rendered the custom import over Game (preview1–5.png in the Rive smoke directory). Both positions, rotation and crossing visible. Zero final Console warnings or errors since cursor 0. Closed the scratch Editor cleanly. No production animation or live scene edit.

## Art review · #11

Base f0f6239. Isolated local checkpoint 93c904cf81b41ba12c72f169a238784931bf2cdb in GH-11 only. **Pending human review, no integration.** Worker removed label. See docs/art/README.md, boards.svg and Temp/gh11/boards.png there. No production assets. Lead checked the rendered studies, matching 54 occupied locations, two crossings, the Hook preview and grayscale role exchange. XML references and local links resolve. Measured scale independently in Unity (see [geometry](../investigation/ARCHITECTURE.md)). Recommend testing A with glow off. Check tiny arrows under the runner and compare B's bright capsules with player markers at 24 px. Human recognition in motion and direction approval are open. #12 and downstream visual work stay gated. #3 depends only on #1 and #2.

## Simulation · #3

Base 0fd2ab4. Integrated 85ea6493f362ffd0e117446d32ff92d3f4c85326. Worker removed dispatch label, left Temp/symphony-report.md after index.lock denied. Lead reviewed the 25 files, verified against the exact project and committed in GH-3. See [grid and replay v1](../GRID.md). No scene, prefab, package or input settings changes.

- Before extraction the lead's Game probe passed 14 checks including boarding from spawn, carry, pause, edge, both shots, two forced wins and forced death reload. Initial fixture failed exact float equality. Observed −2.500001 at start, corrected to 0.01 tolerance. See reference2/notes.md outside Git.
- Worker reported 20 rule tests plus two smoke cases, a temporary scene test including death reload, and 325 unique GUIDs. Lead independently ran 22/22 Edit Mode, arm64 Mac build success and 1/1 temporary Metal Play Mode in Verify3/final. Checked seed 0 against actual sprites and positions for 11,648 units, 21 view reuses, Tutorial exit at tick 163 and Game swaps at 125 and 304. Injected role inputs via Advance, then checked automatic update and menu pause/resume. Five camera captures in play-final. No physical input or human latency comparison in this test.
- Lead also ran Verify3/stress with Unity's bundled Roslyn and Mono. Across 256 seeded runs plus the two routes, replay matched events, state and pieces on 104,747 ticks. Only the original two authored wins were tested in Unity. The last-lane fallback still needs a progression sweep. Existing Escape and restart defect remains with #5.

## Controls review scope

For #4 check actual Input System actions and binding isolation for a shared keyboard and two independent Gamepad devices through Play Mode, including both roles and pause. The editor bundles com.unity.inputsystem 6.7.0. See its Documentation~/Testing.md and write-tests.md for event injection. macOS GameController reported zero physical controllers at preflight. Distinguish software verification, keyboard use and untested hardware. Human co-op sessions remain a separate gate. Preserve Opening, Tutorial skip and pause/restart graphs when choosing input handling.

## Input · #4

Base a725b92. Integrated 746239886bd92e553212f7239ace6d4599085bb4. Worker removed dispatch label, left Temp/symphony-report.md after index.lock denied. Lead reviewed the 29 files, compared the tested snapshot and committed in GH-4. [Controls, timing and replay v2](../GRID.md). v1 recordings are rejected.

- Verified actual action maps using Unity Input System 6.7.0 test devices. Software controls acceptance covers keyboard and two independently routed pads, D-pad and stick, unplug/replacement, pause-held, both swaps and shot buffering. No physical gamepads connected. Hardware handling, human co-op and latency still require separate testing.
- Initial worker Play Mode 2/4. Centered a still-held stick in the test, used isolated InputTestFixture and aligned clocks. The lead also saw missing keyboard events from an unfocused batch Editor. In the temporary harness routed devices to Game View for the duration of the test only. Its initial combined run leaked the prior Game scene into the next additive test. Added fixture cleanup. Measured initial cooldown below the lower camera edge, now beside shooter. Checked actual bounds at both limits on both boards.
- Lead Verify4/checked clean Edit Mode 28/28, Play Mode 5/5, arm64 Mac build success. Added two scratch probes and reran Play Mode 7/7. Each 304-tick seed 0 route reached two wins and rendered with identical recorded input on keyboard and separate gamepads. Automatic update checked after the routed steps. See play-devices for captures. Editor log also has XML documentation loader ThreadAbort during domain reload and shutdown UPM EPIPE. Mac player opened with Metal at 960 × 540 and logged a non-root DontDestroy warning. Desktop window access timed out. No standalone keyboard pass claimed for #4.

## Rounds · #5

Base acd201e. Integrated e558e56d5eebb9b33eaa2bee5cbcb54abece3501. Worker removed label and left Temp/symphony-report.md. Lead verified all 12 changed files against the candidate, then committed in GH-5. Music graph diff removes only the Escape event, its LoadScene invocation and connecting control edge. Existing GUID unchanged. Replay v3 renews shot cooldown and preview at wins.

- Lead Verify5/final clean 33/33 Edit Mode, 6/6 Play Mode, arm64 Mac build success. Temporary play-routes 1/1. Seed 0 shared keyboard and two gamepad routes each reproduced all 1,160 ticks and seven wins, with duplicate, stale and future notifications, edge expansion, view release, both control mappings and the second route's animation disabled. Tick 1,160 reached Ready. Spawning continued. Checked menu pause/resume, queued actions cleared, paused restart, scaled opening timer and paused tutorial skip into a running Game via graph outputs. Unassisted co-op, actual Escape/R and controller hardware remain unverified. Worker also tested Game death and duplicate death after a restart.
- Roles invisible in early renders. Verified the legacy TMP shader expected texcoord1.y while the installed package supplies texcoord0.w. Game label now adapts vertex data locally. Reviewed worker's Temp/smoke-32uwas53/check-swap1960.png and check-swap2640.png showing the correct alternating roles. At 4:3 the jam preview is still cropped. Existing warning about non-root DontDestroy and the Editor XML documentation abort on domain reload remain. The lead's first external harness had a missing brace, corrected before use. An extra instrumented player stalled during loading and batch ScreenCapture returned a null texture. No standalone image verification claimed. The clean build contains no local probe.

## Scoring · #6

Base 233124c. Integrated e5d431c14613321f9d52bd19e487808ccc0883ce. Worker removed label and left Temp/symphony-report.md. Lead verified all nine files and committed in GH-6. See [score rules and checks](../GRID.md). Results replace death reload in Game. Space retries, R returns to Opening. Score counts interactive Ready and Active time. Rank equal stage counts at the last clear, excluding the failed attempt. No official leaderboard.

- Verify6/final clean candidate 37/37 Edit Mode, 7/7 Play Mode, arm64 Mac build success. Independent play-timer 1/1 with a paused interval, a repeated bonus ID, a penalty, a win, falling carrier, death, frozen score and direct retry. Measured 1,425 ms against 1,425.27 expected, 1,366 adjusted. Domain reload XML documentation ThreadAbort. Worker smoke initially blocked by UPM socket permissions, then 2/2 on licensed batch run. Worker reviewed 360,000 simulated frames and quarter-speed cadence. Actual Focus and collectible producers remain #8 and #7.
- Reviewed GH-6 Temp/smoke-ixzbxcbx/final-swapped.png and final-results.png. Two clears, 11,060 ms raw, −2,750 bonus, +500 penalty, 8,810 adjusted and last clear 6,544. Injected adjustments. No physical input or 16:9 player check here.

## Time Knots · #7

Base 0619e89. Integrated 03e40fb29de608c89d79cd897d863a568cf666f7. Worker removed label and left Temp/symphony-report.md. Lead reviewed the nine files, compared the tested snapshot and committed in GH-7. The first fall and third successful shot are prototype offers. Each is worth two seconds. No Tutorial offers.

- Verify7/checked 42/42 Edit Mode, 8/8 Play Mode, arm64 Mac build success. Independent play-knots 1/1. Verified exact marker cells, preview, removal, accepted bonus IDs and duplicate rejection. Unity reported chime playing on ticks 69 and 99 (44,100 Hz, 14,700 samples, peak 0.426). Reviewed GH-7 Temp/smoke-1vc78u70/knot-preview.png, knot-58.png and knot-99.png. Preview reused a score in the harness, other two captures scaled from 4:3. No acoustic mix, native widescreen or human readability verdict.
- Verify7/stress checked 256 seeds × 1,500 ticks of sustained alternating fire, two offers per stage and no parked awards. Seed zero took a one-step detour on tick 99 and cleared at 125 with four seconds credit versus two without it. Delaying the last Up missed the clear window. Nominal times use 100 ms per step. No claim about human balance. Initial worker UPM sandbox failure and Editor reload ThreadAbort remain in logs.

## Shared Focus · #8

Base 0322afb. Integrated 90f1f5a51f654de6722bf83142b4b4eefa9157b7. Worker removed label and left Temp/symphony-report.md. Lead verified all 15 files including the reported checksums and committed in GH-8. [Replay v4](../GRID.md) records Focus settings and the ninth input bit. Game defaults here are two shared charges and three seconds at half board speed. #9 separately prototypes one starting charge.

- Verify8/checked 52/52 Edit Mode, 10/10 Play Mode and arm64 build success. Independent play-focus 1/1. Seed 0, simultaneous Q and Right Shift or both gamepad south buttons on the winning Up at tick 125. Each route spent one charge, swapped, preserved 30 ticks through pause, and reached 22 ticks remaining on automatic update. Unscaled timer error below 0.1 ms in both measurements. Scratch device routing in unfocused Editor only. No hardware verification.
- Verify8/stress ran 356,400 ticks across 1–99% board speed and replayed all 99 traces. Independent integer checks for falling and shot movement, 14,393 fall spawns, unchanged shot timing, shared stock and pauses. Confirmed live active and recharge HUD captures under GH-8 Temp/smoke-dqpln46n. First worker UPM socket denied, later smoke passed 2/2. Temporary worker NUnit runner needed an unsupported TestMessage removed. XML loader ThreadAbort during lead Play Mode reload.

## Stages · #9

Base 8bd1d62. Integrated 5c98b882819d81f530d8395e0088b0fc4c9f651d. Worker removed label and left Temp/symphony-report.md. Lead verified all 13 files against checksums, compared tested project and committed in GH-9. [Stage data and replay v5](../GRID.md). One starting Focus, timed recharge and milestone grants. Endless repeats the last challenge without repeating its rewards. Finite Trial and Second Chance default off. No rescue balance decision without co-op.

- Verify9/checked clean candidate 63/63 Edit Mode, 12/12 Play Mode, arm64 Mac build success. Independent play-stages 1/1. Seed 0 replayed ten stages with keyboard actions in 1,662 ticks, ten adjustments, identical recording. Two software gamepads finished the five-stage trial at 824 with 10 s of bonuses, earned rescue still banked, no swap on final goal, frozen result and fresh retry. Assisted replay advances faster than wall time. Reviewed GH-9 Temp/smoke-_w17lhp6/trial.png and rescue.png. +5 s notice and penalty visible, board washed out during the swap flash. Check this in motion. No physical input or paired session.
- Verify9/stress 10 64 2 searched runner paths against scripted leftward shots. All seeds 0–63 cleared ten stages with runner input at most every other tick. Offline search has foresight. Worker varied 150 timing combinations over 270,000 ticks. Worker first smoke socket denied, later 2/2. Temporary worker reflection test harness lacked NUnit context and its sweep needed a type correction. Unity suites passed, shutdown EPIPE and domain reload ThreadAbort in logs.
