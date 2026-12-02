using System;

namespace GeoStory.Core
{
    public enum Direction { North, East, South, West }

    // Where the viewer stands, in metres east and north of the middle of the square.
    // It holds no latitude or longitude, and it is never stored, logged or sent.
    public readonly struct Offset
    {
        public Offset(float east, float north)
        {
            East = east;
            North = north;
        }

        public float East { get; }

        public float North { get; }

        public float Length
        {
            get { return (float)Math.Sqrt(East * East + North * North); }
        }
    }

    // How the viewer moves inside the square: from GPS readings or from the step
    // buttons, never further than LimitMeters from the middle.
    public static class SquareMotion
    {
        public const float StepMeters = 10f;
        public const float LimitMeters = 30f;

        // Each GPS reading pulls the target this far towards the reading, so a
        // jumpy reading does not throw the view around.
        public const float GpsSmoothing = 0.35f;

        private const double MetersPerDegree = PositionShift.MetersPerDegree;

        // The offset of a raw position from the centre of the square it is in. The
        // square is the 3-decimal cell that PositionRounding gives, the same one the
        // scene API picks the scene for, and the same definition as the Flutter app.
        // Nothing is kept between readings, so no raw position is held anywhere.
        public static Offset FromSquareCentre(double latitude, double longitude)
        {
            var centreLatitude = PositionRounding.Round(latitude);
            var centreLongitude = PositionRounding.Round(longitude);
            var north = (latitude - centreLatitude) * MetersPerDegree;
            var east = (longitude - centreLongitude) * MetersPerDegree * Math.Cos(latitude * Math.PI / 180.0);
            return new Offset((float)east, (float)north);
        }

        // Pulls an offset that is too far out back to the edge, along the same line.
        public static Offset Limit(Offset offset)
        {
            var length = offset.Length;
            if (length <= LimitMeters)
            {
                return offset;
            }
            var scale = LimitMeters / length;
            return new Offset(offset.East * scale, offset.North * scale);
        }

        public static Offset Step(Offset from, Direction direction)
        {
            switch (direction)
            {
                case Direction.North:
                    return Limit(new Offset(from.East, from.North + StepMeters));
                case Direction.East:
                    return Limit(new Offset(from.East + StepMeters, from.North));
                case Direction.South:
                    return Limit(new Offset(from.East, from.North - StepMeters));
                default:
                    return Limit(new Offset(from.East - StepMeters, from.North));
            }
        }

        // Where the viewer heads after a GPS reading. A reading is already inside its own
        // square, so it needs no limit like the step buttons have. Across a square edge
        // (or on the first reading) the reading is taken as it is, because the offset is
        // measured from a different middle and smoothing would drag the view across.
        public static Offset GpsTarget(Offset previous, Offset reading, bool newSquare)
        {
            return newSquare ? reading : Smooth(previous, reading);
        }

        // Moves the previous target part of the way to the new reading.
        public static Offset Smooth(Offset previous, Offset next)
        {
            return new Offset(
                previous.East + (next.East - previous.East) * GpsSmoothing,
                previous.North + (next.North - previous.North) * GpsSmoothing);
        }
    }
}
