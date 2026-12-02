using System;

namespace GeoStory.Core
{
    // The one place where a position is rounded to 3 decimals (about 100 m).
    // Nothing may send a position anywhere before it has been through here. The
    // backend rounds again, but it must never be the first line of defence.
    public static class PositionRounding
    {
        private const double Scale = 1000.0;

        // Half a step rounds away from zero, as in the Flutter app.
        public static double Round(double value)
        {
            return Math.Round(value * Scale, MidpointRounding.AwayFromZero) / Scale;
        }

        // False for anything that is not a real position, so it is never sent.
        public static bool TryRound(double latitude, double longitude, out double roundedLatitude, out double roundedLongitude)
        {
            roundedLatitude = 0.0;
            roundedLongitude = 0.0;
            if (!IsCoordinate(latitude, 90.0) || !IsCoordinate(longitude, 180.0))
            {
                return false;
            }
            roundedLatitude = Round(latitude);
            roundedLongitude = Round(longitude);
            return true;
        }

        private static bool IsCoordinate(double value, double limit)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && Math.Abs(value) <= limit;
        }
    }
}
