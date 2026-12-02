using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class SpeechRequestTests
    {
        [TestCase("fi", "fi", "FI")]
        [TestCase("en", "en", "US")]
        public void Request_UsesTheSameVoicesAsTheFlutterApp(string lang, string language, string country)
        {
            Assert.IsTrue(SpeechRequest.TryCreate("A quiet lake.", lang, out var request));

            Assert.AreEqual(language, request.Language);
            Assert.AreEqual(country, request.Country);
            Assert.AreEqual("A quiet lake.", request.Text);
        }

        [TestCase("de")]
        [TestCase("FI")]
        [TestCase("")]
        [TestCase(null)]
        public void Request_RefusesALanguageOtherThanEnglishOrFinnish(string lang)
        {
            Assert.IsFalse(SpeechRequest.TryCreate("A quiet lake.", lang, out var request));
            Assert.IsNull(request);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void Request_RefusesBlankText(string text)
        {
            Assert.IsFalse(SpeechRequest.TryCreate(text, "en", out var request));
            Assert.IsNull(request);
        }

        [Test]
        public void Request_AcceptsTheLongestTextAndRefusesOneMore()
        {
            Assert.IsTrue(SpeechRequest.TryCreate(new string('a', SpeechRequest.MaxLength), "en", out _));
            Assert.IsFalse(SpeechRequest.TryCreate(new string('a', SpeechRequest.MaxLength + 1), "en", out _));
        }

        [TestCase(0, VoiceStatus.Ready)]
        [TestCase(1, VoiceStatus.Ready)]
        [TestCase(2, VoiceStatus.Ready)]
        [TestCase(-1, VoiceStatus.MissingData)]
        [TestCase(-2, VoiceStatus.NotSupported)]
        [TestCase(-3, VoiceStatus.NotSupported)]
        public void Voice_ReadsWhatAndroidSaysAboutALanguage(int code, VoiceStatus expected)
        {
            Assert.AreEqual(expected, SpeechVoice.FromSetLanguageResult(code));
        }
    }
}
