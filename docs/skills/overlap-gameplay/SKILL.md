---
name: overlap-gameplay
description: Trace and verify Overlap changes to runner support, shots, pooling, progression and role swaps.
---

1. Read [the call paths](../../investigation/ARCHITECTURE.md) and [migration observations](../../investigation/MIGRATION.md). Recheck the affected serialized fields in both Game and Tutorial. A graph in an asset can differ from the live embedded graph.
2. Follow the input through FrogPlayer or Player2, then the scaled coroutine, trigger, pool or TetrisRoot broadcast it reaches. Trace GameManager.NextLevel through PlayersManager.OnLevelStart. Preserve the hierarchy receivers and key/sprite exchange.
3. Record the seed where available, scene, starting positions, pending inputs and clock. Separate observed changes from proposed tuning. For new rules isolate the deterministic step from Unity sampling and presentation.
4. Test the changed transition and its inverse or reset. Include a second role swap for controls, pool reuse for block changes and pause/reload for timer changes. Record any forced state separately from a natural run.
