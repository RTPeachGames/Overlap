# What the jam project does

Paths relative to Overlap/. The following traces are from files at final. They describe programmed behavior, without assuming that every callback fires as intended.

## Scene graph and flow

- Assets/Scenes/Opening Screen.unity, Sprite Container embedded graph. Space down sets Animator integer `:)`, then a 3.5 s scaled timer loads Tutorial. The standalone Assets/Scene_keyboard_interaction.asset instead targets Game with 0.4 s. Do not use it as evidence of the live route.
- Tutorial.unity has real actors and pooled blocks. The sneaky skip graph sends Space to Game. FrogPlayer.OnTriggerEnter2D handles ResetToturial by repositioning and EndToturial via GameManager.EndTutorial → scene index 2. Preserve those tag spellings. Opening, Tutorial and Game also have Delete → Quit graphs.
- Game.unity uses GameManager.Update for R → MenuController.RestartGame → index 0 and Escape → Pause. On Death, PlayerDied zeroes Streak, updates text, triggers camerashake and reloads the active scene after 0.1 scaled seconds. No normal route to End screen found. Its Sprite Container graph uses R → Opening Screen even though serialized TMP text mentions Space.
- GameManager.Awake guards a scene singleton. In Game, Player1, Player2, PlayerManager and TetrisRoot are children. TetrisRoot owns ObjectPooling and Block Spawner. In Tutorial, PlayerManager is a separate root. BroadcastMessage is hierarchy-dependent. Moving scripts or objects may silently drop calls because receivers are optional.

## Input, support and shots

Sources in Assets/Scripts/. PlayersManager.Start assigns arrows to FrogPlayer, WASD to Player2. ProjectSettings.activeInputHandler is 0. Both read Input.GetKeyDown in Update. No held repeat in these paths.

- FrogPlayer.cs:44–110 locks the first request (left, right, up, down priority) until a scaled 0.1 s coroutine consumes it. A zero-size Physics2D.OverlapBox at the neighboring world unit must find layer Blocks (6). Trigger queries are enabled, automatic transform sync is off, fixed step 0.02 s, maximum allowed timestep 0.1 s. OnTriggerStay2D parents the runner to UnitBlock for transport. LeftEdge/RightEdge reparent to manager and reset to Spawner on RightEdge. No explicit support arbitration.
- Player2.cs queues independent vertical flags (both can run), no explicit row clamp. Its coroutine samples at 0.2 s. Timer must exceed four ticks (0.8 s) even on the first shot. A fires right from the shooter at the left side, D fires left from x + 6 + 2 × streak. After swap the corresponding arrows fire. Preview rotation input is commented out.
- GameManager.Start and each shot randomize the preview index using Blocks.Length. MenuController.blockImage references stripped component 373271267 in Game → prefab 077a7aac53fcad64b8fc27cab7ab2cdc, source component 8537387618802588023. BlockManager.prefab has five script references in order Square, Row_4, Plus, ZigZag, Hook, matching the manager list. Unit_Block also appears nested. Shape prefabs use pivot transforms and UnitBlock children with sprite, collider and EdgeDetection. Preserve Display overrides.
- Player2.ShootBlock clones the displayed PlayingBlock under its own parent (outside TetrisRoot), tags it PlayingBlock, colors its cells with 16X16 square and starts a world-space horizontal coroutine (first move after a frame, then 0.7 s). EdgeDetection disables the outgoing cell collider by direction. BlockDestroyer destroys entering PlayingBlock objects. There is no authoritative board array or general piece collision solver in these scripts.

## Falling pieces and progression

BlockSpawner.Update uses scaled delta and one spawn when timer > interval. Game interval is 2 s, Tutorial 3.5 s. Both serialize five groups with 1, 2, 3, 4 and 5 spawn transform references indexed by Streak. ObjectPooling.Start creates 20 BlockManager instances under TetrisRoot. SpawnFromPool dequeues, activates, sets world pose, calls IPooledObject.ObjectSPawn and immediately requeues. Version2 is an alternate pool with a commented call site. BlockManager selects shape, quarter-turn and sprite via UnityEngine.Random (one light blue sprite configured). Tutorial pool flag forces index 1 and 90 degrees. Spawner sets its tutorial flag after pool callback. No seed protocol.

TetrisRoot.Awake starts scaled 0.7 s broadcasts of TetrisUpdate. PlayingBlock translates one world unit down, without grid settling. Movement of players, shots and spawns has separate clocks. On Win the runner reparents to GameManager, NextLevel moves edges outward one each, increments streak, updates TMP, triggers SwitchTime on odd or SwitchPlaces on even, then broadcasts OnLevelStart. Actor positions and spawn timer reset, PlayingBlock deactivates and PlayersManager exchanges key sets and sprites. Score property is separate from the displayed streak. No timed scoring, pickups, Focus, bounded expansion or zoom policy found.

## Presentation and audio

GraphicsSettings and quality index 2 point to Assets/Settings/UniversalRP-HighQuality.asset → ForwardRenderer.asset (4a8e21d5c33334b11b34a596161b9360). Orthographic sizes are 5 on opening/end and 10 on tutorial/game. Assets/Sprites holds player, tutorial, background, font, logo and square artwork. Assets/Animations controllers cover players, camera, gate, death warning, opening, end and swap. Also preserve Assets/Scripts/switchplaces2.anim. SimpleCameraController belongs to excluded SampleScene.

Game has PauseImage, Score (TMP), switch and pause sources, looping game-music-7408 and a play-on-awake switch clip on the transition object. C# switch/pause Play calls are commented. DontDestroy.Awake persists audio objects. Assets/Scripts/music_undestroyed.asset checks Global_Sound and also routes Escape to Game. Shot_Noise_Interaction.asset listens for A/D, checks isPlaying and selects from Shot_Audio_List via Range(0,4) with five clips assigned. The aim indicator uses an embedded FixedUpdate graph. Actual mix, duplicate persistence and rotated role sound need listening tests.

## Geometry cross-check after migration

Measured in a disposable copy with Unity 6000.7.1f1 on 27 December EET. Reproduce in Edit Mode with EditorSceneManager.OpenScene, Physics2D.SyncTransforms, Camera.main, Collider2D.bounds and SerializedObject references for spawnPoint and rotationPoint. Units below rounded to 0.01. No scenes saved.

| Scene | Camera XY | Runner spawn XY | Shooter spawn XY | Edge collider X intervals | Lower trigger top / upper trigger bottom Y |
| --- | --- | --- | --- | --- | --- |
| Game | −4.94, 0 | −2.50, −6.50 | −8.50, 4.50 | −8.64 to −8.33 and −2.78 to −2.34 | −10.02 / 9.63 |
| Tutorial | −6.42, −4 | 0.51, −10.51 | −3.49, 0.49 | −3.63 to −3.32 and 0.23 to 0.67 | −14.02 / 5.70 |

Both cameras show 20 vertical units. One cell at 960 × 540 is 27 px, at 1280 × 720 it is 36 px, at 1920 × 1080 it is 54 px. In Game the two start columns span six intervals, with five interior columns. Tutorial has four intervals. At launch use the actors' edge-child spawnPoint references. Game's saved actor positions (2.50, −5.50) and (−12.49, 4.50) differ from actual Play Mode starts. Actors snap in Start. The runner collider extends about 0.22 units above and below its center in Game. The row at y=9.5 can touch Win even though its center sits below the trigger. Keep that in mind when checking a grid implementation.

All five shape references have four unit cells. Square rotates about (0.5, 0.5). Row_4, Plus, ZigZag and Hook rotate about (0, 0). Plus has offsets (−1, 0), (0, 0), (1, 0) and (0, −1). It is T-shaped. Preserve prefab offsets and camera-relative extents when checking spawn, overlap and carry.
