using System.Globalization;
using System.Threading;
using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class SceneRequestTests
    {
        private static RoundedPosition Position(double lat, double lon)
        {
            Assert.IsTrue(RoundedPosition.TryCreate(lat, lon, out var position));
            return position;
        }

        [Test]
        public void RoundedPosition_IsRoundedWhateverWasPassedIn()
        {
            var position = Position(61.12349, 25.45651);

            Assert.AreEqual(61.123, position.Latitude, 1e-9);
            Assert.AreEqual(25.457, position.Longitude, 1e-9);
        }

        [TestCase(91.0, 0.0)]
        [TestCase(0.0, 181.0)]
        [TestCase(double.NaN, 0.0)]
        public void RoundedPosition_CannotBeMadeFromAnInvalidPosition(double lat, double lon)
        {
            Assert.IsFalse(RoundedPosition.TryCreate(lat, lon, out var position));
            Assert.IsNull(position);
        }

        [Test]
        public void Body_HoldsTheRoundedPositionAndNothingElseAboutWhereYouAre()
        {
            var ok = SceneRequestBody.TryBuild(Position(61.12349, 25.45651), "en", "evening", out var json);

            Assert.IsTrue(ok);
            Assert.AreEqual("{\"lat\":61.123,\"lon\":25.457,\"lang\":\"en\",\"timeOfDay\":\"evening\"}", json);
        }

        [Test]
        public void Body_WritesNumbersTheSameWayOnAFinnishPhone()
        {
            var before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("fi-FI");
                SceneRequestBody.TryBuild(Position(61.123, 25.456), "fi", "night", out var json);

                Assert.AreEqual("{\"lat\":61.123,\"lon\":25.456,\"lang\":\"fi\",\"timeOfDay\":\"night\"}", json);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [Test]
        public void Body_WritesWholeAndNegativeNumbersPlainly()
        {
            SceneRequestBody.TryBuild(Position(-33.5, 0.0), "en", "morning", out var json);

            Assert.AreEqual("{\"lat\":-33.5,\"lon\":0,\"lang\":\"en\",\"timeOfDay\":\"morning\"}", json);
        }

        [TestCase("de", "evening")]
        [TestCase("en", "teatime")]
        [TestCase(null, "evening")]
        [TestCase("en", null)]
        [TestCase("en\"", "evening")]
        public void Body_RefusesValuesTheBackendDoesNotAllow(string lang, string timeOfDay)
        {
            Assert.IsFalse(SceneRequestBody.TryBuild(Position(61.0, 25.0), lang, timeOfDay, out var json));
            Assert.IsNull(json);
        }

        [Test]
        public void Body_RefusesAMissingPosition()
        {
            Assert.IsFalse(SceneRequestBody.TryBuild(null, "en", "evening", out _));
        }

        [TestCase("http://192.168.50.113:3000", "http://192.168.50.113:3000")]
        [TestCase("http://192.168.50.113:3000/", "http://192.168.50.113:3000")]
        [TestCase("  https://api.example.org/v1/  ", "https://api.example.org/v1")]
        public void Url_IsTidiedUp(string text, string expected)
        {
            Assert.IsTrue(SceneApiUrl.TryNormalize(text, true, out var baseUrl));
            Assert.AreEqual(expected, baseUrl);
        }

        [Test]
        public void Url_PlainHttpIsRefusedUnlessTheBuildAllowsIt()
        {
            Assert.IsFalse(SceneApiUrl.TryNormalize("http://192.168.50.113:3000", false, out var refused));
            Assert.IsNull(refused);
            Assert.IsTrue(SceneApiUrl.TryNormalize("http://192.168.50.113:3000", true, out _));
        }

        [Test]
        public void Url_HttpsIsAlwaysAccepted()
        {
            Assert.IsTrue(SceneApiUrl.TryNormalize("https://api.example.org", false, out var baseUrl));
            Assert.AreEqual("https://api.example.org", baseUrl);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not a url")]
        [TestCase("192.168.50.113:3000")]
        [TestCase("ftp://example.org")]
        [TestCase("file:///sdcard/scene")]
        [TestCase("javascript:alert(1)")]
        [TestCase("http://user:secret@example.org")]
        [TestCase("http://example.org/?key=abc")]
        [TestCase("http://example.org/#frag")]
        public void Url_RefusesAnythingThatIsNotAPlainWebAddress(string text)
        {
            Assert.IsFalse(SceneApiUrl.TryNormalize(text, true, out var baseUrl));
            Assert.IsNull(baseUrl);
        }

        [Test]
        public void ForRelease_UsesAnHttpsAddressGivenAtBuildTime()
        {
            Assert.AreEqual("https://api.example.org/v1", SceneApiUrl.ForRelease(" https://api.example.org/v1/ "));
        }

        [TestCase("http://api.example.org")]
        [TestCase(Home)]
        [TestCase(null)]
        [TestCase("")]
        [TestCase("not a url")]
        public void ForRelease_GivesNoAddressForPlainHttpOrAMissingOrBadOne(string buildAddress)
        {
            Assert.IsNull(SceneApiUrl.ForRelease(buildAddress));
        }

        private const string Home = "http://192.168.50.113:3000";
        private const string Tailnet = "http://100.64.0.7:3000";

        [Test]
        public void Choose_UsesTheLaunchAddressAndRemembersIt()
        {
            var chosen = SceneApiUrl.Choose(Tailnet, Home, true, out var toRemember);

            Assert.AreEqual(Tailnet, chosen);
            Assert.AreEqual(Tailnet, toRemember);
        }

        [Test]
        public void Choose_FallsBackToTheRememberedAddressWhenNoneIsGiven()
        {
            var chosen = SceneApiUrl.Choose(null, Tailnet, true, out var toRemember);

            Assert.AreEqual(Tailnet, chosen);
            Assert.AreEqual(Tailnet, toRemember);
        }

        [Test]
        public void Choose_ABlankLaunchAddressForgetsTheRememberedOne()
        {
            var chosen = SceneApiUrl.Choose("  ", Tailnet, true, out var toRemember);

            Assert.IsNull(chosen);
            Assert.IsNull(toRemember);
        }

        [Test]
        public void Choose_ABadLaunchAddressGivesNoneAndKeepsTheRememberedOne()
        {
            var chosen = SceneApiUrl.Choose("100.64.0.7:3000", Tailnet, true, out var toRemember);

            Assert.IsNull(chosen);
            Assert.AreEqual(Tailnet, toRemember);
        }

        [Test]
        public void Choose_NeverUsesPlainHttpWhereItIsNotAllowed()
        {
            Assert.IsNull(SceneApiUrl.Choose(Tailnet, null, false, out var fromLaunch));
            Assert.IsNull(fromLaunch);
            Assert.IsNull(SceneApiUrl.Choose(null, Tailnet, false, out _));
        }

        [Test]
        public void Choose_HasNoAddressWhenNothingIsGivenOrRemembered()
        {
            Assert.IsNull(SceneApiUrl.Choose(null, null, true, out var toRemember));
            Assert.IsNull(toRemember);
        }

        [Test]
        public void Scene_IsTrimmedAndKeepsItsSetting()
        {
            var ok = SceneValidation.TryCreate("  The Shore ", " Mist curls. Lights glow. ", " calm ", "lakeside_village", out var scene);

            Assert.IsTrue(ok);
            Assert.AreEqual("The Shore", scene.Title);
            Assert.AreEqual("Mist curls. Lights glow.", scene.Text);
            Assert.AreEqual("calm", scene.Mood);
            Assert.AreEqual(SceneSetting.LakesideVillage, scene.Setting);
        }

        [Test]
        public void Scene_WithAnUnknownSettingIsStillShown()
        {
            Assert.IsTrue(SceneValidation.TryCreate("T", "One. Two.", "calm", "space_station", out var scene));
            Assert.AreEqual(SceneSetting.Unknown, scene.Setting);
        }

        [TestCase(null, "One. Two.", "calm")]
        [TestCase("", "One. Two.", "calm")]
        [TestCase("   ", "One. Two.", "calm")]
        [TestCase("T", null, "calm")]
        [TestCase("T", "   ", "calm")]
        [TestCase("T", "One. Two.", null)]
        [TestCase("T", "One. Two.", "")]
        public void Scene_IsRefusedWhenAFieldIsMissingOrBlank(string title, string text, string mood)
        {
            Assert.IsFalse(SceneValidation.TryCreate(title, text, mood, "village_square", out var scene));
            Assert.IsNull(scene);
        }

        [Test]
        public void Scene_IsRefusedWhenAFieldIsTooLong()
        {
            var longTitle = new string('a', SceneValidation.MaxTitleLength + 1);
            var longText = new string('a', SceneValidation.MaxTextLength + 1);
            var longMood = new string('a', SceneValidation.MaxMoodLength + 1);

            Assert.IsFalse(SceneValidation.TryCreate(longTitle, "One. Two.", "calm", "x", out _));
            Assert.IsFalse(SceneValidation.TryCreate("T", longText, "calm", "x", out _));
            Assert.IsFalse(SceneValidation.TryCreate("T", "One. Two.", longMood, "x", out _));
        }

        [Test]
        public void Scene_AcceptsFieldsExactlyAtTheLimit()
        {
            var title = new string('a', SceneValidation.MaxTitleLength);
            var text = new string('a', SceneValidation.MaxTextLength);
            var mood = new string('a', SceneValidation.MaxMoodLength);

            Assert.IsTrue(SceneValidation.TryCreate(title, text, mood, "x", out _));
        }
    }
}
