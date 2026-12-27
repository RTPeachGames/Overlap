# Overlap jam baseline · 27 December 2026 EET

## Gate evidence

The clean local modernization checkout at 0d2c3dcb1fec4853b8edc01c6e3b1b2224e2b51f has direct parent 60c3e2ac57e78e08004500457ea5c5cc22c28f6d (origin/final, also the merge base). Git diff from final contains AGENTS.md and four docs/symphony files only. Remote tracking tips main 94fe70f and New-branch 4cc6c05 were left alone. Root player folders and ZIPs, .idea and UserSettings are inherited tracked content. Preserve ArtNoga / OVERLAP, jam art, authorship, history and credits. No license clearance inferred.

Project root is Overlap/. ProjectSettings/ProjectVersion.txt records **2021.1.16f1 (5fa502fca597)**. Only **6000.7.1f1 (d6f3d73be958)** found under Hub. No old-editor reproduction or original screenshot. No jam build executed. Everything about game behavior below is static evidence until the migration report records an actual run.

| Check before dispatch | Result |
| --- | --- |
| Git history, status, merge-base and diff | Passed as above |
| Read Assets/Scripts/*.cs, embedded Visual Scripting JSON, Assets/Scripts/*.asset, Assets/Scene_keyboard_interaction.asset, Assets/Scenes/*.unity, Assets/Prefabs/*.prefab and .meta GUIDs | 332 tracked asset metadata files. No asset or directory missing its adjacent meta. Resolved nested display and shape bindings. This scan does not prove runtime deserialization. |
| ProjectSettings/EditorBuildSettings.asset | Enabled in order 0 Opening Screen, 1 Tutorial, 2 Game, 3 End screen. SampleScene excluded. |
| Packages/manifest.json, packages-lock.json and ProjectSettings (GraphicsSettings, QualitySettings, Physics2DSettings, TimeManager, ProjectSettings, TagManager) | URP Forward Renderer, legacy keys, trigger-based support. See [trace](ARCHITECTURE.md). |
| Editor -version and isolated -batchmode -nographics -createProject probe | Exit 0, LicensingClient resolved entitlements and updated license. New scratch project only. |
| Scratch Editor test asserting Application.unityVersion, bundled test framework 1.9.0, -runTests -testPlatform EditMode | Exit 0, NUnit XML 1 passed, 0 failed. No project test suite identified. Overlap import, compile, Play Mode, visuals, sound and players still unverified at this gate. |
| Tool checks | macOS 26.6.2 arm64, Xcode 27.3 (27C47), Git 2.54.0, gh 2.108.0, Codex CLI 0.180.0-alpha.5.1, Unity CLI 1.0.1, Symphony 0.0.3, Rive CLI 1.16.0 and Editor 0.9.1325. [Inventory](TOOLS.md) |
| GitHub CLI read and re-read | Same 16 open issues, only #1 labeled symphony. [Dependencies and decisions](PLAN.md) |

Next safe action is isolated #1 only. Preserve both input paths, assets and renderer. Include graphics-backed Play Mode evidence before integration. Keep candidate and logs outside this checkout. Refer to the eventual local morning report for later results.
