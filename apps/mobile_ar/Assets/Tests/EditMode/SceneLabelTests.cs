using System;
using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class SceneLabelTests
    {
        [TestCase(0, 0, "night")]
        [TestCase(4, 59, "night")]
        [TestCase(5, 0, "morning")]
        [TestCase(11, 59, "morning")]
        [TestCase(12, 0, "afternoon")]
        [TestCase(16, 59, "afternoon")]
        [TestCase(17, 0, "evening")]
        [TestCase(21, 59, "evening")]
        [TestCase(22, 0, "night")]
        [TestCase(23, 59, "night")]
        public void TimeOfDay_MatchesTheFlutterHours(int hour, int minute, string expected)
        {
            var time = new DateTime(2026, 12, 2, hour, minute, 0);

            Assert.AreEqual(expected, TimeOfDayLabel.For(time));
        }

        [TestCase("lakeside_village", SceneSetting.LakesideVillage)]
        [TestCase("pine_forest", SceneSetting.PineForest)]
        [TestCase("stone_harbour", SceneSetting.StoneHarbour)]
        [TestCase("windmill_meadow", SceneSetting.WindmillMeadow)]
        [TestCase("lookout_hill", SceneSetting.LookoutHill)]
        [TestCase("village_square", SceneSetting.VillageSquare)]
        public void Setting_ReadsEveryIdTheBackendSends(string id, SceneSetting expected)
        {
            Assert.AreEqual(expected, SceneSettings.FromId(id));
        }

        [TestCase("space_station")]
        [TestCase("")]
        [TestCase(null)]
        public void Setting_GivesUnknownForAnythingElse(string id)
        {
            Assert.AreEqual(SceneSetting.Unknown, SceneSettings.FromId(id));
        }
    }
}
