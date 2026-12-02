using System.Collections.Generic;
using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class PositionShiftTests
    {
        private static SquareId SquareAt(double latitude, double longitude)
        {
            Assert.IsTrue(RoundedPosition.TryCreate(latitude, longitude, out var position));
            return SquareId.From(position);
        }

        [Test]
        public void Latitude_NoShiftChangesNothing()
        {
            Assert.AreEqual(60.1712, PositionShift.Latitude(60.1712, 0));
        }

        [Test]
        public void Latitude_AShiftNorthIsMetresOverTheLengthOfADegree()
        {
            Assert.AreEqual(60.1712 + 111.32 / 111320.0, PositionShift.Latitude(60.1712, 111.32), 1e-9);
        }

        // A step is longer than a square, so wherever you stand in a square, a step
        // takes you one or two squares north and never sideways.
        [Test]
        public void AStepAlwaysEntersANewSquareToTheNorth()
        {
            for (var i = 0; i < 1000; i++)
            {
                var latitude = 60.1705 + i * 0.000001;
                var before = SquareAt(latitude, 24.9411);
                var after = SquareAt(PositionShift.Latitude(latitude, PositionShift.StepNorthMeters), 24.9411);

                var cells = after.LatitudeCell - before.LatitudeCell;
                Assert.That(cells, Is.EqualTo(1).Or.EqualTo(2), "from " + latitude);
                Assert.AreEqual(before.LongitudeCell, after.LongitudeCell);
            }
        }

        [Test]
        public void RepeatedStepsGiveTwentyDifferentSquares()
        {
            var squares = new HashSet<SquareId>();
            for (var step = 0; step < 20; step++)
            {
                squares.Add(SquareAt(PositionShift.Latitude(60.1712, step * PositionShift.StepNorthMeters), 24.9411));
            }

            Assert.AreEqual(20, squares.Count);
        }
    }
}
