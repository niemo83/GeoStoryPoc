using System.Globalization;

namespace GeoStory.Core
{
    // The body of POST /scene. It takes a RoundedPosition, never raw coordinates,
    // and writes numbers the same way on every phone, whatever its language.
    public static class SceneRequestBody
    {
        public static bool TryBuild(RoundedPosition position, string lang, string timeOfDay, out string json)
        {
            json = null;
            if (position == null || !IsAllowedLanguage(lang) || !IsAllowedTime(timeOfDay))
            {
                return false;
            }
            // Only values from fixed lists and numbers go in, so nothing needs escaping.
            json = "{\"lat\":" + Number(position.Latitude)
                + ",\"lon\":" + Number(position.Longitude)
                + ",\"lang\":\"" + lang
                + "\",\"timeOfDay\":\"" + timeOfDay + "\"}";
            return true;
        }

        private static string Number(double value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static bool IsAllowedLanguage(string lang)
        {
            return lang == "en" || lang == "fi";
        }

        private static bool IsAllowedTime(string timeOfDay)
        {
            return timeOfDay == "morning" || timeOfDay == "afternoon"
                || timeOfDay == "evening" || timeOfDay == "night";
        }
    }
}
