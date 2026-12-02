using System;
using System.Linq;
using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class SettingLayoutTests
    {
        private static readonly SceneSetting[] AllSettings =
        {
            SceneSetting.LakesideVillage, SceneSetting.PineForest, SceneSetting.StoneHarbour,
            SceneSetting.WindmillMeadow, SceneSetting.LookoutHill, SceneSetting.VillageSquare,
            SceneSetting.Unknown,
        };

        private static int CountOf(SettingLayout layout, SpriteKind kind)
        {
            return layout.Placements.Count(p => p.Kind == kind);
        }

        // The shortest turn between two compass directions, 0 to 180 degrees.
        private static double Apart(double a, double b)
        {
            var difference = Math.Abs(a - b) % 360;
            return difference > 180 ? 360 - difference : difference;
        }

        [Test]
        public void Layout_IsTheSameForTheSameSettingAndSeed()
        {
            foreach (var setting in AllSettings)
            {
                var first = SettingLayouts.For(setting, 42).Placements;
                var second = SettingLayouts.For(setting, 42).Placements;

                CollectionAssert.AreEqual(first, second, setting.ToString());
            }
        }

        [Test]
        public void Layout_DiffersWithTheSeed()
        {
            foreach (var setting in AllSettings)
            {
                var first = SettingLayouts.For(setting, 1).Placements;
                var second = SettingLayouts.For(setting, 2).Placements;

                CollectionAssert.AreNotEqual(first, second, setting.ToString());
            }
        }

        [Test]
        public void Layout_IsOrderedFromFarToNear()
        {
            foreach (var setting in AllSettings)
            {
                var distances = SettingLayouts.For(setting, 7).Placements.Select(p => p.Distance).ToList();

                CollectionAssert.AreEqual(distances.OrderByDescending(d => d).ToList(), distances, setting.ToString());
            }
        }

        [Test]
        public void Layout_KeepsEveryObjectInsideTheHorizonAndTheCompass()
        {
            foreach (var setting in AllSettings)
            {
                foreach (var placement in SettingLayouts.For(setting, 99).Placements)
                {
                    Assert.That(placement.Distance, Is.InRange(0.04, 0.95), setting + " " + placement.Kind);
                    Assert.That(placement.AzimuthDegrees, Is.GreaterThanOrEqualTo(0).And.LessThan(360));
                }
            }
        }

        // The objects each setting is made of, as in the Flutter app.
        [TestCase(SceneSetting.LakesideVillage, SpriteKind.Lake, 1)]
        [TestCase(SceneSetting.LakesideVillage, SpriteKind.Cottage, 5)]
        [TestCase(SceneSetting.LakesideVillage, SpriteKind.Pine, 6)]
        [TestCase(SceneSetting.PineForest, SpriteKind.Trail, 1)]
        [TestCase(SceneSetting.PineForest, SpriteKind.Pine, 24)]
        [TestCase(SceneSetting.PineForest, SpriteKind.Cottage, 1)]
        [TestCase(SceneSetting.StoneHarbour, SpriteKind.Water, 1)]
        [TestCase(SceneSetting.StoneHarbour, SpriteKind.Boat, 5)]
        [TestCase(SceneSetting.StoneHarbour, SpriteKind.Lighthouse, 1)]
        [TestCase(SceneSetting.StoneHarbour, SpriteKind.Cottage, 3)]
        [TestCase(SceneSetting.WindmillMeadow, SpriteKind.Windmill, 3)]
        [TestCase(SceneSetting.WindmillMeadow, SpriteKind.Flower, 70)]
        [TestCase(SceneSetting.WindmillMeadow, SpriteKind.Pine, 3)]
        [TestCase(SceneSetting.LookoutHill, SpriteKind.LookoutTower, 2)]
        [TestCase(SceneSetting.LookoutHill, SpriteKind.Trail, 1)]
        [TestCase(SceneSetting.LookoutHill, SpriteKind.Pine, 10)]
        [TestCase(SceneSetting.VillageSquare, SpriteKind.Cottage, 10)]
        [TestCase(SceneSetting.VillageSquare, SpriteKind.ClockTower, 1)]
        [TestCase(SceneSetting.VillageSquare, SpriteKind.Fountain, 1)]
        [TestCase(SceneSetting.VillageSquare, SpriteKind.Pine, 3)]
        [TestCase(SceneSetting.Unknown, SpriteKind.Pine, 8)]
        public void Layout_HasTheObjectsOfTheSetting(SceneSetting setting, SpriteKind kind, int count)
        {
            Assert.AreEqual(count, CountOf(SettingLayouts.For(setting, 5), kind));
        }

        [Test]
        public void Layout_HasNothingElseInEachSetting()
        {
            var expectedTotals = new[]
            {
                (SceneSetting.LakesideVillage, 12), (SceneSetting.PineForest, 26), (SceneSetting.StoneHarbour, 10),
                (SceneSetting.WindmillMeadow, 76), (SceneSetting.LookoutHill, 13), (SceneSetting.VillageSquare, 15),
                (SceneSetting.Unknown, 8),
            };

            foreach (var (setting, total) in expectedTotals)
            {
                Assert.AreEqual(total, SettingLayouts.For(setting, 5).Placements.Count, setting.ToString());
            }
        }

        [Test]
        public void Lakeside_PutsHousesAndTreesOutsideTheLake()
        {
            var layout = SettingLayouts.For(SceneSetting.LakesideVillage, 11);
            var lake = layout.Placements.Single(p => p.Kind == SpriteKind.Lake);

            Assert.That(lake.Distance, Is.InRange(0.4, 0.5));
            Assert.AreEqual(120, lake.WidthDegrees);
            foreach (var placement in layout.Placements.Where(p => p.Kind != SpriteKind.Lake))
            {
                Assert.That(Apart(placement.AzimuthDegrees, lake.AzimuthDegrees), Is.GreaterThanOrEqualTo(75 - 1e-6));
            }
        }

        [Test]
        public void Harbour_KeepsBoatsOnTheWaterAndHousesBehind()
        {
            var layout = SettingLayouts.For(SceneSetting.StoneHarbour, 23);
            var water = layout.Placements.Single(p => p.Kind == SpriteKind.Water);

            Assert.AreEqual(220, water.WidthDegrees);
            foreach (var boat in layout.Placements.Where(p => p.Kind == SpriteKind.Boat))
            {
                Assert.That(Apart(boat.AzimuthDegrees, water.AzimuthDegrees), Is.LessThanOrEqualTo(95 + 1e-6));
            }
            var lighthouse = layout.Placements.Single(p => p.Kind == SpriteKind.Lighthouse);
            Assert.That(Apart(lighthouse.AzimuthDegrees, water.AzimuthDegrees), Is.LessThanOrEqualTo(60 + 1e-6));
            foreach (var cottage in layout.Placements.Where(p => p.Kind == SpriteKind.Cottage))
            {
                Assert.That(Apart(cottage.AzimuthDegrees, water.AzimuthDegrees + 180), Is.LessThanOrEqualTo(60 + 1e-6));
            }
        }

        [Test]
        public void Square_SpacesTenHousesRoundTheSquare()
        {
            var houses = SettingLayouts.For(SceneSetting.VillageSquare, 3).Placements
                .Where(p => p.Kind == SpriteKind.Cottage).ToList();

            for (var slot = 0; slot < 10; slot++)
            {
                var near = houses.Count(h => Apart(h.AzimuthDegrees, slot * 36) <= 10 + 1e-6);
                Assert.AreEqual(1, near, "slot " + slot);
            }
        }

        [Test]
        public void Placement_WorksOutMetresFromTheMiddle()
        {
            var east = new Placement(SpriteKind.Pine, 90, 0.5, 1, 0, 0);
            var north = new Placement(SpriteKind.Pine, 0, 1, 1, 0, 0);

            Assert.AreEqual(25, east.EastMeters, 1e-9);
            Assert.AreEqual(0, east.NorthMeters, 1e-9);
            Assert.AreEqual(0, north.EastMeters, 1e-9);
            Assert.AreEqual(Placement.HorizonMeters, north.NorthMeters, 1e-9);
        }

        // The numbers come from the Flutter app's tileSeed.
        [TestCase(60.171, 24.941, 1871649868)]
        [TestCase(-33.868, 151.209, 582458003)]
        [TestCase(0.0, 0.0, 0)]
        public void Seed_MatchesTheFlutterApp(double latitude, double longitude, int expected)
        {
            Assert.IsTrue(RoundedPosition.TryCreate(latitude, longitude, out var position));

            Assert.AreEqual(expected, SquareSeed.For(position));
        }
    }
}
