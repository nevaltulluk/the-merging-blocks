using System;
using MergingBlocks.Core.Model;

namespace MergingBlocks.Core.Rules
{
    // Color Expand: after a blast leaves holes in a jelly, the colors still in it grow to fill them.
    //
    // Every way of filling the holes with the remaining colors is tried, and only results where each
    // color is still one rectangular piece count; pieces only grow, never shrink. When more than one
    // result is possible, the rule is:
    //   1. Grow vertically first. A hole takes the color of the quarter above or below it, the way
    //      things fall in this game. [A B / C _] becomes [A B / C B], not [A B / C C].
    //   2. Ties go to the first result in quarter order (top-left, top-right, bottom-left,
    //      bottom-right, colors in the order they first appear), so the outcome is always the same.
    public static class JellyExpander
    {
        // Returns the jelly with its holes filled. A complete jelly comes back as it is, an empty one
        // stays empty (it is removed from the board instead).
        public static Jelly Expand(Jelly jelly)
        {
            if (jelly.IsComplete || jelly.IsEmpty)
            {
                return jelly;
            }

            Span<Quarter> holes = stackalloc Quarter[Quarters.Count];
            int holeCount = 0;
            Span<JellyColor> colors = stackalloc JellyColor[Quarters.Count];
            int colorCount = 0;

            for (int i = 0; i < Quarters.Count; i++)
            {
                Quarter quarter = (Quarter)i;
                JellyColor color = jelly[quarter];
                if (color.IsNone)
                {
                    holes[holeCount++] = quarter;
                }
                else if (colors.Slice(0, colorCount).IndexOf(color) < 0)
                {
                    colors[colorCount++] = color;
                }
            }

            Jelly best = Jelly.Empty;
            int bestScore = -1;

            // Count through every assignment of a color to each hole: a number in base colorCount
            // with holeCount digits. At most 3 holes and 3 colors, so at most 27 tries.
            int combinations = 1;
            for (int i = 0; i < holeCount; i++)
            {
                combinations *= colorCount;
            }

            for (int combination = 0; combination < combinations; combination++)
            {
                Jelly candidate = jelly;
                int digits = combination;
                for (int h = 0; h < holeCount; h++)
                {
                    candidate = candidate.With(holes[h], colors[digits % colorCount]);
                    digits /= colorCount;
                }

                if (!candidate.IsValid)
                {
                    continue;
                }

                int score = VerticalGrowth(jelly, candidate, holes.Slice(0, holeCount));
                if (score > bestScore)
                {
                    best = candidate;
                    bestScore = score;
                }
            }

            if (bestScore < 0)
            {
                // Cannot happen with rectangular pieces, but a rule bug should be loud, not silent.
                throw new InvalidOperationException($"No way to expand {jelly}.");
            }

            return best;
        }

        // How many holes took the color of the quarter above or below them (one that was not a hole).
        private static int VerticalGrowth(Jelly before, Jelly after, ReadOnlySpan<Quarter> holes)
        {
            int score = 0;
            foreach (Quarter hole in holes)
            {
                JellyColor partner = before[(Quarter)((int)hole ^ 2)];
                if (!partner.IsNone && partner == after[hole])
                {
                    score++;
                }
            }

            return score;
        }
    }
}
