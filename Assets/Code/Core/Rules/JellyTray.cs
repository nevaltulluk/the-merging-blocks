using System;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Rules
{
    // The three jellies at the bottom of the screen. They are placed in any order; a new set of
    // three is only made once all three are gone, from the board as it is at that moment.
    public sealed class JellyTray
    {
        public const int SlotCount = 3;
        public const int LeftSlot = 0;
        public const int MiddleSlot = 1;
        public const int RightSlot = 2;

        private readonly SlotJellyGenerator _generator;
        private readonly SeededRandom _random;
        private readonly SlotJelly[] _slots = new SlotJelly[SlotCount];
        private readonly bool[] _filled = new bool[SlotCount];
        private readonly float _hiddenRate;

        // hiddenRate: the chance that each jelly of a new set is hidden until it is dropped.
        public JellyTray(SlotJellyGenerator generator, SeededRandom random, float hiddenRate = 0f)
        {
            _generator = generator;
            _random = random;
            _hiddenRate = hiddenRate;
        }

        public bool IsEmpty => !_filled[0] && !_filled[1] && !_filled[2];

        public bool HasJelly(int slot) => _filled[CheckSlot(slot)];

        public SlotJelly Get(int slot)
        {
            if (!HasJelly(slot))
            {
                throw new InvalidOperationException($"Slot {slot} is empty.");
            }

            return _slots[slot];
        }

        // Fills all three slots for this board. Only allowed once the tray is empty.
        public void Refill(Board board) => Fill(CreateOffer(board));

        // The expensive half of a refill: works out the next three for this board. Touches only the
        // board, the generator and the tray's random stream, so it may run on another thread while
        // nothing else uses them.
        public SlotOffer CreateOffer(Board board) => Hide(_generator.Generate(board, _random));

        // An offer for Replace: made for this board, but with a different jelly in every filled slot
        // whenever the level's colors allow one.
        public SlotOffer CreateReplacement(Board board)
        {
            SlotOffer current = new SlotOffer(
                _filled[LeftSlot] ? _slots[LeftSlot] : default,
                _filled[MiddleSlot] ? _slots[MiddleSlot] : default,
                _filled[RightSlot] ? _slots[RightSlot] : default);
            return Hide(_generator.Generate(board, _random, current));
        }

        // Rolls which jellies of an offer are hidden. Draws nothing from the random stream on levels
        // without hidden jellies, so their offers stay exactly as they were.
        private SlotOffer Hide(SlotOffer offer)
        {
            if (_hiddenRate <= 0f)
            {
                return offer;
            }

            return new SlotOffer(
                offer.Left.WithHidden(_random.NextFloat() < _hiddenRate),
                offer.Middle.WithHidden(_random.NextFloat() < _hiddenRate),
                offer.Right.WithHidden(_random.NextFloat() < _hiddenRate));
        }

        // The cheap half: puts an offer made by CreateOffer into the empty tray.
        public void Fill(SlotOffer offer)
        {
            if (!IsEmpty)
            {
                throw new InvalidOperationException("The tray still has jellies; a new set comes once all three are placed.");
            }

            _slots[LeftSlot] = offer.Left;
            _slots[MiddleSlot] = offer.Middle;
            _slots[RightSlot] = offer.Right;
            _filled[LeftSlot] = _filled[MiddleSlot] = _filled[RightSlot] = true;
        }

        // Fresh Tray: swaps the jellies still in the tray for the offer's jellies in the same slots.
        // Empty slots stay empty, so the player gets new jellies but not extra ones.
        public void Replace(SlotOffer offer)
        {
            if (IsEmpty)
            {
                throw new InvalidOperationException("The tray is empty; there is nothing to replace.");
            }

            SlotJelly[] offered = { offer.Left, offer.Middle, offer.Right };
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (_filled[slot])
                {
                    _slots[slot] = offered[slot];
                }
            }
        }

        // Hint: the jelly in the tray and the column that blast the most right now (then clear the
        // most jellies). Ties go to the leftmost slot and column. False when no move blasts anything.
        public bool TryFindBestMove(Board board, out int slot, out int column)
        {
            slot = -1;
            column = -1;
            MoveStats best = default;
            for (int candidate = 0; candidate < SlotCount; candidate++)
            {
                if (!_filled[candidate])
                {
                    continue;
                }

                _generator.Evaluate(board, _slots[candidate].Jelly, out int blastColumn, out MoveStats mostBlasts,
                    out _, out _);
                if (blastColumn < 0 || mostBlasts.Blasts == 0)
                {
                    continue;
                }

                if (slot < 0 || mostBlasts.Blasts > best.Blasts
                             || (mostBlasts.Blasts == best.Blasts && mostBlasts.ClearedJellies > best.ClearedJellies))
                {
                    slot = candidate;
                    column = blastColumn;
                    best = mostBlasts;
                }
            }

            return slot >= 0;
        }

        // Takes a jelly out to be placed.
        public Jelly Take(int slot)
        {
            Jelly jelly = Get(slot).Jelly;
            _filled[slot] = false;
            return jelly;
        }

        private static int CheckSlot(int slot)
        {
            if (slot < 0 || slot >= SlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, $"Slots are 0..{SlotCount - 1}.");
            }

            return slot;
        }
    }
}
