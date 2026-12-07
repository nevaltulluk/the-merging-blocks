using System;
using MergingBlocks.Core.Model;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class JellyTests
    {
        private static readonly JellyColor Red = JellyColor.FromIndex(1);
        private static readonly JellyColor Blue = JellyColor.FromIndex(2);
        private static readonly JellyColor Green = JellyColor.FromIndex(3);
        private static readonly JellyColor Yellow = JellyColor.FromIndex(4);
        private static readonly JellyColor None = JellyColor.None;

        [Test]
        public void Default_IsEmptyAndNotValid()
        {
            Jelly jelly = default;

            Assert.IsTrue(jelly.IsEmpty);
            Assert.AreEqual(Jelly.Empty, jelly);
            Assert.IsFalse(jelly.IsValid);
            Assert.AreEqual(0, jelly.ColorCount);
        }

        [Test]
        public void ColorIndex_OutsideRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => JellyColor.FromIndex(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => JellyColor.FromIndex(JellyColor.MaxColors + 1));
        }

        [Test]
        public void Solid_IsOneTwoByTwoPiece()
        {
            Jelly jelly = Jelly.Solid(Red);

            Assert.IsTrue(jelly.IsValid);
            Assert.AreEqual(1, jelly.ColorCount);
            Assert.AreEqual(QuarterMask.All, jelly.MaskOf(Red));
        }

        [Test]
        public void Halves_AreTwoPieces()
        {
            Jelly horizontal = Jelly.SplitHorizontal(Red, Blue);
            Jelly vertical = Jelly.SplitVertical(Red, Blue);

            Assert.IsTrue(horizontal.IsValid);
            Assert.IsTrue(vertical.IsValid);
            Assert.AreEqual(QuarterMask.Top, horizontal.MaskOf(Red));
            Assert.AreEqual(QuarterMask.Bottom, horizontal.MaskOf(Blue));
            Assert.AreEqual(QuarterMask.Left, vertical.MaskOf(Red));
            Assert.AreEqual(QuarterMask.Right, vertical.MaskOf(Blue));
        }

        [Test]
        public void HalfAndTwoQuarters_IsValidWithThreeColors()
        {
            Jelly jelly = new Jelly(Red, Red, Blue, Green);

            Assert.IsTrue(jelly.IsValid);
            Assert.AreEqual(3, jelly.ColorCount);
        }

        [Test]
        public void FourColors_IsValid()
        {
            Jelly jelly = new Jelly(Red, Blue, Green, Yellow);

            Assert.IsTrue(jelly.IsValid);
            Assert.AreEqual(4, jelly.ColorCount);
        }

        [Test]
        public void LShape_IsNotValid()
        {
            Assert.IsFalse(new Jelly(Red, Red, Red, Blue).IsValid);
        }

        [Test]
        public void SameColorOnDiagonal_IsNotValid()
        {
            Assert.IsFalse(new Jelly(Red, Blue, Blue, Red).IsValid);
            Assert.IsFalse(new Jelly(Red, Blue, Green, Red).IsValid);
        }

        [Test]
        public void WithAHole_IsNotCompleteOrValid()
        {
            Jelly jelly = new Jelly(Red, Red, None, Blue);

            Assert.IsFalse(jelly.IsEmpty);
            Assert.IsFalse(jelly.IsComplete);
            Assert.IsFalse(jelly.IsValid);
        }

        [Test]
        public void With_ReplacesOneQuarterOnly()
        {
            Jelly original = Jelly.Solid(Red);
            Jelly changed = original.With(Quarter.BottomRight, Blue);

            Assert.AreEqual(Red, original[Quarter.BottomRight]);
            Assert.AreEqual(Blue, changed[Quarter.BottomRight]);
            Assert.AreEqual(Red, changed[Quarter.TopLeft]);
        }

        [Test]
        public void CopyPieces_ListsEachColorOnceInQuarterOrder()
        {
            Jelly jelly = new Jelly(Red, Blue, Green, Blue);
            Span<Piece> pieces = stackalloc Piece[Quarters.Count];

            int count = jelly.CopyPieces(pieces);

            Assert.AreEqual(3, count);
            Assert.AreEqual(new Piece(Red, QuarterMask.TopLeft), pieces[0]);
            Assert.AreEqual(new Piece(Blue, QuarterMask.Right), pieces[1]);
            Assert.AreEqual(new Piece(Green, QuarterMask.BottomLeft), pieces[2]);
            Assert.AreEqual(2, pieces[1].Size);
        }

        [Test]
        public void EveryComplete2ColorJelly_IsValidOnlyAsHalves()
        {
            // Brute force over every way to paint four quarters with two colors.
            for (int bits = 1; bits < 15; bits++)
            {
                QuarterMask redMask = (QuarterMask)bits;
                Jelly jelly = Paint(redMask, Red, Blue);
                bool isHalves = redMask is QuarterMask.Top or QuarterMask.Bottom or QuarterMask.Left or QuarterMask.Right;

                Assert.AreEqual(isHalves, jelly.IsValid, jelly.ToString());
            }
        }

        [Test]
        public void Mask_RectangleCheck()
        {
            Assert.IsTrue(QuarterMask.TopRight.IsRectangle());
            Assert.IsTrue(QuarterMask.Left.IsRectangle());
            Assert.IsTrue(QuarterMask.All.IsRectangle());
            Assert.IsFalse(QuarterMask.None.IsRectangle());
            Assert.IsFalse((QuarterMask.TopLeft | QuarterMask.BottomRight).IsRectangle());
            Assert.IsFalse((QuarterMask.Top | QuarterMask.BottomLeft).IsRectangle());
        }

        [Test]
        public void Across_PairsTouchingQuarters()
        {
            Assert.AreEqual(Quarter.TopLeft, Quarter.TopRight.Across(Direction.Right));
            Assert.AreEqual(Quarter.BottomRight, Quarter.BottomLeft.Across(Direction.Left));
            Assert.AreEqual(Quarter.BottomLeft, Quarter.TopLeft.Across(Direction.Up));
            Assert.AreEqual(Quarter.TopRight, Quarter.BottomRight.Across(Direction.Down));
        }

        [Test]
        public void Edge_IsTheSideFacingTheDirection()
        {
            Assert.AreEqual(QuarterMask.Top, Quarters.Edge(Direction.Up));
            Assert.AreEqual(QuarterMask.Right, Quarters.Edge(Direction.Right));

            foreach (Direction side in Directions.All)
            {
                Assert.AreEqual(side, side.Opposite().Opposite());
            }
        }

        private static Jelly Paint(QuarterMask mask, JellyColor inside, JellyColor outside)
        {
            Jelly jelly = Jelly.Solid(outside);
            for (int i = 0; i < Quarters.Count; i++)
            {
                if (mask.Contains((Quarter)i))
                {
                    jelly = jelly.With((Quarter)i, inside);
                }
            }

            return jelly;
        }
    }
}
