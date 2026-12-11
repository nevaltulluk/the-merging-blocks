using System.Collections.Generic;
using MergingBlocks.Services.Powerups;

namespace MergingBlocks.Services.Progress
{
    // Fired by the game scene once, when a level ends. What it means for the player's progress is
    // ProgressionService's call; analytics, achievements and the like can listen too.
    public readonly struct LevelCompleted
    {
        // 1-based level number; ignored for a saved level file, which is not on the level path.
        public readonly int Level;
        public readonly bool IsSavedLevel;
        public readonly bool Won;
        public readonly int Moves;

        public LevelCompleted(int level, bool isSavedLevel, bool won, int moves)
        {
            Level = level;
            IsSavedLevel = isSavedLevel;
            Won = won;
            Moves = moves;
        }

        public override string ToString() =>
            $"{(IsSavedLevel ? "Saved level" : $"Level {Level}")} {(Won ? "won" : "lost")} in {Moves} moves";
    }

    // Powerups of one kind actually added to the player's stock.
    public readonly struct PowerupReward
    {
        public readonly Powerup Powerup;
        public readonly int Count;

        public PowerupReward(Powerup powerup, int count)
        {
            Powerup = powerup;
            Count = count;
        }
    }

    // Fired by ProgressionService after a first win moved progress on and handed out that level's
    // powerups (and saved both). Rewards is empty when the player was already at the cap for them.
    public readonly struct LevelRewarded
    {
        public readonly int Level;
        public readonly IReadOnlyList<PowerupReward> Rewards;

        public LevelRewarded(int level, IReadOnlyList<PowerupReward> rewards)
        {
            Level = level;
            Rewards = rewards;
        }
    }
}
