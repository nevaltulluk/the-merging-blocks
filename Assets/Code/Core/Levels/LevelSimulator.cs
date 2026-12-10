using System;
using MergingBlocks.Core.Model;
using MergingBlocks.Core.Rules;

namespace MergingBlocks.Core.Levels
{
    // How a simulated player picks moves.
    public enum PlayStyle
    {
        // Tries every slot and column on a copy of the board, and takes the move that clears the
        // most jellies, then blasts the most, then leaves the most free cells. Plays like an
        // attentive player who looks one move ahead.
        Careful,

        // Any move that fits, picked at random. Plays like someone not paying attention.
        Random
    }

    public readonly struct SimulationResult
    {
        public readonly GameState End;
        public readonly int Moves;
        public readonly int LongestChain;

        public SimulationResult(GameState end, int moves, int longestChain)
        {
            End = end;
            Moves = moves;
            LongestChain = longestChain;
        }

        public bool Won => End == GameState.Won;

        public override string ToString() => $"{End} in {Moves} moves, longest chain {LongestChain}";
    }

    // Plays a level to its end with a simple bot. Levels and trays are seeded, so the same level, style
    // and bot seed always play out the same way. Used to tune the level list: a level is easy when a
    // careful player clears it in a few moves and a random one usually wins too, and hard when the
    // careful player needs many moves and the random one mostly loses.
    public static class LevelSimulator
    {
        // A safety stop. The right slot always offers a blast, so a careless player can keep a board
        // alive for a very long time without clearing it; a game cut off here ends still Playing.
        public const int MoveLimit = 1000;

        public static SimulationResult Play(LevelParams level, PlayStyle style, int botSeed = 0, int moveLimit = MoveLimit)
        {
            if (level == null || !level.IsValid())
            {
                throw new ArgumentException($"Invalid level: {level}", nameof(level));
            }

            GameSession session = new GameSession(LevelGenerator.Generate(level), level.Colors, level.Seed,
                hiddenRate: level.HiddenRate);
            SeededRandom random = new SeededRandom(botSeed);
            MoveResolver resolver = new MoveResolver();
            Board scratch = session.Board.Clone();
            int longestChain = 0;

            while (session.State == GameState.Playing && session.Moves < moveLimit)
            {
                (int slot, int column) = style == PlayStyle.Careful
                    ? PickCareful(session, resolver, scratch)
                    : PickRandom(session, random);

                MoveStats stats = session.Play(slot, column);
                longestChain = Math.Max(longestChain, stats.Rounds);
            }

            return new SimulationResult(session.State, session.Moves, longestChain);
        }

        private static (int Slot, int Column) PickCareful(GameSession session, MoveResolver resolver, Board scratch)
        {
            int bestSlot = -1;
            int bestColumn = -1;
            long bestScore = long.MinValue;
            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                if (!session.Tray.HasJelly(slot))
                {
                    continue;
                }

                Jelly jelly = session.Tray.Get(slot).Jelly;
                for (int column = 0; column < session.Board.Columns; column++)
                {
                    if (!session.CanPlay(slot, column))
                    {
                        continue;
                    }

                    scratch.CopyFrom(session.Board);
                    MoveStats stats = resolver.Drop(scratch, column, jelly);
                    long free = scratch.CellCount - scratch.JellyCount;
                    long score = stats.ClearedJellies * 1_000_000L + stats.Blasts * 1_000L + free;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestSlot = slot;
                        bestColumn = column;
                    }
                }
            }

            return (bestSlot, bestColumn);
        }

        private static (int Slot, int Column) PickRandom(GameSession session, SeededRandom random)
        {
            // Reservoir pick over the legal moves, so no list is needed.
            int seen = 0;
            (int, int) pick = (-1, -1);
            for (int slot = 0; slot < JellyTray.SlotCount; slot++)
            {
                for (int column = 0; column < session.Board.Columns; column++)
                {
                    if (session.CanPlay(slot, column) && random.Next(++seen) == 0)
                    {
                        pick = (slot, column);
                    }
                }
            }

            return pick;
        }
    }
}
