using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class SquareIdTests
    {
        private static SquareId SquareAt(double latitude, double longitude)
        {
            Assert.IsTrue(RoundedPosition.TryCreate(latitude, longitude, out var position));
            return SquareId.From(position);
        }

        // The cell numbers are the Flutter app's SquareId.of: thousandths of a degree.
        [TestCase(60.171, 24.941, 60171, 24941)]
        [TestCase(-33.868, 151.209, -33868, 151209)]
        [TestCase(0.0, 0.0, 0, 0)]
        [TestCase(-0.001, 0.001, -1, 1)]
        public void Square_IsTheRoundedPositionInThousandths(double latitude, double longitude, int latitudeCell, int longitudeCell)
        {
            var square = SquareAt(latitude, longitude);

            Assert.AreEqual(latitudeCell, square.LatitudeCell);
            Assert.AreEqual(longitudeCell, square.LongitudeCell);
        }

        [Test]
        public void Square_UnroundedPositionsInTheSameThousandthGiveTheSameSquare()
        {
            // 60.1712 and 60.1708 both round to 60.171, so they are one square.
            Assert.AreEqual(SquareAt(60.1712, 24.9411), SquareAt(60.1708, 24.9409));
        }

        [Test]
        public void Square_NextDoorSquaresAreDifferent()
        {
            var home = SquareAt(60.171, 24.941);

            Assert.AreNotEqual(home, SquareAt(60.172, 24.941));
            Assert.AreNotEqual(home, SquareAt(60.171, 24.942));
            Assert.IsTrue(home != SquareAt(60.172, 24.941));
            Assert.IsTrue(home == SquareAt(60.171, 24.941));
        }

        [Test]
        public void Square_EqualSquaresShareAHashCode()
        {
            Assert.AreEqual(SquareAt(60.171, 24.941).GetHashCode(), SquareAt(60.171, 24.941).GetHashCode());
        }

        // The numbers come from the Flutter app's tileSeed, as in the layout tests.
        [TestCase(60171, 24941, 1871649868)]
        [TestCase(-33868, 151209, 582458003)]
        [TestCase(0, 0, 0)]
        public void Seed_FromASquareMatchesTheFlutterApp(int latitudeCell, int longitudeCell, int expected)
        {
            Assert.AreEqual(expected, SquareSeed.For(new SquareId(latitudeCell, longitudeCell)));
        }
    }
}
