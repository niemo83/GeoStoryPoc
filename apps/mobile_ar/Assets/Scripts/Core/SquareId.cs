using System;

namespace GeoStory.Core
{
    // One rounded square of the world (0.001 degrees, roughly 110 m by 50 m at Finnish
    // latitudes). It is made from a RoundedPosition and holds whole thousandths of a
    // degree, so it carries nothing finer than the position the backend already gets.
    // The rule is the Flutter app's SquareId.of.
    public readonly struct SquareId : IEquatable<SquareId>
    {
        public SquareId(int latitudeCell, int longitudeCell)
        {
            LatitudeCell = latitudeCell;
            LongitudeCell = longitudeCell;
        }

        public int LatitudeCell { get; }

        public int LongitudeCell { get; }

        public static SquareId From(RoundedPosition position)
        {
            return new SquareId(
                (int)Math.Round(position.Latitude * 1000, MidpointRounding.AwayFromZero),
                (int)Math.Round(position.Longitude * 1000, MidpointRounding.AwayFromZero));
        }

        public bool Equals(SquareId other)
        {
            return LatitudeCell == other.LatitudeCell && LongitudeCell == other.LongitudeCell;
        }

        public override bool Equals(object obj)
        {
            return obj is SquareId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked((LatitudeCell * 397) ^ LongitudeCell);
        }

        public static bool operator ==(SquareId left, SquareId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(SquareId left, SquareId right)
        {
            return !left.Equals(right);
        }
    }
}
