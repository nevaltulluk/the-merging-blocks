using System;
using System.Collections.Generic;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Levels
{
    // One jelly in a saved level: its cell and the color index (1..Colors) of each quarter.
    [Serializable]
    public struct JellyData
    {
        public int X;
        public int Y;
        public int TopLeft;
        public int TopRight;
        public int BottomLeft;
        public int BottomRight;

        // Layers of ice, 0 when the jelly is not frozen.
        public int Ice;
    }

    // A level as it is saved to JSON: the params it was generated from plus the board itself. The
    // board is stored rather than regenerated from the seed so that a saved level stays exactly the
    // same even if the generator changes later, and so that a level can be edited by hand.
    //
    // Public fields because JsonUtility only serializes fields.
    [Serializable]
    public sealed class LevelData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string Name;
        public LevelParams Params;
        public JellyData[] Jellies;

        public static LevelData FromBoard(string name, LevelParams level, Board board)
        {
            if (level.GridColumns != board.Columns || level.GridRows != board.Rows)
            {
                throw new ArgumentException(
                    $"Board is {board.Columns}x{board.Rows} but the params say {level.GridColumns}x{level.GridRows}.");
            }

            List<Cell> cells = new List<Cell>(board.JellyCount);
            board.CollectJellyCells(cells);

            JellyData[] jellies = new JellyData[cells.Count];
            for (int i = 0; i < cells.Count; i++)
            {
                Jelly jelly = board.Get(cells[i]);
                jellies[i] = new JellyData
                {
                    X = cells[i].X,
                    Y = cells[i].Y,
                    TopLeft = jelly[Quarter.TopLeft].Index,
                    TopRight = jelly[Quarter.TopRight].Index,
                    BottomLeft = jelly[Quarter.BottomLeft].Index,
                    BottomRight = jelly[Quarter.BottomRight].Index,
                    Ice = board.IceAt(cells[i])
                };
            }

            return new LevelData
            {
                Name = name,
                Params = level.Clone(),
                Jellies = jellies
            };
        }

        // Generates the board from the params and packs both up.
        public static LevelData Generate(string name, LevelParams level)
        {
            return FromBoard(name, level, LevelGenerator.Generate(level));
        }

        // Rebuilds the board, checking everything a hand-edited or old file could get wrong. On failure
        // the error says what and where, for the log or the editor window.
        public bool TryCreateBoard(out Board board, out string error)
        {
            board = null;

            if (Version < 1 || Version > CurrentVersion)
            {
                error = $"Unsupported version {Version} (this build reads 1..{CurrentVersion}).";
                return false;
            }

            if (Params == null || !Params.IsValid())
            {
                error = $"Invalid params: {Params}.";
                return false;
            }

            Board result = new Board(Params.GridColumns, Params.GridRows);
            JellyData[] jellies = Jellies ?? Array.Empty<JellyData>();
            for (int i = 0; i < jellies.Length; i++)
            {
                JellyData data = jellies[i];
                Cell cell = new Cell(data.X, data.Y);

                if (!result.IsInside(cell))
                {
                    error = $"Jelly {i} at {cell} is outside the {Params.GridColumns}x{Params.GridRows} board.";
                    return false;
                }

                if (result.HasJelly(cell))
                {
                    error = $"Jelly {i}: {cell} already holds a jelly.";
                    return false;
                }

                if (!TryColor(data.TopLeft, out JellyColor topLeft) || !TryColor(data.TopRight, out JellyColor topRight)
                    || !TryColor(data.BottomLeft, out JellyColor bottomLeft)
                    || !TryColor(data.BottomRight, out JellyColor bottomRight))
                {
                    error = $"Jelly {i} at {cell} uses a color outside 1..{Params.Colors}.";
                    return false;
                }

                Jelly jelly = new Jelly(topLeft, topRight, bottomLeft, bottomRight);
                if (!jelly.IsValid)
                {
                    error = $"Jelly {i} at {cell} is not a valid shape: {jelly}.";
                    return false;
                }

                if (data.Ice < 0 || data.Ice > Board.MaxIce)
                {
                    error = $"Jelly {i} at {cell} has {data.Ice} layers of ice (0..{Board.MaxIce}).";
                    return false;
                }

                result.Set(cell, jelly);
                result.SetIce(cell, data.Ice);
            }

            board = result;
            error = null;
            return true;
        }

        private bool TryColor(int index, out JellyColor color)
        {
            color = JellyColor.None;
            if (index < 1 || index > Params.Colors)
            {
                return false;
            }

            color = JellyColor.FromIndex(index);
            return true;
        }
    }
}
