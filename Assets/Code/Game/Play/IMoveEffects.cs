using UnityEngine;

namespace MergingBlocks.Game.Play
{
    // What a move's animation tells the feedback layer (sounds, particles, combo text, shake), at the
    // moment each thing happens on screen. The board view only knows when; the effects decide how.
    public interface IMoveEffects
    {
        // The dropped jelly hit its cell.
        void Landed(Vector3 position);

        // Round `round` of the chain starts (0 is the first); `blasts` pieces pop in it.
        void RoundStarted(int round, int blasts);

        // One piece popped, at `position`, in this color.
        void Blasted(Vector3 position, Color color, int colorIndex, int round);

        // A layer of ice broke at `position`; `thawed` when it was the last one.
        void Cracked(Vector3 position, Color color, bool thawed);

        // Jellies that fell in this round reached the bottom.
        void Fell();
    }
}
