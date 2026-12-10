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
| `MenuScene` | Title, level path, play button, settings. |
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
| `Assets/Code/Game` | `MergingBlocks.Game` | VContainer scopes, boot flow, menu, level and result screens, `Play/` (board, jelly and tray views, drag input, the presenter that runs a level) and `Feel/` (sounds, bursts, combo text, shake, haptics). |
| `Assets/Code/Editor` | `MergingBlocks.Editor` | Level Generator window, Difficulty Report, scene menu, toolbar time-scale slider. |
| `Assets/Tests` | `MergingBlocks.Tests.*` | EditMode tests for the rules, level generation and tuning, and services; PlayMode tests that play real scenes (see [Tests](#tests)). |
| `Assets/Data` | | `LevelList`, `JellySkin` and `GameFeel` assets: the levels, the look and the feel. |

## Architecture

The rules know nothing about Unity, and the views know nothing about the rules beyond what a move
record tells them. One move, from finger to screen:

1. **`DragController`** (Game) reads the pointer every frame. It lifts a tray jelly, shows where it
   would land, and on release calls `GamePresenter.Drop(slot, column)`.
2. **`GamePresenter`** asks **`GameSession.Play`** (Core) to play it. The session drops the jelly,
   and **`MoveResolver`** resolves the whole chain at once: blasts, then expands and removals, then
   gravity, round after round. Every step goes into a pooled **`MoveRecord`**.
3. The model is now final. **`BoardView.PlayMove`** turns the record into one DOTween sequence
   (stretch, land, pop, expand, fall, per round) and tells **`IMoveEffects`** about each moment as
   it plays. **`FeelPlayer`** is that listener: sounds, bursts, combo text, shake, haptics.
4. If the tray is now empty, the presenter starts working out the next three on a worker thread
   from a copy of the board (**`SlotJellyGenerator`** simulates every jelly in every column, which
   can take tens of milliseconds). It runs while the animation plays and is put in the tray when the
   move ends. Input is refused until then, so the model and the screen never disagree.
5. When the board is empty or full, **`LevelScreenView`** saves progress and shows the result panel.

Everything that decides a level is seeded: the board (`LevelGenerator`), the tray offers (the
session's own random stream) and the tie-breaks. The same level always plays out the same way for
the same moves, which is what makes saved levels, the tests and the difficulty report reliable.

**Performance:**
- Jelly views and burst particles are pooled.
- `MoveResolver` and the slot generator reuse their buffers.
- Holding a jelly over the board allocates nothing per frame; `DragInputTests` checks this.
- DOTween's tween pool is sized at startup, so a big chain does not grow it mid-move.
- A move allocates a little when it starts, to build its animation, and nothing while it plays.

### Scopes

`RootLifetimeScope` (prefab, persistent) registers the `SignalBus`, `FileManager`, `UserDataStore`,
`LevelStore`, `SceneLoader` and the `LevelList` asset. `GameLifetimeScope` adds the skin, the feel,
the views, `GamePresenter`, `DragController` and `FeelPlayer`. Each scene has its own scope (`Boot`, `Menu`, `Game`) for
what only that scene needs, parented to the root automatically.

## Levels

A level is five numbers (`LevelParams`): **Seed**, **Colors**, **GridColumns**, **GridRows** and
**GridFillRate**. `LevelGenerator` turns them into a starting board, the same board every time.

- **The level path** is `Assets/Data/LevelList.asset`. Level N uses entry N; after the last entry
  the list repeats. Edit the entries in the inspector.
- **Making one by hand:** **Window > Merging Blocks > Level Generator**. Set the five numbers,
  press **Generate** to preview, **Save** to write it as JSON (`UserData/Levels/` in the editor), and
  **Play** to try it in the game scene. **Load...** opens a saved file. Saved levels are played as
  they are and never move the player's progress.
- **Checking difficulty:** **Window > Merging Blocks > Difficulty Report** plays every level in the
  list with two simulated players and logs a table:
  - **Careful**: looks one move ahead and takes the move that clears or blasts the most. Its move
    count is the main difficulty number.
  - **Random**: plays any move that fits. Its win rate, within 100 moves, says how forgiving a level
    is. A random player rarely loses outright, because the right slot always offers a blast; it just
    never finishes.

The shipped list is tuned so the careful player needs 2, 3, 4, 6, 7, 10, 11, 14, 17 and 22 moves,
while the random player's win rate falls from 80% to 0. The board grows first, then a color is
added, then the board starts fuller; the seeds were picked from the report. `LevelListTests` fails
if any level cannot be cleared or is easier than the one before it, so a re-tune is checked.

To re-tune: change an entry, run the report, and try a few seeds until the careful move count sits
between its neighbours.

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

**Result screen**: the banners and mascots are slots on the **ResultPanel** object in `GameScene`
(Win Banner, Lose Banner, Win Mascot, Lose Mascot), so win and lose can differ. They point at the
mocks below.

**Sounds and effects**: slots on `Assets/Data/GameFeel.asset`: pick-up, put-back, land, pop,
combo, win and lose clips, the burst particle sprite and the combo font. It also holds the volume,
how pop pitch changes per color and per chain link, the combo words and colors, when the camera
shakes and how hard, and whether phones buzz. Any clip left empty is skipped. The placeholder clips
in `Assets/Audio/Placeholder/` are synthesized. Squash and stretch amounts are on the jelly skin.

**Settings panel** (placeholder UI): `Assets/Prefabs/UI/SettingsPanel.prefab`, opened by
`SettingsButton.prefab`. Both are in the menu and the game scene, so restyling the prefabs restyles
both. `SettingsView` only needs its fields: the open, close and toggle buttons, the toggle
backgrounds and their On/Off labels, and the version text. Tapping the dimmed background also closes
the panel.

**UI images**: every UI image has its own mock sprite in `Assets/Art/UI/`, named after what it
is. Each mock is drawn at the exact size it appears on screen (in pixels at the 1080x1920 reference
resolution) and shows its file name and size in its corners. To replace one, save your art over the
file **at the same pixel size**; it then fits exactly. The images are not stretched or
aspect-fitted, so art with a lot of transparent padding will look small: crop it to the content.
The two full-screen backgrounds are the exception: they cover screens taller or wider than 9:16
by cropping the edges, never by stretching, so keep anything important away from the edges.

| File | Size | Used for |
|------|------|----------|
| `SplashBackground.png` | 1080x1920 | Boot (splash): full-screen background |
| `LoadingBarFrame.png` | 900x90 | Boot: the loading bar's frame |
| `LoadingBarFill.png` | 880x70 | Boot: the bar's fill (tinted blue, filled left to right) |
| `MenuBackground.png` | 1080x1920 | Menu: full-screen background |
| `LevelPathPanel.png` | 640x940 | Menu: the panel behind the level path |
| `PlayButton.png` | 640x200 | Menu: the big play button |
| `LevelNode.png` | 200x200 | Menu: each level on the path (faded for levels ahead) |
| `SettingsButton.png` | 220x110 | Menu and game header: opens settings |
| `BackButton.png` | 220x110 | Game header: back to the menu |
| `ResultBannerWin.png` / `ResultBannerLose.png` | 900x220 | Result screen title banner |
| `ResultMascotWin.png` / `ResultMascotLose.png` | 560x560 | Result screen picture |
| `ResultPrimaryButton.png` | 560x180 | Result screen: Next level / Retry / Play again |
| `ResultMenuButton.png` | 380x130 | Result screen: back to the menu |
| `SettingsCard.png` | 860x1000 | Settings panel background |
| `SettingsToggle.png` | 240x120 | Settings On/Off switch (tinted green or grey by `SettingsView`) |
| `SettingsCloseButton.png` | 440x150 | Settings panel: Close |

The dimmed backgrounds behind the result and settings panels are plain colors, with no image.

### Settings

Sound and haptics are saved in the same file as progress (`SoundOff`, `HapticsOff`, stored as "off"
so older saves keep both on) and applied app-wide by `SettingsApplier`: sound through
`AudioListener.volume`, haptics through `Haptics.Enabled`. While any panel is open, a press on it never
reaches the board: `DragController` ignores presses that land on UI.

### Powerups

Two round icon buttons (a lightbulb and refresh arrows) sit just above the tray, each with a red badge showing how many the player holds (hidden at 0). Neither changes the rules:

- **Hint** shows the tray jelly and column that blast the most right now (landing preview plus a
  bounce on the jelly). If nothing in the tray can blast, the button shakes and nothing is spent.
- **Fresh Tray** swaps the jellies still in the tray for new ones, made by the same slot rules for the
  board as it is now, each different from the one it replaces. Empty slots stay empty and it is not
  a move.

They are earned by clearing a level for the first time (replays and saved level files give nothing):
odd levels give a Hint, even levels a Fresh Tray, every fifth level one of each. New players start
with one of each, and the player can hold at most 9 of each. Counts are saved with progress
(`HintCount`, `FreshTrayCount`). The rules live in `PowerupRewards`; the buttons are added to
GameScene with **Window > Merging Blocks > Add Powerup Buttons**, which also gives the result card's
buttons the chunky play-button shape and draws the round back and settings icons at their real size.
It is safe to run again.

### Save data

Progress and settings are written as JSON to `Application.persistentDataPath`. In the editor it goes to
`UserData/` at the project root (git-ignored) so it is easy to inspect or delete.

## Tests

**Window > General > Test Runner**, then Run All on the EditMode and PlayMode tabs.

- **EditMode:**
  - Rules: jellies, the board, the move resolver (blasts, expands, gravity, chains), the expander,
    the slot generator (checked against a brute-force version), and the game session.
  - Levels: generation (always valid and match-free), JSON save and load, the simulator, and the
    shipped level list's difficulty ramp.
  - Services: files, progress, scene and level selection.
- **PlayMode:**
  - `AppFlowTests`: boot, menu, a level played to its end, the result screen and its buttons, retry.
  - `GameSceneTests`: real moves with their animations and the tray refill.
  - `DragInputTests`: a virtual mouse through the Input System picks up, drops and puts back
    jellies, a press on the open settings panel never reaches the tray, and holding a jelly
    allocates nothing.
  - `SettingsTests`: settings opened from the menu, both toggles flipped, saved and applied.

From the command line:

```bash
Unity -batchmode -projectPath . -runTests -testPlatform EditMode
```
