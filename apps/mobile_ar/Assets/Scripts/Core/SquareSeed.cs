using System;

namespace GeoStory.Core
{
    // The number that decides how a square's objects are arranged. It comes only from
    // the rounded position, so the same square always looks the same. It is the
    // Flutter app's tileSeed, worked out in 64 bits as Dart does.
    public static class SquareSeed
    {
        public static int For(RoundedPosition position)
        {
            var latitudeCell = (long)Math.Round(position.Latitude * 1000, MidpointRounding.AwayFromZero);
            var longitudeCell = (long)Math.Round(position.Longitude * 1000, MidpointRounding.AwayFromZero);
            return (int)(((latitudeCell * 73856093) ^ (longitudeCell * 19349663)) & 0x7fffffff);
        }
    }
}
