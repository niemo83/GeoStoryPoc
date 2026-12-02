using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class PositionRoundingTests
    {
        [TestCase(61.1234, 61.123)]
        [TestCase(61.1236, 61.124)]
        [TestCase(25.4564, 25.456)]
        [TestCase(-61.1236, -61.124)]
        [TestCase(-0.0004, 0.0)]
        public void Round_KeepsThreeDecimals(double value, double expected)
        {
            Assert.AreEqual(expected, PositionRounding.Round(value), 1e-9);
        }

        [Test]
        public void TryRound_RoundsBothCoordinates()
        {
            var ok = PositionRounding.TryRound(61.12349, 25.45651, out var lat, out var lon);

            Assert.IsTrue(ok);
            Assert.AreEqual(61.123, lat, 1e-9);
            Assert.AreEqual(25.457, lon, 1e-9);
        }

        [Test]
        public void TryRound_AcceptsTheLimits()
        {
            Assert.IsTrue(PositionRounding.TryRound(90.0, 180.0, out _, out _));
            Assert.IsTrue(PositionRounding.TryRound(-90.0, -180.0, out _, out _));
        }

        [TestCase(90.1, 0.0)]
        [TestCase(-90.1, 0.0)]
        [TestCase(0.0, 180.1)]
        [TestCase(0.0, -180.1)]
        [TestCase(double.NaN, 0.0)]
        [TestCase(0.0, double.NaN)]
        [TestCase(double.PositiveInfinity, 0.0)]
        [TestCase(0.0, double.NegativeInfinity)]
        public void TryRound_RejectsPositionsThatAreNotReal(double lat, double lon)
        {
            var ok = PositionRounding.TryRound(lat, lon, out var roundedLat, out var roundedLon);

            Assert.IsFalse(ok);
            // A rejected position must not leave a usable value behind.
            Assert.AreEqual(0.0, roundedLat);
            Assert.AreEqual(0.0, roundedLon);
        }
    }
}
