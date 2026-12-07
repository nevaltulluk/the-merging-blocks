using System;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Rules
{
    public enum GameState
    {
        Playing,
        Won,
        Lost
    }

    // One round of a level: the board, the tray of three jellies and the moves played on them. The
    // view asks it what is allowed, tells it what the player did, and animates the record it gets back.
    //
    // Won: the board has no jellies left. Lost: every cell is taken, so nothing more can be dropped.
    public sealed class GameSession
    {
        private readonly MoveResolver _resolver = new MoveResolver();

        public GameSession(Board board, int colors, int seed)
        {
            Board = board ?? throw new ArgumentNullException(nameof(board));

            // Its own stream, so the offers do not shift if the level generator's use of the seed does.
            Tray = new JellyTray(new SlotJellyGenerator(colors), new SeededRandom(unchecked(seed * 31 + 7)));

            UpdateState();
            if (State == GameState.Playing)
            {
                Tray.Refill(Board);
            }
        }

        public Board Board { get; }
        public JellyTray Tray { get; }
        public GameState State { get; private set; }
        public int Moves { get; private set; }

        // True when the last move used up the tray and a new set of three was made.
        public bool TrayRefilled { get; private set; }

        public bool CanPlay(int slot, int column)
        {
            return State == GameState.Playing && slot >= 0 && slot < JellyTray.SlotCount
                   && Tray.HasJelly(slot) && Board.CanDrop(column);
        }

        // Drops the jelly from the slot into the column and resolves the move. The record, when given,
        // gets every step for the view to play back.
        public MoveStats Play(int slot, int column, MoveRecord record = null)
        {
            if (!CanPlay(slot, column))
            {
                throw new InvalidOperationException($"Cannot play slot {slot} into column {column} ({State}).");
            }

            Jelly jelly = Tray.Take(slot);
            MoveStats stats = _resolver.Drop(Board, column, jelly, record);
            Moves++;

            UpdateState();
            TrayRefilled = State == GameState.Playing && Tray.IsEmpty;
            if (TrayRefilled)
            {
                Tray.Refill(Board);
            }

            return stats;
        }

        private void UpdateState()
        {
            if (Board.IsCleared)
            {
                State = GameState.Won;
            }
            else if (Board.IsFull)
            {
                State = GameState.Lost;
            }
            else
            {
                State = GameState.Playing;
            }
        }
    }
}
