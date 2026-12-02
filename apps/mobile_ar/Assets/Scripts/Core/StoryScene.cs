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
    public enum SceneFailure { Network, Server }

    public static class SceneMessages
    {
        public static string For(SceneFailure failure)
        {
            switch (failure)
            {
                case SceneFailure.Network:
                    return "Could not reach the story server. Check your connection and try again.";
                default:
                    return "The story server had a problem. Please try again in a moment.";
            }
        }
    }
}
