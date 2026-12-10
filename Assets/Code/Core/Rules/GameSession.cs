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
    // Won: every target of the level's goal is reached, or the board has no jellies left. Lost: no column can take a jelly (every cell is taken, or
    // frozen jellies block the tops of the columns that still have holes).
    public sealed class GameSession
    {
        private readonly MoveResolver _resolver = new MoveResolver();
        private readonly bool _refillOnPlay;
        private MoveRecord _goalRecord;

        // goal, when given, wins the level once its targets are reached; without one only clearing the
        // board does.
        public GameSession(Board board, int colors, int seed, bool refillOnPlay = true, float hiddenRate = 0f,
            LevelGoal goal = null)
        {
            _refillOnPlay = refillOnPlay;
            Goal = goal;
            Board = board ?? throw new ArgumentNullException(nameof(board));

            // Its own stream, so the offers do not shift if the level generator's use of the seed does.
            Tray = new JellyTray(new SlotJellyGenerator(colors), new SeededRandom(unchecked(seed * 31 + 7)),
                hiddenRate);

            UpdateState();
            if (State == GameState.Playing)
            {
                Tray.Refill(Board);
            }
        }

        public Board Board { get; }
        public LevelGoal Goal { get; }
        public JellyTray Tray { get; }
        public GameState State { get; private set; }
        public int Moves { get; private set; }

        // True when the last move used up the tray and a new set of three was made.
        public bool TrayRefilled { get; private set; }

        // With refillOnPlay off, true when the last move used up the tray and the game goes on: the
        // caller makes the next set with CreateOffer (anywhere, e.g. on a worker thread, from a copy
        // of the board) and hands it back with Refill. Nothing can be played until then.
        public bool NeedsRefill { get; private set; }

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
            if (record == null && Goal != null)
            {
                record = _goalRecord ??= new MoveRecord();
            }

            MoveStats stats = _resolver.Drop(Board, column, jelly, record);
            Goal?.Count(record);
            Moves++;

            UpdateState();
            bool empty = State == GameState.Playing && Tray.IsEmpty;
            TrayRefilled = empty && _refillOnPlay;
            NeedsRefill = empty && !_refillOnPlay;
            if (TrayRefilled)
            {
                Tray.Refill(Board);
            }

            return stats;
        }

        // Powerups may change the tray only between moves, while the game is on and the tray has jellies.
        public bool CanChangeTray => State == GameState.Playing && !NeedsRefill && !Tray.IsEmpty;

        // Fresh Tray powerup: new jellies, made for the board as it is now, in the slots still filled.
        public void ReplaceTray()
        {
            if (!CanChangeTray)
            {
                throw new InvalidOperationException($"Cannot replace the tray now ({State}).");
            }

            Tray.Replace(Tray.CreateReplacement(Board));
        }

        // Hint powerup: the tray jelly and column that blast the most right now. False when nothing
        // in the tray can blast, so the hint is not spent on telling the player nothing.
        public bool TryFindHint(out int slot, out int column)
        {
            if (!CanChangeTray)
            {
                slot = -1;
                column = -1;
                return false;
            }

            return Tray.TryFindBestMove(Board, out slot, out column);
        }

        // Works out the next set of three for `board` (a copy of Board taken after the move). Safe to
        // call off the main thread while NeedsRefill is set, since no move can touch the tray then.
        public SlotOffer CreateOffer(Board board)
        {
            if (!NeedsRefill)
            {
                throw new InvalidOperationException("The tray does not need a new set.");
            }

            return Tray.CreateOffer(board);
        }

        public void Refill(SlotOffer offer)
        {
            if (!NeedsRefill)
            {
                throw new InvalidOperationException("The tray does not need a new set.");
            }

            Tray.Fill(offer);
            NeedsRefill = false;
            TrayRefilled = true;
        }

        private void UpdateState()
        {
            if (Board.IsCleared || (Goal != null && Goal.IsMet))
            {
                State = GameState.Won;
            }
            else if (!Board.CanDropAnywhere)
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
