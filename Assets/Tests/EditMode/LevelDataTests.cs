using System.IO;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Services.Files;
using MergingBlocks.Services.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class LevelDataTests
    {
        private const string Folder = "memory://levels";

        private static readonly LevelParams Params = new LevelParams(321, 4, 5, 6, 0.5f);

        [Test]
        public void MatchesAcross_ComparesOnlyTouchingQuarters()
        {
            JellyColor red = JellyColor.FromIndex(1);
            JellyColor blue = JellyColor.FromIndex(2);
            Jelly redLeftBlueRight = Jelly.SplitVertical(red, blue);

            // Its blue right edge meets the neighbour's left edge.
            Assert.IsTrue(redLeftBlueRight.MatchesAcross(Direction.Right, Jelly.SplitVertical(blue, red)));
            Assert.IsFalse(redLeftBlueRight.MatchesAcross(Direction.Right, Jelly.SplitVertical(red, blue)));

            // Above it: its top edge is red then blue, so a jelly with blue on its bottom-right matches.
            Assert.IsTrue(redLeftBlueRight.MatchesAcross(Direction.Up, Jelly.Solid(blue)));
            Assert.IsFalse(redLeftBlueRight.MatchesAcross(Direction.Up, Jelly.SplitVertical(blue, red)));
        }

        [Test]
        public void Level_RoundTripsThroughJson()
        {
            LevelData original = LevelData.Generate("round-trip", Params);
            LevelData loaded = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(original));

            Assert.IsTrue(original.TryCreateBoard(out Board before, out _));
            Assert.IsTrue(loaded.TryCreateBoard(out Board after, out string error), error);
            Assert.IsTrue(before.ContentEquals(after));
            Assert.AreEqual("round-trip", loaded.Name);
            Assert.AreEqual(Params.ToString(), loaded.Params.ToString());
        }

        [Test]
        public void Broken_DataIsRejectedWithAReason()
        {
            LevelData level = LevelData.Generate("broken", Params);
            JellyData first = level.Jellies[0];

            AssertRejected(level, l => l.Jellies[0].X = 99, "outside");
            AssertRejected(level, l => l.Jellies[1] = first, "already holds");
            AssertRejected(level, l => l.Jellies[0].TopLeft = 9, "color");
            AssertRejected(level, l => l.Jellies[0] = Shape(first, 1, 1, 1, 2), "not a valid shape");
            AssertRejected(level, l => l.Params.Colors = 0, "params");
            AssertRejected(level, l => l.Version = 2, "version");
        }

        [Test]
        public void Store_SavesAndLoadsByName()
        {
            LevelStore store = new LevelStore(new InMemoryFileStore(), Folder);
            LevelData level = LevelData.Generate("saved one", Params);

            Assert.IsTrue(store.TrySave(level));
            Assert.IsTrue(store.TryLoad("saved one", out LevelData loaded));

            level.TryCreateBoard(out Board before, out _);
            loaded.TryCreateBoard(out Board after, out _);
            Assert.IsTrue(before.ContentEquals(after));
        }

        [Test]
        public void Store_RefusesUnnamedAndBrokenLevels()
        {
            InMemoryFileStore files = new InMemoryFileStore();
            LevelStore store = new LevelStore(files, Folder);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("needs a name"));
            Assert.IsFalse(store.TrySave(LevelData.Generate("", Params)));

            LevelData broken = LevelData.Generate("broken", Params);
            broken.Jellies[0].X = -1;
            files.WriteText(store.PathFor("broken"), JsonUtility.ToJson(broken));
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("not a playable level"));
            Assert.IsFalse(store.TryLoad("broken", out LevelData loaded));
            Assert.IsNull(loaded);

            Assert.IsFalse(store.TryLoad("missing", out _));
        }

        [Test]
        public void Store_UsesSafeFileNames()
        {
            LevelStore store = new LevelStore(new InMemoryFileStore(), Folder);

            Assert.AreEqual("a_b", Path.GetFileNameWithoutExtension(store.PathFor("a/b")));
        }

        [Test]
        public void Store_WritesRealFilesAndListsThem()
        {
            string folder = Path.Combine(Path.GetTempPath(), "merging-blocks-levels-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                LevelStore store = new LevelStore(new FileManager(), folder);
                Assert.IsTrue(store.TrySave(LevelData.Generate("b-level", Params)));
                Assert.IsTrue(store.TrySave(LevelData.Generate("a-level", Params)));

                CollectionAssert.AreEqual(new[] { "a-level", "b-level" }, store.ListNames());
                Assert.IsTrue(store.TryLoad("a-level", out _));
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        private static void AssertRejected(LevelData valid, System.Action<LevelData> breakIt, string expected)
        {
            LevelData copy = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(valid));
            breakIt(copy);

            Assert.IsFalse(copy.TryCreateBoard(out Board board, out string error), expected);
            Assert.IsNull(board);
            StringAssert.Contains(expected, error.ToLowerInvariant());
        }

        private static JellyData Shape(JellyData at, int topLeft, int topRight, int bottomLeft, int bottomRight)
        {
            at.TopLeft = topLeft;
            at.TopRight = topRight;
            at.BottomLeft = bottomLeft;
            at.BottomRight = bottomRight;
            return at;
        }
    }
}
