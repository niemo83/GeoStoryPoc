namespace GeoStory.Core
{
    // The number that decides how a square's objects are arranged. It comes only from
    // the square, so the same square always looks the same. It is the Flutter app's
    // tileSeed, worked out in 64 bits as Dart does.
    public static class SquareSeed
    {
        public static int For(RoundedPosition position)
        {
            return For(SquareId.From(position));
        }

        public static int For(SquareId square)
        {
            return (int)((((long)square.LatitudeCell * 73856093) ^ ((long)square.LongitudeCell * 19349663)) & 0x7fffffff);
        }
    }
}
