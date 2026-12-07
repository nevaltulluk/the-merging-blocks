using System;
using System.Collections.Generic;

namespace MergingBlocks.Core.Model
{
    // Every valid jelly that can be made from the first N colors, grouped by how many colors it has.
    // Small enough to list outright (at most a few thousand for 8 colors), which lets the level
    // generator and the slot generator pick from real options instead of building jellies by hand.
    public sealed class JellyCatalog
    {
        private readonly Jelly[][] _byColorCount;

        public JellyCatalog(int colors)
        {
            if (colors < 1 || colors > JellyColor.MaxColors)
            {
                throw new ArgumentOutOfRangeException(nameof(colors), colors, $"Must be 1..{JellyColor.MaxColors}.");
            }

            Colors = colors;

            List<Jelly>[] groups = new List<Jelly>[Quarters.Count + 1];
            for (int i = 0; i < groups.Length; i++)
            {
                groups[i] = new List<Jelly>();
            }

            for (int topLeft = 1; topLeft <= colors; topLeft++)
            for (int topRight = 1; topRight <= colors; topRight++)
            for (int bottomLeft = 1; bottomLeft <= colors; bottomLeft++)
            for (int bottomRight = 1; bottomRight <= colors; bottomRight++)
            {
                Jelly jelly = new Jelly(
                    JellyColor.FromIndex(topLeft), JellyColor.FromIndex(topRight),
                    JellyColor.FromIndex(bottomLeft), JellyColor.FromIndex(bottomRight));

                if (jelly.IsValid)
                {
                    groups[jelly.ColorCount].Add(jelly);
                }
            }

            _byColorCount = new Jelly[groups.Length][];
            for (int i = 0; i < groups.Length; i++)
            {
                _byColorCount[i] = groups[i].ToArray();
            }
        }

        public int Colors { get; }

        // The valid jellies with exactly this many colors (1..4). Empty when there are not enough
        // colors, such as 4-color jellies in a 3-color level.
        public IReadOnlyList<Jelly> WithColorCount(int count)
        {
            if (count < 1 || count > Quarters.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, $"Must be 1..{Quarters.Count}.");
            }

            return _byColorCount[count];
        }

        public int Count
        {
            get
            {
                int total = 0;
                foreach (Jelly[] group in _byColorCount)
                {
                    total += group.Length;
                }

                return total;
            }
        }
    }
}
