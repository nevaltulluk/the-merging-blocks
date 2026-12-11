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

        // Starting jellies frozen in ice, and how many layers each one has (1..Board.MaxIce).
        // 0 frozen jellies is a plain level; files saved before ice existed read as that.
        public int FrozenJellies;
        public int IceLayers;
        // Chance (0..1) that each jelly in a new set of three is hidden until it is dropped.
        public float HiddenRate;

        // Pieces to blast per color to win: Targets[i] is for color index i + 1, 0 for none. Empty (or
        // all 0, as in files saved before targets existed) picks targets from the starting board.
        public int[] Targets;

        // Layers of ice to break to win. 0 asks for every layer the starting board has.
        public int IceTarget;

        // A clear-the-board level: won by emptying the board, with no color or ice targets.
        public bool ClearBoard;

        public LevelParams()
        {
        }

        public LevelParams(int seed, int colors, int gridColumns, int gridRows, float gridFillRate,
            int frozenJellies = 0, int iceLayers = 1, float hiddenRate = 0f, bool clearBoard = false)
        {
            ClearBoard = clearBoard;
            Seed = seed;
            Colors = colors;
            GridColumns = gridColumns;
            GridRows = gridRows;
            GridFillRate = gridFillRate;
            FrozenJellies = frozenJellies;
            IceLayers = iceLayers;
            HiddenRate = hiddenRate;
        }

        public int CellCount => GridColumns * GridRows;

        // Layers per frozen jelly, reading an unset 0 as 1.
        public int IceLayersOrDefault => IceLayers < 1 ? 1 : IceLayers;

        public bool IsValid()
        {
            return Colors >= MinColors
                   && Colors <= MaxColors
                   && GridColumns >= MinGridSize
                   && GridRows >= MinGridSize
                   && GridFillRate >= 0f
                   && GridFillRate <= 1f
                   && FrozenJellies >= 0
                   && FrozenJellies <= LevelGenerator.JellyCountFor(this)
                   && IceLayers >= 0
                   && IceLayers <= Board.MaxIce
                   && HiddenRate >= 0f
                   && HiddenRate <= 1f;
        }

        public LevelParams Clone() => new LevelParams(Seed, Colors, GridColumns, GridRows, GridFillRate,
            FrozenJellies, IceLayers, HiddenRate, ClearBoard) { Targets = (int[])Targets?.Clone(), IceTarget = IceTarget };

        public override string ToString()
        {
            return $"Seed: {Seed}, Colors: {Colors}, Grid: {GridColumns}x{GridRows}, FillRate: {GridFillRate:0.##}"
                   + $", Frozen: {FrozenJellies}x{IceLayersOrDefault}"
                   + $", Hidden: {HiddenRate:0.##}"
                   + (ClearBoard ? ", Clear board" : "");
        }
    }
}
