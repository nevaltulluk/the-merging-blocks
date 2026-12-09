using System.Collections.Generic;

namespace MergingBlocks.Services.Powerups
{
    // What clearing a level for the first time gives: one powerup, alternating Hint (odd levels) and
    // Fresh Tray (even levels), and one of each on every fifth level as a small milestone.
    public static class PowerupRewards
    {
        // How many of each a new player starts with, so the buttons can be tried before they are earned.
        public const int StarterCount = 1;

        // Most of one powerup the player can hold; rewards past it are lost.
        public const int MaxCount = 9;

        public const int MilestoneEvery = 5;

        private static readonly Powerup[] Milestone = { Powerup.Hint, Powerup.FreshTray };
        private static readonly Powerup[] OddLevel = { Powerup.Hint };
        private static readonly Powerup[] EvenLevel = { Powerup.FreshTray };

        // Level numbers are 1-based.
        public static IReadOnlyList<Powerup> ForLevel(int level)
        {
            if (level % MilestoneEvery == 0)
            {
                return Milestone;
            }

            return level % 2 == 1 ? OddLevel : EvenLevel;
        }

        public static string DisplayName(Powerup powerup)
        {
            return powerup switch
            {
                Powerup.Hint => "Hint",
                Powerup.FreshTray => "Fresh Tray",
                _ => powerup.ToString()
            };
        }
    }
}
