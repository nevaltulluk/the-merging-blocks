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

        public JellyTray(SlotJellyGenerator generator, SeededRandom random)
        {
            _generator = generator;
            _random = random;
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
        public SlotOffer CreateOffer(Board board) => _generator.Generate(board, _random);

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
