using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Rules;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class LevelSimulatorTests
    {
        private static readonly LevelParams Level = new LevelParams(42, 4, 5, 6, 0.4f);

        [TestCase(PlayStyle.Careful)]
        [TestCase(PlayStyle.Random)]
        public void SameInputs_PlayTheSameGame(PlayStyle style)
        {
            SimulationResult first = LevelSimulator.Play(Level, style, 7, 200);
            SimulationResult second = LevelSimulator.Play(Level, style, 7, 200);

            Assert.AreEqual(first.End, second.End);
            Assert.AreEqual(first.Moves, second.Moves);
            Assert.AreEqual(first.LongestChain, second.LongestChain);
        }

        [Test]
        public void MoveLimit_StopsAGameStillPlaying()
        {
            SimulationResult result = LevelSimulator.Play(new LevelParams(3, 6, 6, 8, 0.55f), PlayStyle.Random, 1, 5);

            Assert.LessOrEqual(result.Moves, 5);
            if (result.Moves == 5)
            {
                Assert.AreEqual(GameState.Playing, result.End);
            }
        }

        [Test]
        public void Report_HasARowPerLevel()
        {
            LevelParams[] levels = { new LevelParams(1, 3, 4, 5, 0.3f), new LevelParams(2, 3, 4, 6, 0.35f) };
            LevelDifficulty[] report = DifficultyReport.Run(levels, 2, 30);

            Assert.AreEqual(2, report.Length);
            StringAssert.Contains("Random win", DifficultyReport.Format(report));
        }
    }
}
