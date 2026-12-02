using System;

namespace GeoStory.Core
{
    // The time-of-day word the scene API expects. The hours match the Flutter app.
    public static class TimeOfDayLabel
    {
        public static string For(DateTime time)
        {
            var hour = time.Hour;
            if (hour >= 5 && hour < 12)
            {
                return "morning";
            }
            if (hour >= 12 && hour < 17)
            {
                return "afternoon";
            }
            if (hour >= 17 && hour < 22)
            {
                return "evening";
            }
            return "night";
        }
    }
}
