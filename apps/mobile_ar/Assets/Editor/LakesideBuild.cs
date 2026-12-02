using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Spike step 3: builds the lakeside scene and the Android APK. Run in batch mode
// with -executeMethod LakesideBuild.Build.
public static class LakesideBuild
{
    private const string ScenePath = "Assets/Scenes/Lakeside.unity";
    private const string ApkPath = "Builds/Android/GeoStoryAR.apk";
    private const string DevelopmentApkPath = "Builds/Android/GeoStoryAR-dev.apk";

    private const string MaterialPath = "Assets/Materials/Shape.mat";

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

    // A normal build, the kind that would be released: it refuses plain HTTP and is
    // given no backend address, so it makes no network calls.
    public static void Build()
    {
        BuildApk(BuildOptions.None, ApkPath);
    }

    // A development build for trying the scene client against the backend on a PC.
    public static void BuildDevelopment()
    {
        BuildApk(BuildOptions.Development, DevelopmentApkPath);
    }

    private static void BuildApk(BuildOptions options, string apkPath)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var camera = Camera.main;
        camera.gameObject.AddComponent<DragLook>();
        camera.gameObject.AddComponent<PhoneLook>();
        camera.gameObject.AddComponent<StepControls>();
        camera.gameObject.AddComponent<GpsOffset>();
        camera.gameObject.AddComponent<SceneProbe>();
        var lakeside = new GameObject("Lakeside").AddComponent<LakesideScene>();
        lakeside.shapeMaterial = ShapeMaterial();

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
        var succeeded = report.summary.result == BuildResult.Succeeded;
        Debug.Log(succeeded ? "LakesideBuild: succeeded" : "LakesideBuild: failed " + report.summary.result);
        EditorApplication.Exit(succeeded ? 0 : 1);
    }
}
