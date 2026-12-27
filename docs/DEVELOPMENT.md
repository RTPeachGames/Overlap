# Overlap development on macOS

Run from the repository root on an issue branch based on local modernization. The project is `Overlap/`. Read the [audit](investigation/BASELINE.md) and [migration](investigation/MIGRATION.md) first. Use one owner per file group and choose tests by impact, adapted from [PuzzleMaker](https://github.com/RTPeachGames/PuzzleMaker/blob/HEAD/AGENTS.md) and [PuzzleMaker-React](https://github.com/RTPeachGames/PuzzleMaker-React/blob/HEAD/AGENTS.md).

## First setup

The lead handles installations, account access and terms. Reuse existing tools. On Apple Silicon install Xcode command line tools, Git, Python 3.9+ and [Unity 6000.7.1f1](https://unity.com/releases/editor/whats-new/6000.7.1f1) (d6f3d73be958) through Hub. Confirm licensing in Hub. No player module is needed for Edit Mode. The smoke command uses the standard Hub location. For another installation set `U` to that patch's Editor executable.

Use the [official CLI](https://docs.unity.com/en-us/unity-cli/use-unity-cli), [Codex](https://developers.openai.com/codex/cli/) and [Unity plugin](https://github.com/Unity-Technologies/unity-agent-plugin). For missing tools on a Homebrew Mac use `brew install --cask unity-cli`, `brew install --cask codex` and `brew install git-lfs` individually. Never mix installers for the same tool. Check versions and sign in locally without copying secrets into the checkout.

```sh
git status --short --branch
git --version
python3 --version
unity --version
unity editors --installed
unity doctor --ci
codex --version
codex login status
unity setup codex --dry-run
git lfs version  # required only before working on LFS sources
```

With CLI 1.0.1, review the dry run for user scope and `alreadyInstalled`. If missing, the lead runs `unity setup codex` once. Start a new Codex session, repeat the dry run and confirm that the Unity plugin and skills are available. Record a skills-only fallback separately. Check `unity skill show` for the CLI guide. If diagnostics fail check PATH, the exact Hub patch, licensing, registry access and UPM socket permissions. Keep diagnostics private.

## Smoke test

```sh
python3 scripts/smoke.py --check
python3 scripts/smoke.py
```

The first command checks the Editor version and direct package locks. The second copies Assets, Packages and ProjectSettings to a unique ignored `Temp/smoke-*/Overlap`, imports, compiles and runs the OverlapSmoke Edit Mode fixture. Expect both tests passed in results.xml beside editor.log. Inspect the log for compiler, resolution and importer errors even with exit 0. A missing, skipped or failing case fails the command. The tests cover enabled scene order and asset GUIDs, plus both serialized player bindings in a preview of Game. They do not simulate input. Keep evidence through review. Each clean copy can consume over a gigabyte.

The manifest and UPM lock pin Pipeline 1.2.0, Test Framework 1.9.0, URP 17.7.0 and uGUI 2.7.0. Pipeline arrives on import. To reproduce its addition in a disposable copy missing the dependency, use `unity pipeline install --version 1.2.0 --project-path "$P"` with the Editor closed. Keep ForwardRenderer, the current camera and animation clips. Use Both for input handling with [Input System 6.7.0 controls](GRID.md#local-controls) and legacy scene graphs. Defer Renderer2D, PrimeTween and Cinemachine until a scoped consumer and compatibility test justify each change. No third-party MCP is required. Consider the existing bridge only after documenting an official tooling gap and reviewing its permissions with the lead.

For deterministic seed sweeps, licensed CI, camera captures and the required paired playtest, see [gameplay QA](GAMEPLAY-QA.md). Run `python3 scripts/smoke.py --gameplay` for both Unity suites after smoke.

## Local Web player (GH-17)

Use the licensed macOS Editor above with **Web Build Support** for 6000.7.1f1. Run from the repository root with Python 3.9+. Set `U` to the Editor executable if Hub is installed elsewhere.

```sh
python3 scripts/web.py check
python3 scripts/web.py build
```

Run the exact `python3 scripts/web.py serve Temp/web-…/Web` command printed on success. Open its **http://127.0.0.1** URL in a desktop browser. The port is chosen automatically or you can append `--port 8080`. Keep the terminal open and stop with Ctrl-C. Opening the HTML directly skips the HTTP headers.

Each build copies only Assets, Packages and ProjectSettings into a new ignored `Temp/web-*/Overlap`. The script adds `scripts/OverlapWebBuild.cs.txt` as an Editor entry point only in that copy. Unity 6000.7.1f1 rejected `-build` without an active build profile in the clean-copy test. Instead the script uses `-buildTarget WebGL -executeMethod OverlapWebBuild.Build` to build the enabled scenes in order (Opening Screen → Tutorial → Game → End screen). The Mac project's target and packages stay in place. Check the adjacent `build.log` for import, licensing, compiler and build errors. Keep the whole run directory local through review.

Use this script for the browser player. The soundtrack and role scratch come from existing scene clips. The script bakes eight synthesized effects into imported audio assets under `Assets/Resources/WebMix` in the disposable project. A direct Web build from the working project omits them. This avoids relying on runtime sample writes in WebGL. The build enables preloading and checks all eight generated clips before packaging. The web output uses the project's Gzip compression with no decompression fallback. After Unity finishes, the Python driver sizes the desktop wrapper to fit the available browser width and height at 8∶5 with room for the fullscreen control.

**Lead playtest**

1. In Network, verify 200 responses for the loader and framework (`application/javascript`), data (`application/octet-stream`) and Wasm (`application/wasm`). Expect `Content-Encoding` of `gzip` for `.gz`, `br` for `.br` and none for plain files. The server follows Unity's suffixes with Decompression Fallback off. If decoding fails, record the browser, filename and headers.
2. Confirm the arcade title appears. Click the canvas to focus and allow audio. Use Space for the guide and Space again to skip, or Enter at the title for Game. Move the runner with arrows, aim with W/S and shoot with A/D. Listen for music and action cues after the gesture.
3. Use P to pause and resume. Check that the board stops and controls and audio recover. Try Escape in windowed mode because the browser may reserve it in fullscreen. Record console errors and any input or audio limitations. Repeat the play check in the existing macOS player.

For offline tooling tests run `python3 scripts/test_web.py -v`. These simulate Unity and HTTP requests without starting an Editor or listening on a port. A real build and browser playtest are separate checks. This experiment is local only.

## Live Editor

Set `OUT="$PWD/Temp/smoke-XXXXXXXX"` with the directory name printed by the smoke command. Use the same terminal for these steps. Target only your disposable copy. The graphics-backed batch Editor has no native UI. Leave out both `-quit` and `-nographics`. Keep the CLI connection local.

```sh
P="$OUT/Overlap"
U="${U:-/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity}"
"$U" -batchmode -projectPath "$P" -logFile "$OUT/live.log" &
unity status --project-path "$P" --until-ready --timeout 120
unity command --project-path "$P" console status
unity command --project-path "$P" editor status
```

Confirm project, version, ready state, stopped Play Mode and clean scene. Save the Console cursor in `CURSOR` (e.g. `CURSOR=0` only if reported). Never clear the Console. Run one step at a time and inspect the results. On failure check live.log, `unity pipeline editors` and Safe Mode compile errors. A sandbox can hide a running Editor. Never target another project to work around that. For version-specific command help use `unity command --project-path "$P" --detail full`.

```sh
unity recompile --project-path "$P"
unity command --project-path "$P" test run -- --mode editor --filter-type Assembly --filter Overlap.EditorTests
unity command --project-path "$P" scene open -- --path Assets/Scenes/Game.unity
unity command --project-path "$P" editor.playmode start
unity status --project-path "$P" --until-ready --timeout 60
unity command --project-path "$P" job wait -- --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 10
sleep 5
unity command --project-path "$P" capture game_view -- --source camera --overlay false --output-path "$OUT/game-board.png"
unity command --project-path "$P" console get -- --since "$CURSOR" --level warn
```

Require `met: true`, advancing frames and a visible board. This camera view excludes overlay UI. For HUD checks use `--overlay true` and the reported Game view dimensions. This starts Game directly. Use [the opening route](investigation/MIGRATION.md) for a full human playthrough. Run the optional preview below before cleanup. On failure also clean up the session you started, checking state first.

```sh
unity command --project-path "$P" editor.playmode stop
unity status --project-path "$P" --until-ready --timeout 60
unity command --project-path "$P" console get -- --since "$CURSOR" --level error
unity close "$P" --if-saved
```

## Rive preview

For motion work reuse the [Rive skill](https://github.com/rive-app/skills) and [CLI](https://rive.app/docs/cli/getting-started). If missing, the lead can install the CLI with `brew install --cask rive-app/tap/rive-cli` and the official skill through Codex. Check `rive --version` (tested with 1.16.0), confirm the rive skill in the session and read `rive docs workflow`. Edit the RML directly and retain IDs. This two-second loop is a tooling fixture outside Assets.

```sh
mkdir -p Temp
rive Animation/RoleSwap --verify
for frame in 1 45 65; do
  rive Animation/RoleSwap --advance="$frame" --screenshot="$PWD/Temp/role$frame.png"
done
python3 scripts/smoke.py --rive
```

Compare the mint square at left, top and right with the orange ring opposite. Set `OUT` to this new smoke directory and `P="$OUT/Overlap"`. The optional run installs [Rive Unity 0.6.1](https://github.com/rive-app/rive-unity/blob/v0.6.1/package/package.json) only in that copy, checks the resolved revision and uses existing Shader Graph 17.7.0 and uGUI. The package cache alone was 557 MiB. Keep it opt-in until there is an approved use in the game.

**Lead-only export.** The offline verifier keeps the result in memory. Use an authorized Rive session for local export. This script-free sample exported unsigned. The CLI flagged a plan watermark. Keep it as a development preview. Review `rive docs publishing` and workspace permissions before signing. With approval, use a copy so account bindings stay local. Do this before starting the live Editor.

```sh
cp -R Animation/RoleSwap "$OUT/RoleSwap"
rive "$OUT/RoleSwap" --verify
rive "$OUT/RoleSwap" --publish=local --output-dir="$OUT/export"
cp "$OUT/export/role-swap.riv" "$P/Assets/role-swap.riv"
```

Use only local export. Never upload a page, push a file or commit the binary. With the Rive copy in Play Mode from the live steps, use the transient preview below. It loads the imported file through a display-only uGUI widget. Watch for the same direction, timing and shapes as the offline frames. Inspect repeated captures and Console before stopping. For human inspection, [drag the imported file into the hierarchy](https://rive.app/docs/game-runtimes/unity/getting-started) in an unsaved scratch scene and select RoleSwap / Preview.

```sh
unity command --project-path "$P" script eval -- --code "$(cat scripts/preview-rive.cs.txt)"
unity command --project-path "$P" capture game_view -- --source camera --overlay true --width 640 --height 480 --output-path "$OUT/preview.png"
unity command --project-path "$P" console get -- --since "$CURSOR" --level warn
```

To test native rendering without signing, replace the first command above with the following in a fresh Play session. Expect the package's health bar. This checks only runtime compatibility.

```sh
unity command --project-path "$P" script eval -- --code "$(sed 's|Assets/role-swap.riv|Packages/app.rive.rive-unity/Demo/RiveFiles/quick_start_health_bar.riv|' scripts/preview-rive.cs.txt)"
```

## Source control

Keep editable RML and rive.yaml under Animation, Unity clips and controllers with .meta files under Assets. Keep outputs, captures and logs under Temp. Never stage accounts, licenses, absolute local paths or import churn. Check tracked UserSettings explicitly because ignore rules only protect new files.

Use [Git LFS](https://git-lfs.com/) for new PSD, PSB, Blender and Rive REV files. Run `git lfs install --local` after reviewing existing hooks, then `git lfs pull` when needed. Check `git check-attr filter -- path/to/file.psd` and `git lfs ls-files` before committing a binary. Leave YAML, code, .meta and RML as text. Do not migrate jam archives, rewrite history or add LFS pointers without the corresponding local objects.
