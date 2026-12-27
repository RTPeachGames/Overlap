# GH-1 · Opening the jam game in Unity 6.7

Start from the isolated migration of final `60c3e2ac57e78e08004500457ea5c5cc22c28f6d`. See the [pre-upgrade audit](BASELINE.md) and [original call paths](ARCHITECTURE.md). Only the target editor was installed, so the upgrade was direct from 2021.1.16f1. Use [Unity 6.7 LTS](https://unity.com/blog/unity-6.7-lts-is-now-available) [6000.7.1f1](https://unity.com/releases/editor/whats-new/6000.7.1f1) (`d6f3d73be958`), pinned in `Overlap/ProjectSettings/ProjectVersion.txt`.

## Run and build

Open **Overlap/** in that editor. Let package resolution and Visual Scripting node generation finish. Open **Assets/Scenes/Opening Screen.unity** and press Play with the Game view focused. Keep legacy input and the enabled build order **Opening Screen → Tutorial → Game → End screen**. Index 3 is available for direct inspection. Death reloads Game.

For a clean local Mac check, install MacStandaloneSupport, set `U` to the pinned editor executable and run from the repository root in a fresh shell. The copy keeps importer rewrites and build output out of source control.

```sh
OUT="$(mktemp -d)"
mkdir "$OUT/candidate"
cp -R Overlap/Assets Overlap/Packages Overlap/ProjectSettings "$OUT/candidate/"
"$U" -batchmode -nographics -quit -projectPath "$OUT/candidate" -logFile "$OUT/import.log" &&
"$U" -batchmode -quit -projectPath "$OUT/candidate" -buildOSXUniversalPlayer "$OUT/Overlap.app" -logFile "$OUT/build.log"
```

Check exit status and both logs for package, compiler, asset and shader errors. Look for `Build Finished, Result: Success.` before trying the local player. Do not overwrite the inherited jam players or ZIPs.

## What changed

| Dependency | Jam → pinned |
| --- | --- |
| URP / Core | 11.0.0 → 17.7.0 |
| uGUI | 1.0.0 → 2.7.0, now provides TMP (removed standalone TextMeshPro 3.0.6) |
| Visual Scripting | 1.6.1 → 1.9.13 |
| Test Framework / Timeline | 1.1.27 → 1.9.0 / 1.5.6 → 6.7.0 |
| Pixel Perfect / SpriteShape | 5.0.1 → 6.0.0 / 6.0.1 → 17.0.2 |
| Sprite / Tilemap | Both remain 1.0.0 |
| Collab Proxy / Rider / Visual Studio | 1.7.1 → 2.15.0 / 3.0.7 → 3.1.2 / 2.0.11 → 2.0.29 |
| VS Code integration | Dropped 1.2.3, no game dependency |

The manifest and lock agree on all 51 direct versions (66 resolved). The editor module list drops VR and adds accessibility, adaptive performance, localization runtime, 2D physics core, smart strings, sprite mask, TetGen, Timeline foundation and vector graphics. No new gameplay package. Keep the three upgraded URP quality assets on the existing ForwardRenderer. Graphics settings now reference the URP global settings and default volume profile. Keep the editor's TMP settings and fallback font migration. Clean import can reserialize sprite metadata and example materials locally. Avoid committing those incidental rewrites or build-time shader prefilter changes.

- Removed unused imports only in PlayersManager and PlayingBlock (editor APIs), FrogPlayer (Eventing), GameManager (SocialPlatforms) and PlayingBlock (X509). SimpleCameraController guards its editor call. ReadmeEditor lives under Editor.
- Inspector Gadgets Lite blocked compilation at `Misc/Shortcut.cs:74` (CS0619, obsolete InstanceIDToObject). The plugin provided inspector conveniences. No project references to its names or metadata GUIDs remained outside the plugin. Retired the plugin, its DLLs and paired metadata together. Kept SampleScene, TutorialInfo and example assets.
- Removed the tracked Visual Scripting node database and its generated metadata. A clean import regenerated it. Keep application variables, graphs, AOT stubs and link.xml. All 312 retained jam metadata GUIDs match final. The two new asset GUIDs are unique.
- Preserve ArtNoga / OVERLAP and the End screen credits. Before distribution confirm rights and attribution for jam sprites, music, shots, Josefin Sans, template content and inherited binaries (including any bundled Inspector Gadgets). Check the included Liberation Sans OFL notice. The migration grants no new rights.

## Local acceptance · 27 December 2026

Clean recheck import and macOS arm64 player build both exited 0. Build log reported Success. Import warned about legacy importer versions, including example meshes and textures. No gameplay or input implementation changed. The standalone Editor UI still requires the owner's review of Unity's software terms. No 2021 Editor, Windows, controller or human pair comparison was performed.

The lead's disposable Play Mode assembly ran with Metal and seed 17, using `-batchmode -runTests -testPlatform PlayMode -testFilter LeadAudit`. One test passed with 28 successful checks. Evidence includes indices 0–3, opening graph timer, tutorial skip and goal, initial keys, blocked and supported steps, shooter movement, both shot directions, falling tick, carry, edge reset, Win, one stable swapped streak with exchanged keys and sprites, direct menu pause/resume, death reload, restart, direct End screen and R graph. The test runner adds a temporary scene. The test drove graph outputs and queued flags, starting the runner on a real single-support cell and positioning it at triggers. It does not measure keyboard latency or prove a complete unassisted win. The log shows a write EPIPE after successful test completion and XML output. Earlier editor-update probes also saw a QuickSearch exception reproduced in a blank project.

The lead separately exercised Space, W/S, A/D, Left, Escape and R through the window of a trial Mac build. Space advanced and skipped, the shooter moved and fired from both sides, and the runner rode a leftward shot. After Escape the board reset and stopped responding to movement. R returned to a stalled opening transition. The persistent Escape graph and scaled pause are suspects for #5. This differs from calling MenuController.Pause directly. No jam behavior was repaired here.

Overlapping Hook and ZigZag cells occupied (-5.5, 1.5) together during the seeded test. Do not assume a particular parent wins that contact. Also, a newly spawned cell can overlap the goal before descending. Earlier test fixtures assumed unique support, immediate safe height or exactly four test scenes and failed. Corrected the fixtures only. Editor queued keystrokes failed to register in early harnesses.

Camera renders external to Git under the session's checks2 folder are 01-opening, 02-tutorial, 03-game, 04-support, 05-swap, 05b-swapped and 06-end (PNG, 1600 × 900). These are migrated baseline frames and may exclude overlay UI. See the morning report for the evidence index.
