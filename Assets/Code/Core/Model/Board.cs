using System;
using System.Collections.Generic;
using System.Text;

namespace MergingBlocks.Core.Model
{
    // The play field: Columns x Rows cells, each empty or holding one jelly. Row 0 is the bottom.
    //
    // Plain data plus queries; the rules that change it (blast, expand, gravity) live elsewhere and
    // work on it through Set. Stored as one flat array of small structs so that the jelly generator
    // can copy a board for every move it tries without allocating.
    public sealed class Board
    {
        private readonly Jelly[] _cells;

        public Board(int columns, int rows)
        {
            if (columns < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), columns, "A board needs at least one column.");
            }

            if (rows < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(rows), rows, "A board needs at least one row.");
            }

            Columns = columns;
            Rows = rows;
            _cells = new Jelly[columns * rows];
        }

        public int Columns { get; }
        public int Rows { get; }
        public int CellCount => _cells.Length;

        // How many cells hold a jelly. Kept up to date by Set, so the checks below are O(1).
        public int JellyCount { get; private set; }

        public int EmptyCount => CellCount - JellyCount;

        // Every cell is taken: nothing more can be placed.
        public bool IsFull => JellyCount == CellCount;

        // No jelly is left: the level is won.
        public bool IsCleared => JellyCount == 0;

        public bool IsInside(Cell cell) => cell.X >= 0 && cell.X < Columns && cell.Y >= 0 && cell.Y < Rows;

        public Jelly Get(Cell cell) => _cells[IndexOf(cell)];

        public Jelly this[Cell cell] => Get(cell);

        public bool HasJelly(Cell cell) => IsInside(cell) && !_cells[IndexOf(cell)].IsEmpty;

        public bool IsEmptyCell(Cell cell) => IsInside(cell) && _cells[IndexOf(cell)].IsEmpty;

        // Writes any jelly into a cell, including Jelly.Empty to clear it and partial jellies while a
        // move resolves. Placement by the player goes through Place, which checks the rules.
        public void Set(Cell cell, Jelly jelly)
        {
            int index = IndexOf(cell);
            bool wasEmpty = _cells[index].IsEmpty;
            bool isEmpty = jelly.IsEmpty;
            _cells[index] = jelly;

            if (wasEmpty && !isEmpty)
            {
                JellyCount++;
            }
            else if (!wasEmpty && isEmpty)
            {
                JellyCount--;
            }
        }

        public void Clear(Cell cell) => Set(cell, Jelly.Empty);

        // Is this cell free? Low-level: the player does not pick a cell but a column, see TryGetDropCell.
        public bool CanPlace(Cell cell) => IsEmptyCell(cell);

        // Where a jelly dropped into this column lands: the lowest free cell. The board is always at
        // rest between moves, so that is the cell right on top of the column's stack.
        public bool TryGetDropCell(int column, out Cell cell)
        {
            if (column >= 0 && column < Columns)
            {
                for (int y = 0; y < Rows; y++)
                {
                    if (_cells[y * Columns + column].IsEmpty)
                    {
                        cell = new Cell(column, y);
                        return true;
                    }
                }
            }

            cell = default;
            return false;
        }

        public bool CanDrop(int column) => TryGetDropCell(column, out _);

        public void Place(Cell cell, Jelly jelly)
        {
            if (!jelly.IsValid)
            {
                throw new ArgumentException($"{jelly} is not a valid jelly.", nameof(jelly));
            }

            if (!CanPlace(cell))
            {
                throw new InvalidOperationException($"Cannot place at {cell}: it is outside the board or taken.");
            }

            Set(cell, jelly);
        }

        // The cell next to this one in a direction, if it is on the board.
        public bool TryGetNeighbour(Cell cell, Direction direction, out Cell neighbour)
        {
            neighbour = cell.Step(direction);
            return IsInside(neighbour);
        }

        // Adds every empty cell to the list, bottom row first, left to right. Clears the list first,
        // so a caller can reuse one list across calls.
        public void CollectEmptyCells(List<Cell> into)
        {
            into.Clear();
            for (int i = 0; i < _cells.Length; i++)
            {
                if (_cells[i].IsEmpty)
                {
                    into.Add(CellAt(i));
                }
            }
        }

        // Adds every cell that holds a jelly to the list, in the same order.
        public void CollectJellyCells(List<Cell> into)
        {
            into.Clear();
            for (int i = 0; i < _cells.Length; i++)
            {
                if (!_cells[i].IsEmpty)
                {
                    into.Add(CellAt(i));
                }
            }
        }

        public Board Clone()
        {
            Board copy = new Board(Columns, Rows);
            copy.CopyFrom(this);
            return copy;
        }

        // Overwrites this board with another of the same size, reusing this board's memory.
        public void CopyFrom(Board other)
        {
            if (other.Columns != Columns || other.Rows != Rows)
            {
                throw new ArgumentException(
                    $"Cannot copy a {other.Columns}x{other.Rows} board into a {Columns}x{Rows} one.", nameof(other));
            }

            Array.Copy(other._cells, _cells, _cells.Length);
            JellyCount = other.JellyCount;
        }

        public bool ContentEquals(Board other)
        {
            if (other == null || other.Columns != Columns || other.Rows != Rows)
            {
                return false;
            }

            for (int i = 0; i < _cells.Length; i++)
            {
                if (_cells[i] != other._cells[i])
                {
                    return false;
                }
            }

            return true;
        }

        // Top row first, so it reads the way the board looks on screen.
        public override string ToString()
        {
            StringBuilder text = new StringBuilder();
            for (int y = Rows - 1; y >= 0; y--)
            {
                for (int x = 0; x < Columns; x++)
                {
                    if (x > 0)
                    {
                        text.Append(' ');
                    }

                    text.Append(_cells[y * Columns + x]);
                }

                text.AppendLine();
            }

            return text.ToString();
        }

        private int IndexOf(Cell cell)
        {
            if (!IsInside(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), cell, $"Outside the {Columns}x{Rows} board.");
            }

            return cell.Y * Columns + cell.X;
        }

        private Cell CellAt(int index) => new Cell(index % Columns, index / Columns);
    }
}
