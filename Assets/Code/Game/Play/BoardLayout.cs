using MergingBlocks.Core.Model;
using UnityEngine;

namespace MergingBlocks.Game.Play
{
    // Where the board sits in the world: the largest square cells that fit the given area, centred
    // horizontally and pushed to the bottom of the area so the board grows upward like its columns.
    public sealed class BoardLayout
    {
        public BoardLayout(int columns, int rows, Rect area, float maxCellSize)
        {
            Columns = columns;
            Rows = rows;
            CellSize = Mathf.Min(maxCellSize, Mathf.Min(area.width / columns, area.height / rows));

            Vector2 size = new Vector2(CellSize * columns, CellSize * rows);
            Origin = new Vector2(area.center.x - size.x * 0.5f, area.yMin + (area.height - size.y) * 0.5f);
            Bounds = new Rect(Origin, size);
        }

        public int Columns { get; }
        public int Rows { get; }
        public float CellSize { get; }

        // Bottom-left corner of cell (0, 0).
        public Vector2 Origin { get; }
        public Rect Bounds { get; }

        public Vector3 CellCenter(Cell cell)
        {
            return new Vector3(Origin.x + (cell.X + 0.5f) * CellSize, Origin.y + (cell.Y + 0.5f) * CellSize, 0f);
        }

        // The column under a world x, or -1 when it is off the board's sides.
        public int ColumnAt(float worldX)
        {
            float local = (worldX - Origin.x) / CellSize;
            return local < 0f || local >= Columns ? -1 : (int)local;
        }
    }
}
