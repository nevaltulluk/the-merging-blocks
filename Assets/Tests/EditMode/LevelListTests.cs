using MergingBlocks.Core.Levels;
using MergingBlocks.Services.Levels;
using NUnit.Framework;
using UnityEngine;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class LevelListTests
    {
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
    }
}
