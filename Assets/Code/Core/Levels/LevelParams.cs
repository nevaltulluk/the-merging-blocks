using System;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Levels
{
    // The five numbers a level is generated from. Same params, same board: the seed makes generation
    // reproducible, which is what lets a level be authored, saved to JSON and replayed exactly.
    //
    // Public fields rather than properties because JsonUtility only serializes fields, and this type
    // is both authored in the inspector and written to disk.
    [Serializable]
    public sealed class LevelParams
    {
        public const int MinColors = 2;
        public const int MaxColors = JellyColor.MaxColors;
        public const int MinGridSize = 3;

        public int Seed;
        public int Colors;
        public int GridColumns;
        public int GridRows;
        public float GridFillRate;

        public LevelParams()
        {
        }

        public LevelParams(int seed, int colors, int gridColumns, int gridRows, float gridFillRate)
        {
            Seed = seed;
            Colors = colors;
            GridColumns = gridColumns;
            GridRows = gridRows;
            GridFillRate = gridFillRate;
        }

        public int CellCount => GridColumns * GridRows;

        public bool IsValid()
        {
            return Colors >= MinColors
                   && Colors <= MaxColors
                   && GridColumns >= MinGridSize
                   && GridRows >= MinGridSize
                   && GridFillRate >= 0f
                   && GridFillRate <= 1f;
        }

        public LevelParams Clone() => new LevelParams(Seed, Colors, GridColumns, GridRows, GridFillRate);

        public override string ToString()
        {
            return $"Seed: {Seed}, Colors: {Colors}, Grid: {GridColumns}x{GridRows}, FillRate: {GridFillRate:0.##}";
        }
    }
}
