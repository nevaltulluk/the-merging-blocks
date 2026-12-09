using System;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Levels
{
    // The numbers a level is generated from. Same params, same board: the seed makes generation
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

        // Chance (0..1) that each jelly in a new set of three is hidden until it is dropped.
        public float HiddenRate;

        public LevelParams()
        {
        }

        public LevelParams(int seed, int colors, int gridColumns, int gridRows, float gridFillRate, float hiddenRate = 0f)
        {
            Seed = seed;
            Colors = colors;
            GridColumns = gridColumns;
            GridRows = gridRows;
            GridFillRate = gridFillRate;
            HiddenRate = hiddenRate;
        }

        public int CellCount => GridColumns * GridRows;

        public bool IsValid()
        {
            return Colors >= MinColors
                   && Colors <= MaxColors
                   && GridColumns >= MinGridSize
                   && GridRows >= MinGridSize
                   && GridFillRate >= 0f
                   && GridFillRate <= 1f
                   && HiddenRate >= 0f
                   && HiddenRate <= 1f;
        }

        public LevelParams Clone() => new LevelParams(Seed, Colors, GridColumns, GridRows, GridFillRate, HiddenRate);

        public override string ToString()
        {
            return $"Seed: {Seed}, Colors: {Colors}, Grid: {GridColumns}x{GridRows}, FillRate: {GridFillRate:0.##}"
                   + $", Hidden: {HiddenRate:0.##}";
        }
    }
}
