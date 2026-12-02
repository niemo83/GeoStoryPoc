using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class SquareMotionTests
    {
        private const float Tolerance = 1e-3f;

        [Test]
        public void FromSquareCentre_IsZeroAtTheCentre()
        {
            var offset = SquareMotion.FromSquareCentre(61.123, 25.456);

            Assert.AreEqual(0f, offset.East, Tolerance);
            Assert.AreEqual(0f, offset.North, Tolerance);
        }

        [Test]
        public void FromSquareCentre_MovingNorthGivesMetresNorth()
        {
            var offset = SquareMotion.FromSquareCentre(61.1231, 25.456);

            Assert.AreEqual(11.132f, offset.North, 0.01f);
            Assert.AreEqual(0f, offset.East, Tolerance);
        }

        [Test]
        public void FromSquareCentre_EastMetresShrinkWithLatitude()
        {
            var atEquator = SquareMotion.FromSquareCentre(0.0, 25.0001);
            var atSixty = SquareMotion.FromSquareCentre(60.0, 25.0001);

            Assert.AreEqual(11.132f, atEquator.East, 0.01f);
            Assert.AreEqual(5.566f, atSixty.East, 0.01f);
        }

        [Test]
        public void FromSquareCentre_FlipsToTheNextSquareAcrossTheEdge()
        {
            // 61.1234 is in the square centred on 61.123, 61.1236 in the one centred on 61.124.
            var justBefore = SquareMotion.FromSquareCentre(61.1234, 25.456);
            var justAfter = SquareMotion.FromSquareCentre(61.1236, 25.456);

            Assert.AreEqual(44.528f, justBefore.North, 0.05f);
            Assert.AreEqual(-44.528f, justAfter.North, 0.05f);
        }

        [Test]
        public void FromSquareCentre_HoldsNothingAboutWhereYouWereBefore()
        {
            // The same position always gives the same offset, whatever came first.
            var first = SquareMotion.FromSquareCentre(61.1234, 25.4567);
            SquareMotion.FromSquareCentre(10.0, 10.0);
            var again = SquareMotion.FromSquareCentre(61.1234, 25.4567);

            Assert.AreEqual(first.East, again.East);
            Assert.AreEqual(first.North, again.North);
        }

        [Test]
        public void Limit_KeepsAnOffsetInsideTheLimit()
        {
            var offset = SquareMotion.Limit(new Offset(20f, 20f));

            Assert.AreEqual(20f, offset.East, Tolerance);
            Assert.AreEqual(20f, offset.North, Tolerance);
        }

        [Test]
        public void Limit_PullsAFarOffsetBackAlongTheSameLine()
        {
            var offset = SquareMotion.Limit(new Offset(30f, 40f));

            Assert.AreEqual(18f, offset.East, Tolerance);
            Assert.AreEqual(24f, offset.North, Tolerance);
            Assert.AreEqual(SquareMotion.LimitMeters, offset.Length, Tolerance);
        }

        [TestCase(Direction.North, 0f, 10f)]
        [TestCase(Direction.East, 10f, 0f)]
        [TestCase(Direction.South, 0f, -10f)]
        [TestCase(Direction.West, -10f, 0f)]
        public void Step_MovesTenMetresInTheDirection(Direction direction, float east, float north)
        {
            var offset = SquareMotion.Step(new Offset(0f, 0f), direction);

            Assert.AreEqual(east, offset.East, Tolerance);
            Assert.AreEqual(north, offset.North, Tolerance);
        }

        [Test]
        public void Step_StopsAtTheEdge()
        {
            var offset = new Offset(0f, 0f);
            for (var i = 0; i < 5; i++)
            {
                offset = SquareMotion.Step(offset, Direction.North);
            }

            Assert.AreEqual(0f, offset.East, Tolerance);
            Assert.AreEqual(SquareMotion.LimitMeters, offset.North, Tolerance);
        }

        [Test]
        public void Step_AtTheEdgeSlidesAlongItInsteadOfLeaving()
        {
            var offset = SquareMotion.Step(new Offset(30f, 0f), Direction.North);

            Assert.AreEqual(SquareMotion.LimitMeters, offset.Length, Tolerance);
            Assert.Greater(offset.North, 0f);
        }

        [Test]
        public void Smooth_MovesPartOfTheWayToTheReading()
        {
            var offset = SquareMotion.Smooth(new Offset(0f, 0f), new Offset(10f, 20f));

            Assert.AreEqual(3.5f, offset.East, Tolerance);
            Assert.AreEqual(7f, offset.North, Tolerance);
        }
    }
}
