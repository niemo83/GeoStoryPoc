namespace GeoStory.Core
{
    // The setting of a square, chosen by the backend from the rounded position.
    public enum SceneSetting
    {
        Unknown,
        LakesideVillage,
        PineForest,
        StoneHarbour,
        WindmillMeadow,
        LookoutHill,
        VillageSquare,
    }

    public static class SceneSettings
    {
        // An unknown or missing id gives Unknown, so a newer backend cannot break the app.
        public static SceneSetting FromId(string id)
        {
            switch (id)
            {
                case "lakeside_village":
                    return SceneSetting.LakesideVillage;
                case "pine_forest":
                    return SceneSetting.PineForest;
                case "stone_harbour":
                    return SceneSetting.StoneHarbour;
                case "windmill_meadow":
                    return SceneSetting.WindmillMeadow;
                case "lookout_hill":
                    return SceneSetting.LookoutHill;
                case "village_square":
                    return SceneSetting.VillageSquare;
                default:
                    return SceneSetting.Unknown;
            }
        }
    }
}
