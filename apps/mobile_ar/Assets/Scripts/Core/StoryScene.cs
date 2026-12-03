namespace GeoStory.Core
{
    // A story scene from the scene API.
    public sealed class StoryScene
    {
        public StoryScene(string title, string text, string mood, SceneSetting setting)
        {
            Title = title;
            Text = text;
            Mood = mood;
            Setting = setting;
        }

        public string Title { get; }

        public string Text { get; }

        public string Mood { get; }

        public SceneSetting Setting { get; }
    }

    // The AI's output is untrusted. The backend checks it, and the app checks it
    // again before showing or speaking anything. The limits are the backend's.
    public static class SceneValidation
    {
        public const int MaxTitleLength = 80;
        public const int MaxMoodLength = 30;
        public const int MaxTextLength = 600;

        public static bool TryCreate(string title, string text, string mood, string settingId, out StoryScene scene)
        {
            scene = null;
            if (!IsText(title, MaxTitleLength) || !IsText(text, MaxTextLength) || !IsText(mood, MaxMoodLength))
            {
                return false;
            }
            scene = new StoryScene(title.Trim(), text.Trim(), mood.Trim(), SceneSettings.FromId(settingId));
            return true;
        }

        private static bool IsText(string value, int maxLength)
        {
            return value != null && value.Trim().Length > 0 && value.Length <= maxLength;
        }
    }

    // What can go wrong when asking for a scene. The app shows a fixed message for
    // each, and never a blank screen.
    // Offline: the phone has no connection at all, found before anything is sent.
    // Network: the story server did not answer. Busy: it answered that it has had too
    // many requests (HTTP 429). Server: any other problem.
    public enum SceneFailure { Network, Server, Offline, Busy }

    public static class SceneMessages
    {
        // After this many seconds of waiting, the card says it is taking longer.
        public const double SlowAfterSeconds = 8;

        public const string Finding = "Finding your story...";

        public const string FindingSlow = "Still looking for your story. The story server is slow to answer.";

        public static string For(SceneFailure failure)
        {
            switch (failure)
            {
                case SceneFailure.Offline:
                    return "No internet connection. Turn on Wi-Fi or mobile data and try again.";
                case SceneFailure.Network:
                    return "Could not reach the story server. Check your connection and try again.";
                case SceneFailure.Busy:
                    return "The story server is busy right now. Please wait a minute and try again.";
                default:
                    return "The story server had a problem. Please try again in a moment.";
            }
        }

        // What the card says while a request is running.
        public static string Loading(double secondsWaited)
        {
            return secondsWaited >= SlowAfterSeconds ? FindingSlow : Finding;
        }
    }
}
