using System;
using System.Collections.Generic;

namespace GeoStory.Core
{
    // Builds the objects of a setting. This is the Flutter app's panoramaFor, with the
    // same objects, counts, directions and distances. The same setting and seed always
    // give the same layout, and different seeds give different arrangements. The random
    // numbers are not Dart's, so a given seed does not give the very same arrangement
    // as in the Flutter app.
    public static class SettingLayouts
    {
        public static SettingLayout For(SceneSetting setting, int seed)
        {
            var random = new Random(seed);
            var placements = new List<Placement>();

            double Between(double min, double max)
            {
                return min + random.NextDouble() * (max - min);
            }

            void Add(SpriteKind kind, double? azimuth = null, double near = 0.1, double far = 0.9,
                double size = 1, double widthDegrees = 0)
            {
                placements.Add(new Placement(
                    kind,
                    Compass(azimuth ?? Between(0, 360)),
                    Between(near, far),
                    size * Between(0.85, 1.15),
                    random.Next(1000),
                    widthDegrees));
            }

            SettingLayout Build(uint groundTop, uint groundBottom, uint farHills, uint nearHills,
                double hillHeight = 0.1)
            {
                placements.Sort((a, b) => b.Distance.CompareTo(a.Distance));
                return new SettingLayout(setting, placements.AsReadOnly(), groundTop, groundBottom,
                    farHills, nearHills, hillHeight, Between(0, 360));
            }

            switch (setting)
            {
                case SceneSetting.LakesideVillage:
                {
                    var lake = Between(0, 360);
                    Add(SpriteKind.Lake, lake, 0.4, 0.5, widthDegrees: 120);
                    // Houses and trees stand on the shore, outside the directions the lake covers.
                    for (var i = 0; i < 5; i++)
                    {
                        Add(SpriteKind.Cottage, lake + Between(75, 285), 0.25, 0.85, 1.1);
                    }
                    for (var i = 0; i < 6; i++)
                    {
                        Add(SpriteKind.Pine, lake + Between(75, 285), 0.3, 0.9);
                    }
                    return Build(0xFF8BC34A, 0xFF558B2F, 0xFF9FB8AD, 0xFF7FA37A);
                }
                case SceneSetting.PineForest:
                    Add(SpriteKind.Trail, null, 0.5, 0.5, widthDegrees: 16);
                    for (var i = 0; i < 24; i++)
                    {
                        Add(SpriteKind.Pine, null, 0.1, 0.95, 1.25);
                    }
                    Add(SpriteKind.Cottage, null, 0.8, 0.9);
                    return Build(0xFF66BB6A, 0xFF2E7D32, 0xFF8FB39A, 0xFF5E8C6A);
                case SceneSetting.StoneHarbour:
                {
                    var centre = Between(0, 360);
                    Add(SpriteKind.Water, centre, 0.3, 0.35, widthDegrees: 220);
                    for (var i = 0; i < 5; i++)
                    {
                        Add(SpriteKind.Boat, centre + Between(-95, 95), 0.4, 0.8, 0.9);
                    }
                    Add(SpriteKind.Lighthouse, centre + Between(-60, 60), 0.55, 0.65);
                    for (var i = 0; i < 3; i++)
                    {
                        Add(SpriteKind.Cottage, centre + 180 + Between(-60, 60), 0.5, 0.85);
                    }
                    return Build(0xFFBDBDBD, 0xFF8D8D8D, 0xFFA7B8C8, 0xFF8CA0B3);
                }
                case SceneSetting.WindmillMeadow:
                    Add(SpriteKind.Windmill, null, 0.2, 0.3, 1.2);
                    Add(SpriteKind.Windmill, null, 0.55, 0.65);
                    Add(SpriteKind.Windmill, null, 0.82, 0.9, 0.9);
                    for (var i = 0; i < 70; i++)
                    {
                        Add(SpriteKind.Flower, null, 0.04, 0.7, 1.2);
                    }
                    for (var i = 0; i < 3; i++)
                    {
                        Add(SpriteKind.Pine, null, 0.5, 0.9);
                    }
                    return Build(0xFFDCE775, 0xFF9CCC65, 0xFFB5C99A, 0xFF8FB36F);
                case SceneSetting.LookoutHill:
                    Add(SpriteKind.LookoutTower, null, 0.6, 0.7, 1.8);
                    Add(SpriteKind.LookoutTower, null, 0.85, 0.95, 1.4);
                    Add(SpriteKind.Trail, null, 0.5, 0.5, widthDegrees: 14);
                    for (var i = 0; i < 10; i++)
                    {
                        Add(SpriteKind.Pine, null, 0.2, 0.9);
                    }
                    return Build(0xFF8BC34A, 0xFF558B2F, 0xFF90A4AE, 0xFF6F9A6A, 0.18);
                case SceneSetting.VillageSquare:
                {
                    const int houses = 10;
                    for (var i = 0; i < houses; i++)
                    {
                        Add(SpriteKind.Cottage, i * 360.0 / houses + Between(-10, 10), 0.35, 0.7, 1.15);
                    }
                    Add(SpriteKind.ClockTower, null, 0.5, 0.6, 1.3);
                    Add(SpriteKind.Fountain, null, 0.08, 0.14, 1.2);
                    for (var i = 0; i < 3; i++)
                    {
                        Add(SpriteKind.Pine, null, 0.4, 0.8, 0.8);
                    }
                    return Build(0xFFD7CCC8, 0xFFB0A49F, 0xFFB0BEC5, 0xFF90A4AE);
                }
                default:
                    for (var i = 0; i < 8; i++)
                    {
                        Add(SpriteKind.Pine, null, 0.2, 0.9);
                    }
                    return Build(0xFFB0BEC5, 0xFF90A4AE, 0xFFCFD8DC, 0xFFB0BEC5);
            }
        }

        // Brings any direction into 0 to 360 degrees.
        private static double Compass(double degrees)
        {
            var wrapped = degrees % 360;
            return wrapped < 0 ? wrapped + 360 : wrapped;
        }
    }
}
