# Tasks

Built from the requirements in [README.md](README.md). Tick a box when the task is merged.
Phases are in build order: each one needs the ones before it.

## Done

- [x] Unity 6.3 project, URP 2D, Input System
- [x] VContainer scopes (root, boot, menu, game) and boot flow
- [x] Signal bus, JSON save/load, player progress, scene loading
- [x] Menu with level path, placeholder level screen
- [x] `LevelParams` (seed, colors, columns, rows, fill rate) and the `LevelList` asset
- [x] Editor scene menu and time-scale slider
- [x] EditMode and PlayMode test setup

## Phase 1: Board model (Core, no Unity)

- [x] `JellyColor` and a `Jelly` type: a 2x2 sub-grid of color quarters
- [x] Valid jelly shapes: pieces of 1x1, 1x2 / 2x1 and 2x2, with a check that rejects anything else
- [x] `Board`: columns x rows of cells, each empty or holding one jelly
- [x] Board queries: neighbours, empty cells, can-place, is-full, is-empty
- [x] Clone a board cheaply (the jelly generator simulates moves on copies)
- [x] EditMode tests for all of the above

## Phase 2: Level generation and save/load

- [x] Seeded random wrapper in Core (deterministic, no `UnityEngine.Random`)
- [x] `LevelGenerator`: params to starting board, filling `GridFillRate` of the cells
- [x] Generated boards start stable: no blasts waiting to happen, jellies resting on the bottom (gravity)
- [x] Only use `Colors` different colors
- [x] Level JSON format (params plus board) and save through `FileManager`
- [x] Load a saved level and play it (editor Play button and `SceneLoader.LoadSavedLevel`; the board shows up in Phase 5)
- [x] Editor tool: set params, preview, generate, save to JSON
- [x] Tests: same seed gives the same board, fill rate is respected, save then load round-trips

## Phase 3: Core mechanics (resolver)

- [x] Drop by column: the jelly lands on the lowest free cell of the column

- [x] Color blast: after a placement, matching colors on touching edges of neighbouring jellies blast
- [x] Color expand: remaining colors in a jelly grow to fill blasted quarters (pick and document a priority rule)
- [x] Gravity: fully cleared jellies are removed and the jellies above fall
- [x] Chain reaction: loop blast, expand, gravity until the board is stable
- [x] Resolver returns a list of steps (blast, expand, fall) so the view can animate them in order
- [x] Count blasts and destroyed jellies per move (needed by the jelly generator)
- [x] Tests for each rule and for multi-step chains

## Phase 4: Jelly generation (the three slots)

- [x] Simulate placing a candidate jelly in every empty cell, using the resolver on a board copy
- [x] Left slot: 4-color jelly with the fewest blasts (chains included)
- [x] Middle slot: jelly that destroys the most jellies / clears the most space (chains included)
- [x] Right slot: 2-color jelly with the most blasts (chains included)
- [x] Candidate search that stays fast on the largest grids (about 42 ms per offer on 10x12 with 8 colors in the editor; moves with no match at the landing cell skip the simulation)
- [x] New set of three only once all three are placed
- [x] Tests for each slot's guarantee

## Phase 5: Game scene

- [x] Board view: cell background, jelly prefab drawing its 2x2 pieces
- [x] Jelly colors in a ScriptableObject palette (`JellySkin`, with placeholder art and timings)
- [x] Three tray slots at the bottom of the screen
- [x] Drag and drop with the Input System: pick up, follow the finger, drop into a column
- [x] Ghost-cell preview while dragging: highlight the landing cell of the column under the finger; a full column or a drop off the board returns the jelly to its slot
- [x] Play the resolver's steps in order with DOTween (blast, expand, fall)
- [x] Block input while a move is resolving
- [x] Make the next offer of three while the last move animates (or on a worker thread), so it never stalls a frame
- [x] Camera / board fit for any grid size and screen ratio

## Phase 6: End conditions and flow

- [x] Win: board is empty
- [x] Lose: board is full and nothing can be placed
- [x] Win and lose screens, next level / retry, progress saved
- [x] Menu to game to result and back, covered by the PlayMode test

## Phase 7: Game feel

- [x] Squash and stretch on pick-up, drop and landing
- [x] Blast particles and a short pop per color
- [x] Combo feedback that grows with chain length
- [x] Sound effects and haptics on mobile
- [x] Small camera shake on big chains

## Phase 8: Polish and wrap-up

- [x] Profile on device: no per-frame allocations during play, pooled jelly and particle objects
- [x] Tune the `LevelList` difficulty ramp
- [x] README: architecture, how to generate levels
- [x] Final pass on tests and code cleanup

## Phase 9: Powerups

- [x] Hint and Fresh Tray in `GameSession`, with tests
- [x] Powerup counts in the save, starter powerups, cap of 9
- [x] End-of-level rewards on a first win, shown on the result card
- [x] Header buttons and the editor menu that adds them to GameScene
- [ ] Run Add Powerup Buttons in the editor and check the layout on device
- [ ] Real art for `HintButton.png` and `FreshTrayButton.png` (mock pills recoloured from the play button; prompts in ART_PROMPTS.md)
