# The Merging Blocks

A jelly-matching puzzle game in Unity 6.3. Drag jellies from a tray of three into the board's
columns: touching colors blast, what is left in each jelly expands, emptied jellies drop out, the
rest fall, and the chain runs until the board settles.

## Running it

Open the project in **Unity 6000.3.30f1** and press Play in `BootScene` (every scene also runs on
its own). Cmd+Shift+1/2/3 opens the Boot, Menu and Game scenes.

Editor tools live under **Window > Merging Blocks**:

- **Level Generator:** set a level's params, preview, save or load JSON, and play it.
- **Difficulty Report:** plays every level in the list with two bots and logs how hard each is.

The toolbar has a **Time** slider for watching chains in slow motion.

## The brief

- **Levels** are generated from a Seed, Colors, GridColumns, GridRows and GridFillRate, and can be
  saved and loaded as JSON.
- **Rules:** matching colors on neighbouring jellies blast, the colors left in a jelly expand into
  the space, cleared jellies let the ones above fall, and all of it chains.
- **Tray:** three jellies to drag onto the board; a new three once all are placed. Left: a 4-color
  jelly with the fewest blasts. Middle: the jelly that clears the most. Right: a 2-color jelly with
  the most blasts.
- **End:** win when the board is clear, lose when nothing can be placed.

## Rules this implementation chose

- **Dropping:** a jelly is dropped into a column and lands on the lowest free cell, which is
  highlighted while dragging.
- **Touching:** colors touch quarter to quarter along a shared edge; diagonals do not touch.
- **Blasting:** two touching quarters of one color blast that color's whole piece in both jellies.
  All matches in one step blast together.
- **Expanding:** remaining pieces grow vertically first, then sideways, and each color stays one
  rectangle. `[A B / C _]` becomes `[A B / C B]`.
- **Chains:** blast, expand, gravity, then check again what moved, until nothing blasts.
- **Starting boards:** jellies rest on the bottom and no touching colors match.
- **Slot jellies:** every valid jelly is tried in every column on a copy of the board, chains
  included. Ties are broken from the level's seed.

## Added on top

- **Level targets:** odd levels from 3 on use the brief's clear-the-board goal; the others ask for
  a number of pieces of a few colors, plus ice to break where there is ice.
- **Frozen jellies** don't blast or fall; a blast next to one cracks a layer of ice.
- **Hidden jellies** show their colors only once dropped.
- **Powerups:** Hint (best jelly and column right now) and Fresh Tray (new jellies for the tray),
  earned on first wins.
- **Shop and gold:** a mock shop in the menu where every package is free.
- **Cheat menu** (editor and dev builds): the back-quote key jumps to any level.

## Code

| Path | What lives there |
| --- | --- |
| `Assets/Code/Core` | Rules and data, plain C# with no `UnityEngine` reference. |
| `Assets/Code/Services` | Signals, save/load, progress, powerups, shop, level list, scene loading. |
| `Assets/Code/Game` | VContainer scopes, screens, board and tray views, drag input, game feel. |
| `Assets/Code/Editor` | Level Generator, Difficulty Report and other editor tools. |
| `Assets/Data` | `LevelList`, `JellySkin` and `GameFeel` assets: the levels, the look and the feel. |

A move goes `DragController` → `GamePresenter` → `GameSession` / `MoveResolver`, which resolves the
whole chain into a `MoveRecord`; `BoardView` then animates that record with DOTween and
`FeelPlayer` adds sound, particles, shake and haptics. The next three jellies are worked out on a
worker thread while the move animates. Everything is seeded, so the same moves always play out the
same way.

Built with URP 2D, the Input System, [VContainer](https://github.com/hadashiA/VContainer) and
[DOTween](https://dotween.demigiant.com).

## Tests

**Window > General > Test Runner**, then Run All. EditMode covers the rules, level generation, save
and load, and the difficulty ramp; PlayMode plays the real scenes, from boot to a finished level.

Save data goes to `Application.persistentDataPath`, or `UserData/` at the project root in the
editor. Art, sounds and timings are swappable through `JellySkin`, `GameFeel` and the sprites in
`Assets/Art`.
