using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Rules;
using MergingBlocks.Services.Levels;
using NUnit.Framework;
using UnityEditor;

namespace MergingBlocks.Tests.EditMode
{
    // Guards the tuned difficulty ramp of the shipped level list: every level can be cleared by a
    // player who looks one move ahead, the first is not a one-move freebie, and no level is easier
    // than the one before it. Re-tune with Window > Merging Blocks > Difficulty Report.
    public sealed class LevelListTests
    {
        private const string LevelListPath = "Assets/Data/LevelList.asset";

        [Test]
        public void ShippedLevels_AreClearable_AndGetHarder()
        {
            LevelList list = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
            Assert.IsNotNull(list, $"No level list at {LevelListPath}");
            Assert.Greater(list.Count, 1);

            int previous = 0;
            for (int number = 1; number <= list.Count; number++)
            {
                LevelParams level = list.Get(number);
                SimulationResult careful = LevelSimulator.Play(level, PlayStyle.Careful);

                Assert.IsTrue(careful.Won, $"Level {number} ({level}): {careful}");
                Assert.GreaterOrEqual(careful.Moves, previous, $"Level {number} is easier than level {number - 1}.");
                previous = careful.Moves;
            }

            Assert.Greater(LevelSimulator.Play(list.Get(1), PlayStyle.Careful).Moves, 1, "Level 1 clears in one move.");
        }
    }
}
