using UnityEngine;

namespace MergingBlocks.Game.Play
{
    // What a move's animation tells the feedback layer (sounds, particles, chain count, shake), at the
    // moment each thing happens on screen. The board view only knows when; the effects decide how.
    public interface IMoveEffects
    {
        // A move is about to play, with this many rounds in its chain.
        void MoveStarted(int rounds);

        // The dropped jelly hit its cell.
        void Landed(Vector3 position);

        // The dropped jelly was hidden, and its cover comes off to show the colors.
        void Uncovered(Vector3 position);

        // Round `round` of the chain starts (0 is the first); `blasts` pieces pop in it.
        void RoundStarted(int round, int blasts);

        // A shared surface throws its own chunks and reports one pop for both pieces.
        void Blasted(Vector3 position, Color color, int colorIndex, int round, bool sharedSurface = false);

        // A layer of ice broke at `position`; `thawed` when it was the last one.
        void Cracked(Vector3 position, Color color, bool thawed);

        // Jellies that fell in this round reached the bottom.
        void Fell();
    }
}
