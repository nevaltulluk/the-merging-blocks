using System.Collections.Generic;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Rules
{
    // A color piece that blasted: which jelly, which color, which quarters.
    public readonly struct PieceBlast
    {
        public readonly Cell Cell;
        public readonly JellyColor Color;
        public readonly QuarterMask Quarters;

        public PieceBlast(Cell cell, JellyColor color, QuarterMask quarters)
        {
            Cell = cell;
            Color = color;
            Quarters = quarters;
        }

        public override string ToString() => $"{Cell} {Color}:{Quarters}";
    }

    // A jelly whose remaining colors grew into its holes.
    public readonly struct JellyExpand
    {
        public readonly Cell Cell;
        public readonly Jelly Before;
        public readonly Jelly After;

        public JellyExpand(Cell cell, Jelly before, Jelly after)
        {
            Cell = cell;
            Before = before;
            After = after;
        }

        public override string ToString() => $"{Cell} {Before} -> {After}";
    }

    // A frozen jelly that lost a layer of ice; LayersLeft is 0 when it thawed.
    public readonly struct IceCrack
    {
        public readonly Cell Cell;
        public readonly int LayersLeft;

        public IceCrack(Cell cell, int layersLeft)
        {
            Cell = cell;
            LayersLeft = layersLeft;
        }

        public override string ToString() => $"{Cell} ice -> {LayersLeft}";
    }

    // A jelly that fell down its column.
    public readonly struct JellyFall
    {
        public readonly Cell From;
        public readonly Cell To;
        public readonly Jelly Jelly;

        public JellyFall(Cell from, Cell to, Jelly jelly)
        {
            From = from;
            To = to;
            Jelly = jelly;
        }

        public override string ToString() => $"{Jelly} {From} -> {To}";
    }

    // One link of a chain reaction, in the order the view plays it: pieces blast, fully blasted
    // jellies disappear and the rest expand while ice next to them cracks, then everything above an
    // empty cell falls.
    public sealed class ResolveRound
    {
        public readonly List<PieceBlast> Blasts = new List<PieceBlast>();
        public readonly List<Cell> Cleared = new List<Cell>();
        public readonly List<JellyExpand> Expands = new List<JellyExpand>();
        public readonly List<IceCrack> Cracks = new List<IceCrack>();
        public readonly List<JellyFall> Falls = new List<JellyFall>();

        internal void Reset()
        {
            Blasts.Clear();
            Cleared.Clear();
            Expands.Clear();
            Cracks.Clear();
            Falls.Clear();
        }
    }

    // What one move did, step by step, for the view to animate. Reusable: rounds are pooled, so a
    // record kept for the whole level does not allocate per move once it has warmed up.
    public sealed class MoveRecord
    {
        private readonly List<ResolveRound> _rounds = new List<ResolveRound>();
        private int _count;

        public Cell Placed { get; internal set; }
        public Jelly Jelly { get; internal set; }

        public int RoundCount => _count;

        public ResolveRound GetRound(int index) => _rounds[index];

        internal void Reset(Cell placed, Jelly jelly)
        {
            Placed = placed;
            Jelly = jelly;
            _count = 0;
        }

        internal ResolveRound NextRound()
        {
            if (_count == _rounds.Count)
            {
                _rounds.Add(new ResolveRound());
            }

            ResolveRound round = _rounds[_count++];
            round.Reset();
            return round;
        }
    }

    // The numbers of a move, which is all the jelly generator needs from its simulated moves.
    public readonly struct MoveStats
    {
        // Color pieces that blasted, counting both sides of every match and every chain link.
        public readonly int Blasts;

        // Jellies that were fully blasted and removed.
        public readonly int ClearedJellies;

        // Chain length: 0 when nothing blasted, 1 for a plain blast, more for chain reactions.
        public readonly int Rounds;

        // Layers of ice that cracked.
        public readonly int Cracks;

        public MoveStats(int blasts, int clearedJellies, int rounds, int cracks = 0)
        {
            Blasts = blasts;
            ClearedJellies = clearedJellies;
            Rounds = rounds;
            Cracks = cracks;
        }

        public override string ToString() => $"{Blasts} blasts, {ClearedJellies} cleared, {Rounds} rounds, {Cracks} cracks";
    }
}
