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
