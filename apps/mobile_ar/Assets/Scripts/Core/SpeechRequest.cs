namespace GeoStory.Core
{
    // What to say and in which voice. Only English and Finnish are spoken, the same
    // two the scene request allows, so a scene in any other language is never read
    // with the wrong voice. The text is checked here, before it reaches the phone.
    public sealed class SpeechRequest
    {
        // Android refuses longer input. A scene is far shorter (see SceneValidation).
        public const int MaxLength = 4000;

        private SpeechRequest(string text, string language, string country)
        {
            Text = text;
            Language = language;
            Country = country;
        }

        public string Text { get; }

        // The two parts of the voice locale, for example "fi" and "FI".
        public string Language { get; }
        public string Country { get; }

        public static bool TryCreate(string text, string lang, out SpeechRequest request)
        {
            request = null;
            if (string.IsNullOrWhiteSpace(text) || text.Length > MaxLength)
            {
                return false;
            }
            switch (lang)
            {
                // The same voices as the Flutter app: fi-FI and en-US.
                case "fi":
                    request = new SpeechRequest(text, "fi", "FI");
                    return true;
                case "en":
                    request = new SpeechRequest(text, "en", "US");
                    return true;
                default:
                    return false;
            }
        }
    }

    public enum VoiceStatus { Ready, MissingData, NotSupported }

    public static class SpeechVoice
    {
        // Reads the number Android's TextToSpeech.setLanguage gives back. Zero and
        // above mean the voice can speak (LANG_AVAILABLE, LANG_COUNTRY_AVAILABLE and
        // LANG_COUNTRY_VAR_AVAILABLE). -1 is LANG_MISSING_DATA: the voice is known but
        // not installed. Anything else, including -2 (LANG_NOT_SUPPORTED), is no voice.
        public static VoiceStatus FromSetLanguageResult(int code)
        {
            if (code >= 0)
            {
                return VoiceStatus.Ready;
            }
            return code == -1 ? VoiceStatus.MissingData : VoiceStatus.NotSupported;
        }
    }
}
