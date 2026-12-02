namespace GeoStory.Core
{
    // A position that has been through PositionRounding. It can only be made by
    // TryCreate, so the network code takes this type and can never be handed a raw
    // coordinate by mistake.
    public sealed class RoundedPosition
    {
        private RoundedPosition(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }

        public double Latitude { get; }

        public double Longitude { get; }

        // False for anything that is not a real position.
        public static bool TryCreate(double latitude, double longitude, out RoundedPosition position)
        {
            if (!PositionRounding.TryRound(latitude, longitude, out var roundedLatitude, out var roundedLongitude))
            {
                position = null;
                return false;
            }
            position = new RoundedPosition(roundedLatitude, roundedLongitude);
            return true;
        }
    }
}
