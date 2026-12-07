# The Merging Blocks

A match-based puzzle game built in Unity. Players place jellies on a board to create color blasts and clear the grid.

## Requirements

### 1. Levels

**Level Generation:** levels are generated procedurally from these parameters:

- **Seed**: random seed, so the same level can be generated again
- **Colors**: number of different colors in the level
- **GridColumns**: number of columns in the grid
- **GridRows**: number of rows in the grid
- **GridFillRate**: how full the grid starts (0.0 - 1.0)

**Save & Load**

- Generated levels can be saved as JSON
- Saved levels can be loaded and played at any time

### 2. Core Mechanics

- **Color Blast**: when a jelly is placed on the board and its colors match the colors of adjacent jellies, those matching colors blast.
- **Color Expand**: when colors blast from a jelly, the colors left inside that jelly expand to fill the empty space. If more than one color can expand, the priority is up to the implementation.
- **Gravity**: when a jelly is fully cleared (all its colors blasted), the jellies above it fall down to fill the empty cell.
- **Chain Reaction**: color expand and gravity can trigger new blasts, creating chain reactions. All recursive effects must be handled correctly.

### 3. Gameplay

**Drag and Drop**

- Three jellies are shown at the bottom of the screen
- The player picks one jelly and drags it onto the board
- The jelly is placed in the target cell on drop

**Jelly Generation:** once all three jellies have been placed, three new jellies are generated, each with a purpose:

- **Left slot**: a 4-color jelly that guarantees the minimum number of color blasts (including chain reactions)
- **Middle slot**: a jelly optimized to destroy the most jellies and clear grid space (including chain reactions)
- **Right slot**: a 2-color jelly that guarantees the maximum number of color blasts (including chain reactions)

### 4. End Conditions

- **Win**: all jellies on the board have been cleared.
- **Lose**: every cell on the board is filled and no more jellies can be placed.

### Rules this implementation chose

The requirements leave a few things open. This is how they are settled here:

- **Dropping:** the player drops a jelly into a column, and it lands on the lowest free cell. While
  dragging, that landing cell is highlighted.
- **Touching colors:** colors touch quarter to quarter along a shared edge. A jelly's top-right
  quarter meets the top-left of the jelly to its right and the bottom-right of the jelly above.
  Diagonal neighbours do not touch.
- **What blasts:** when two touching quarters share a color, that color's whole piece blasts in both
  jellies. All matches found in one step blast together.
- **Expand priority:** remaining pieces grow vertically first (into the hole above or below them),
  then sideways, and every color stays one rectangle. `[A B / C _]` becomes `[A B / C B]`.
- **Chains:** each step is blast, then expand, then gravity; jellies that expanded or fell are
  checked again, until nothing blasts.
- **Starting boards:** jellies rest on the bottom of each column and no touching colors match.
- **Slot jellies:** every valid jelly is tried in every open column on a copy of the board, chains
  included. Left: the 4-color jelly whose best column blasts the least, so wherever it goes it
  cannot do more. Middle: the jelly whose best column clears the most jellies. Right: the 2-color
  jelly whose best column blasts the most. Levels with fewer than 4 colors use as many as they have
  for the left slot. Equal candidates are picked at random from the level's seed.

## Libraries

Any library or package may be used. Unity assets and third-party packages are welcome, especially ones that support the workflow or code architecture, such as DOTween, Zenject or UniTask.

## Goals

- **Software engineering**: clean, maintainable, scalable, well-structured code
- **Unity knowledge**: proper use of Unity APIs and best practices
- **Game feel**: juicy, satisfying interactions and player experience
- **Creativity**: smart solutions with a product- and player-focused mindset
- **Project organization**: proper use of prefabs, ScriptableObjects and asset structure
- **Performance**: efficient code and Unity-specific optimizations
- **Problem solving**: algorithmic thinking and analytical mindset

---

## Running it

Open the project in **Unity 6000.3.30f1 (6.3 LTS)** and press Play in any scene. `BootScene` is the
real entry point (loading bar, then the menu), but every scene works on its own: app-wide services
live in a root VContainer scope that `VContainerSettings` spawns before any scene loads.

The **Scenes** menu in the menu bar opens each scene (Cmd+Shift+1/2/3). The toolbar has a
**Time** slider for watching chain reactions in slow motion; right-click it to reset to 1x.

**Window > Merging Blocks > Level Generator** builds a board from the five level params, previews
it, saves it as JSON (to `UserData/Levels/` in the editor) and loads saved files back. **Play**
saves the level and opens it in the game scene.

| Scene | What it is |
| --- | --- |
| `BootScene` | Loading bar, then hands over to the menu. |
| `MenuScene` | Title, level path, play button. |
| `GameScene` | A level: drag jellies from the tray into the board's columns. |

## Stack

- Unity 6.3 LTS, Universal 2D (URP), Input System
- [VContainer](https://github.com/hadashiA/VContainer) for dependency injection
- [DOTween](https://dotween.demigiant.com) for tweening

## Layout

| Path | Assembly | What lives there |
| --- | --- | --- |
| `Assets/Code/Core` | `MergingBlocks.Core` | Game rules and data. No `UnityEngine` reference, enforced by the asmdef. |
| `Assets/Code/Services` | `MergingBlocks.Services` | Signal bus, JSON save/load, player progress, level list, scene loading. Plain C#, no DI framework, so it is unit-testable. |
| `Assets/Code/Game` | `MergingBlocks.Game` | VContainer scopes, boot flow, menu, level screen, and `Play/`: board, jelly and tray views, drag input, the presenter that runs a level. |
| `Assets/Code/Editor` | `MergingBlocks.Editor` | Scene menu and toolbar time-scale slider. |
| `Assets/Tests` | `MergingBlocks.Tests.*` | EditMode tests for services and data, a PlayMode test that plays boot to menu to level and back. |

### Scopes

`RootLifetimeScope` (prefab, persistent) registers the `SignalBus`, `FileManager`, `UserDataStore`,
`SceneLoader` and the `LevelList` asset. Each scene has its own scope (`Boot`, `Menu`, `Game`) for
what only that scene needs, parented to the root automatically.

### Look

All the art is swappable without touching code. There are two ways to replace a picture:

1. **Same file name.** Overwrite the PNG in place (same name, same folder). Unity keeps the file's
   ID, so everything that uses it picks up the new picture. Keep the import settings, or set the
   9-slice borders again in the Sprite Editor if the new picture's corners are a different size.
2. **New file.** Import it as a Sprite and drag it into the slot that uses it (listed below).

**Board and jellies**: slots on `Assets/Data/JellySkin.asset`, which also holds the colors, the
padding, the shadow and the animation timings. The placeholders in `Assets/Art/Placeholder/` are
generated and fake a 3D look with flat sprites:

| Slot | Placeholder | What it should be |
|------|-------------|-------------------|
| Jelly Body | `JellyBody.png` | White or grey rounded square with a baked bevel. It is tinted per color, so white means "the full color". 9-sliced. |
| Jelly Shine | `JellyShine.png` | White gloss on a transparent background, drawn untinted over each piece. 9-sliced. Leave empty for no gloss. |
| Shadow | `SoftShadow.png` | Soft blurred shape, 9-sliced. Set **Shadow Margin Pixels** to the transparent margin around the shape. Leave empty for no shadow. |
| Cell Inset | `CellInset.png` | White or grey cell with an inner shadow, tinted with the cell color. Also used for the tray slots. 9-sliced. |
| Rounded Square | `RoundedSquare.png` | Plain white rounded square, used for the landing highlight. 9-sliced. |

Pieces come in three shapes (quarter, half, full), so the sprites are drawn 9-sliced to fit all of
them. The skin warns in the console when a sprite has no slice borders.

**Result screen**: slots on the **ResultPanel** object in `GameScene` (Win Banner, Lose Banner,
Win Mascot, Lose Mascot). They use the art in `Assets/Art/AIGenerated/`.

**Sounds and effects**: slots on `Assets/Data/GameFeel.asset`: pick-up, put-back, land, pop,
combo, win and lose clips, the burst particle sprite and the combo font. It also holds the volume,
how pop pitch changes per color and per chain link, the combo words and colors, when the camera
shakes and how hard, and whether phones buzz. Any clip left empty is skipped. The placeholder clips
in `Assets/Audio/Placeholder/` are synthesized. Squash and stretch amounts are on the jelly skin.

**Buttons, banners and menus**: plain UI Images in the scenes, using `Assets/Art/AIGenerated/`.
Overwriting those files is the quickest swap.

### Save data

Progress is written as JSON to `Application.persistentDataPath`. In the editor it goes to
`UserData/` at the project root (git-ignored) so it is easy to inspect or delete.

## Tests

**Window > General > Test Runner**, then Run All on the EditMode and PlayMode tabs. From the command line:

```bash
Unity -batchmode -projectPath . -runTests -testPlatform EditMode
```
