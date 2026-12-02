namespace GeoStory.Core
{
    // A development-only test aid: moves a position north so that crossing squares can
    // be tested without walking, as the Flutter app's debug offset does. It is applied
    // to the raw latitude before rounding, so the result is rounded like every other
    // position. A step is longer than a square, so every step enters a new square.
    public static class PositionShift
    {
        public const double StepNorthMeters = 150;

        // Metres in one degree of latitude, also used to turn offsets into metres.
        public const double MetersPerDegree = 111320.0;

        public static double Latitude(double latitude, double northMeters)
        {
            return latitude + northMeters / MetersPerDegree;
        }
    }
}
