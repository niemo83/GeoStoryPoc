using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

// Builds the lakeside scene and the Android APK. Run in batch mode
// with -executeMethod LakesideBuild.Build.
public static class LakesideBuild
{
    private const string ScenePath = "Assets/Scenes/Lakeside.unity";
    private const string ApkPath = "Builds/Android/GeoStoryAR.apk";
    private const string DevelopmentApkPath = "Builds/Android/GeoStoryAR-dev.apk";

    private const string MaterialPath = "Assets/Materials/Shape.mat";
    private const string PanelSettingsPath = "Assets/UI/PanelSettings.asset";

    // The plain material every shape starts from. Keeping it in the scene makes
    // the build include its shader.
    private static Material ShapeMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (existing != null)
        {
            return existing;
        }
        System.IO.Directory.CreateDirectory("Assets/Materials");
        var material = new Material(Shader.Find("Standard"));
        AssetDatabase.CreateAsset(material, MaterialPath);
        return material;
    }

    // How the interface scales: it is laid out for a 1080 by 2400 screen and scaled
    // to the phone's, so it looks the same on every size.
    private static PanelSettings PanelSettingsAsset()
    {
        var existing = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (existing != null)
        {
            return existing;
        }
        System.IO.Directory.CreateDirectory("Assets/UI");
        var settings = ScriptableObject.CreateInstance<PanelSettings>();
        settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        settings.referenceResolution = new Vector2Int(1080, 2400);
        settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        settings.match = 0.5f;
        AssetDatabase.CreateAsset(settings, PanelSettingsPath);
        return settings;
    }

    // The https address of the backend, for the release build only. It is an address and
    // not a secret. With none set the release build makes no network calls.
    private const string ReleaseAddressVariable = "GEOSTORY_RELEASE_SCENE_API_URL";

    // A normal build, the kind that would be released: it refuses plain HTTP and uses
    // only the https address in GEOSTORY_RELEASE_SCENE_API_URL, if there is one.
    public static void Build()
    {
        var address = (System.Environment.GetEnvironmentVariable(ReleaseAddressVariable) ?? "").Trim();
        // A wrong value stops the build, so a typo cannot quietly give a build with no server.
        if (address.Length > 0 && !IsHttpsAddress(address))
        {
            Debug.LogError("LakesideBuild: " + ReleaseAddressVariable + " must be an https address");
            EditorApplication.Exit(1);
            return;
        }
        BuildApk(BuildOptions.None, ApkPath, address);
    }

    // A development build for trying the scene client against the backend on a PC. It
    // is given its address when it is started, so it gets none here.
    public static void BuildDevelopment()
    {
        BuildApk(BuildOptions.Development, DevelopmentApkPath, "");
    }

    private static bool IsHttpsAddress(string text)
    {
        return System.Uri.TryCreate(text, System.UriKind.Absolute, out var uri) && uri.Scheme == System.Uri.UriSchemeHttps;
    }

    private static void BuildApk(BuildOptions options, string apkPath, string releaseAddress)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var camera = Camera.main;
        camera.gameObject.AddComponent<DragLook>();
        camera.gameObject.AddComponent<PhoneLook>();
        camera.gameObject.AddComponent<StepControls>();
        camera.gameObject.AddComponent<GpsOffset>();
        camera.gameObject.AddComponent<Speech>();
        camera.gameObject.AddComponent<ExploreController>();
        // GameUi needs a UIDocument, which RequireComponent adds. The settings asset
        // lives in the scene so the build keeps the shaders the interface needs.
        camera.gameObject.AddComponent<GameUi>();
        camera.gameObject.GetComponent<UIDocument>().panelSettings = PanelSettingsAsset();
        // The address goes into the scene for this build only and is cleared again after it.
        var releaseApi = camera.gameObject.AddComponent<ReleaseSceneApi>();
        releaseApi.BaseUrl = releaseAddress;
        var scenery = new GameObject("Scenery").AddComponent<SettingScene>();
        scenery.shapeMaterial = ShapeMaterial();

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.productName = "GeoStory AR";
        // The sensor turn assumes the phone is held upright, so the screen must not rotate.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.geostory.mobilear");
        // The scene API is the only thing the app talks to, so this is the only reason for the permission.
        PlayerSettings.Android.forceInternetPermission = true;
        // Plain HTTP to a PC on the local network is for development builds only.
        PlayerSettings.insecureHttpOption = InsecureHttpOption.DevelopmentOnly;
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, apkPath, BuildTarget.Android, options);
        // Keep the address out of the scene file that lives in the repository.
        releaseApi.BaseUrl = "";
        EditorSceneManager.SaveScene(scene, ScenePath);
        var succeeded = report.summary.result == BuildResult.Succeeded;
        Debug.Log(succeeded ? "LakesideBuild: succeeded" : "LakesideBuild: failed " + report.summary.result);
        EditorApplication.Exit(succeeded ? 0 : 1);
    }
}
