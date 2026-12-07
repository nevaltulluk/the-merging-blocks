using MergingBlocks.Core.Levels;
using MergingBlocks.Services.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class LevelListTests
    {
        private const string ShippedListPath = "Assets/Data/LevelList.asset";

        private LevelList _list;

        [SetUp]
        public void SetUp() => _list = ScriptableObject.CreateInstance<LevelList>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_list);

        [Test]
        public void DefaultLevels_AreAllValid()
        {
            for (int number = 1; number <= _list.Count; number++)
            {
                Assert.IsTrue(_list.Get(number).IsValid(), $"Level {number}: {_list.Get(number)}");
            }
        }

        [Test]
        public void NumbersPastTheEnd_Wrap()
        {
            Assert.AreEqual(_list.Get(1).Seed, _list.Get(_list.Count + 1).Seed);
        }

        [Test]
        public void Get_ReturnsACopy()
        {
            LevelParams first = _list.Get(1);
            first.Seed = -1;

            Assert.AreNotEqual(-1, _list.Get(1).Seed);
        }

        [Test]
        public void LevelParams_RoundTripsThroughJson()
        {
            LevelParams original = new LevelParams(42, 4, 5, 7, 0.4f);
            LevelParams loaded = JsonUtility.FromJson<LevelParams>(JsonUtility.ToJson(original));

            Assert.AreEqual(original.ToString(), loaded.ToString());
        }

        // A new LevelList asset starts from the code defaults; they should be the tuned list too.
        [Test]
        public void CodeDefaults_MatchTheShippedList()
        {
            LevelList shipped = LoadShipped();
            Assert.AreEqual(shipped.Count, _list.Count);
            for (int number = 1; number <= shipped.Count; number++)
            {
                Assert.AreEqual(shipped.Get(number).ToString(), _list.Get(number).ToString(), $"Level {number}");
            }
        }

        // Guards the tuned difficulty ramp: every level can be cleared by a player who looks one move
        // ahead, the first is not a one-move freebie, and no level is easier than the one before it.
        // Re-tune with Window > Merging Blocks > Difficulty Report.
        [Test]
        public void ShippedLevels_AreClearable_AndGetHarder()
        {
            LevelList shipped = LoadShipped();
            Assert.Greater(shipped.Count, 1);

            int previous = 0;
            for (int number = 1; number <= shipped.Count; number++)
            {
                LevelParams level = shipped.Get(number);
                SimulationResult careful = LevelSimulator.Play(level, PlayStyle.Careful);

                Assert.IsTrue(careful.Won, $"Level {number} ({level}): {careful}");
                Assert.GreaterOrEqual(careful.Moves, previous, $"Level {number} is easier than level {number - 1}.");
                if (number == 1)
                {
                    Assert.Greater(careful.Moves, 1, "Level 1 clears in one move.");
                }

                previous = careful.Moves;
            }
        }

        private static LevelList LoadShipped()
        {
            LevelList shipped = AssetDatabase.LoadAssetAtPath<LevelList>(ShippedListPath);
            Assert.IsNotNull(shipped, $"No level list at {ShippedListPath}");
            return shipped;
        }
    }
}
