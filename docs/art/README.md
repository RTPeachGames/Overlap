# OVERLAP · Block and player studies · GH-11

> **Archived concepts.** These studies document the early design review. The live game uses different controls and visuals. See [the playtest guide](../ARCADE.md) for the current build.

**Original brief.** These are original, editable studies for ArtNoga / OVERLAP. Preserve the jam artwork, authorship and End screen credits. No production sprites, prefab edits, gameplay changes or external assets are included.

[Open the comparison at natural size](boards.svg). Use 100% zoom with fit-to-window off. Scroll if needed. Read the upper pair first, then try the lower pair without looking at the key.

![Neon and glass studies of the same crossing, with smaller grayscale role-swap views below](boards.svg)

## What changes between A and B

| Cue | A · Neon arcade | B · Geometric glass |
| --- | --- | --- |
| Falling support | Bright slab, clipped feet, dark downward V | Translucent-looking square, top reflection, down triangle and sill |
| Shooter support | Dark dart with a notched tail and double chevron | Solid horizontal capsule with a dark shaft and arrowhead |
| Next shape | Symmetric notches, empty centres, open corner frame | Blank capsules, separate inset tray |
| Dense groups | The silhouette still points along the row without glow. Adjacent halos can close a gap. | The rounded ends leave dark space between shots. Bright capsules compete with player markers in grayscale. |

**Recommendation for playtesting — A.** The dark shot interiors leave the white numbered players prominent and the tail gives a second direction cue. Keep the gaps dark and try it with glow disabled first. B is worth testing if players lose the edge between adjacent darts. These are observations from stills. Recognition during motion needs a pair of players.

## Reading the frame

- **Players.** Diamond 1 stays with arrows and circle 2 with WASD. The numbered badge inside the field and the RUN tab on its row identify the runner. The bracketed badge at the left rail identifies the shooter. The lower pair exchanges roles and fire labels together. Keep the badge centred in its role marker except for a small optical inset to clear crossing arrows.
- **Support.** A continuous bright outline means a supported cell at this instant. Bare lattice with a small × means no step. From the runner, left and right have support. Up and down are gaps, even on the dashed aim row. The hatched bottom warns of the death boundary. No mark guarantees support on the next tick.
- **Crossings.** At the runner, the lower and right rim arrows show a falling Hook intersecting a rightward row. Above it a leftward row crosses a Square. Separate edge arrows preserve both directions without claiming which parent carries the runner. Repeat a single direction once for coincident pieces moving together. Keep the marks world-aligned when a shape rotates.
- **Time Knot.** One up and one right of the runner, two open loops cross at a narrow waist. A dark break separates the strands. Reserve the bottom of the carrier for its down arrow. The Knot is a proposal for #7. It grants no support of its own.
- **Aim and preview.** Inward ticks flank a dashed line behind cells. A or Left fires right from the left side. D or Right fires left from the far side. The preview shows the same four-cell Hook for either choice, with no direction or landing prediction. Keep labels outside the grid. If the two roles share a row, keep the fire label by the rail and move RUN farther into the gutter.

## Scale and evidence

[Game](../../Overlap/Assets/Scenes/Game.unity) and [Tutorial](../../Overlap/Assets/Scenes/Tutorial.unity) use orthographic size 10. The jam squares have 16 pixels per unit and movement uses one world unit. At height H a cell spans H / 20 pixels. Each upper panel crops the sides of a 1600 × 900 composition to 760 × 900, leaving the full 45 px pitch. The lower frames are 640 × 480 at 24 px. The field is centred for comparison. The side labels are proposed placement.

At streak 2 the shot origins are 6 + 2 × 2 = 10 units apart. Nine cell centres lie strictly between them. Both studies hold the same crowded layout, width and streak fixed, even for the swapped badges. This isolates identity changes. It is a synthetic stress case with no seed or simulated win. It does not show a live spawn sequence. Compare the [original call paths](../investigation/ARCHITECTURE.md) and [observed overlapping supports](../investigation/MIGRATION.md).

## Reusable conventions after approval

Use these sRGB starting values. Keep the same silhouette and glyph with effects off.

| Token | A | B |
| --- | --- | --- |
| Field overlay | `#060D1D` at 73% on `#0B102A` midtone | Same overlay on `#172631` midtone |
| Fall face / edge / glyph | `#92E7DF → #44AFFF` / `#AEFFFF` / `#091738` | `#527E84 → #213E4A` / `#A8E7E1` / `#F3FFFD` |
| Shot face / edge / glyph | `#4A1646` / `#FF81CC` / `#FFE0F4` | `#FFFAF0 → #C5B398` / `#FFF5DD` / `#1A2835` |
| Aim / Knot | `#BC99FF` / `#FFED72` | `#9CC4CC` / `#FFCC72` |
| Badge / ink | `#FFFFFF` / `#080F21` | Same |

- **Sprites.** Use centred, one-unit square frames. For new source art use 90 × 90 at 90 PPU, two source pixels per 900p pixel. Keep a dark gap between neighbours, 2.5–3.5 px outlines and at least 4 px direction strokes at 900p. Check at 24 px after filtering. Bake the glass facet into the face. Name by purpose, e.g. `Cell_Fall`, `Cell_Shot`, `Mark_Down`, `Mark_Right`, `Badge_1`, `TimeKnot`. Mirror the shot art only.
- **Materials and order.** Use a shared transparent unlit sprite material compatible with the existing URP ForwardRenderer. Draw lattice, aim, optional soft halo, support face, glyphs, Knot, then player and role labels. Keep crossing arrows exposed at the rim. Use one composited face per location to avoid additive stacking. No blur, animation or bloom is required for meaning. Avoid per-cell material instances.
- **Prefabs.** Preserve the existing UnitBlock tags, child renderers, pivots, trigger sizes, GUIDs and Display overrides across Square, Row_4, Plus, ZigZag and Hook. [PlayingBlock.ColorBlock](../../Overlap/Assets/Scripts/PlayingBlock.cs) writes the child sprite. A future presenter must account for that write and [EdgeDetection](../../Overlap/Assets/Scripts/EdgeDetection.cs) disabling colliders. Draw support only from valid game state. Clear marks on disable and pool reuse. Keep preview art separate from live colliders and match [GetDisplayBlock](../../Overlap/Assets/Scripts/MenuController.cs). Follow [PlayersManager](../../Overlap/Assets/Scripts/PlayersManager.cs) for the exchanged identities and [Player2](../../Overlap/Assets/Scripts/Player2.cs) for shot origin. Presentation must never choose support, change input or delay a swap.

## Decision record

**At the time of the study**, neither direction had been approved. Before production, record the reviewer, date, exact revision of the sheet, chosen direction, requested changes and accepted exceptions here.

Ask each player independently to locate the runner, name the possible immediate steps, point out each crossing direction, find the Knot, predict the next footprint and identify both firing sides. Repeat in grayscale with roles exchanged. Record misses separately for A and B, especially the small arrows under the badge. Check the same cues during motion and after a swap in a future playable prototype. Keep human sign-off separate from automated layout checks.
