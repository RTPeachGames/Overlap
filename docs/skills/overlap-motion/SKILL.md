---
name: overlap-motion
description: Author and validate source-controlled Overlap animation and presentation without changing jam gameplay.
---

1. Identify the cue, its gameplay event, the target scale and whether the effect must cancel on disable, pause or role change. Check approval for visual changes. Keep the two roles distinguishable in a still.
2. Use existing Unity clips for sprite motion. For a vector UI experiment follow the [isolated Rive preview](../../DEVELOPMENT.md#rive-preview) and the installed rive skill. Edit RML directly, retain IDs and check draw order. Do not bind a game rule to animation completion.
3. Verify source and compare initial, transition and settled frames at gameplay scale. Inspect clipping, overlap and reduced motion. Check the Unity import and Console separately from the CLI render.
4. Record source, tool versions, export steps and evidence under Temp/. Preserve attribution, asset GUIDs and paired metadata. Keep prototypes out of build scenes until approved.
