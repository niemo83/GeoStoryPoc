using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Builds the lakeside scene and the Android APK. Run in batch mode
// with -executeMethod LakesideBuild.Build.
public static class LakesideBuild
{
    private const string ScenePath = "Assets/Scenes/Lakeside.unity";
    private const string ApkPath = "Builds/Android/GeoStoryAR.apk";
    private const string DevelopmentApkPath = "Builds/Android/GeoStoryAR-dev.apk";

    private const string MaterialPath = "Assets/Materials/Shape.mat";
    private const string PanelSettingsPath = "Assets/UI/PanelSettings.asset";
    private const string ArScenePath = "Assets/Scenes/Ar.unity";
    private const string PlaneMaterialPath = "Assets/Materials/ArPlane.mat";
    private const string PlanePrefabPath = "Assets/Prefabs/ArPlane.prefab";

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

    // The plane that shows where the phone has found a surface: a faint blue sheet.
    private static GameObject PlanePrefab()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(PlaneMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Sprites/Default"));
            material.color = new Color(0.2f, 0.7f, 1f, 0.35f);
            AssetDatabase.CreateAsset(material, PlaneMaterialPath);
        }
        System.IO.Directory.CreateDirectory("Assets/Prefabs");
        var plane = new GameObject("AR Plane");
        plane.AddComponent<MeshFilter>();
        plane.AddComponent<MeshRenderer>().sharedMaterial = material;
        plane.AddComponent<ARPlane>();
        plane.AddComponent<ARPlaneMeshVisualizer>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(plane, PlanePrefabPath);
        Object.DestroyImmediate(plane);
        return prefab;
    }

    // The AR view, in its own scene. Every part that works the camera or the tracking is saved
    // switched off: ArController switches them on only after the user has allowed the camera.
    private static void BuildArScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var light = new GameObject("Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var sessionObject = new GameObject("AR Session");
        var session = sessionObject.AddComponent<ARSession>();
        var input = sessionObject.AddComponent<ARInputManager>();

        var originObject = new GameObject("XR Origin");
        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(originObject.transform, false);
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(offset.transform, false);
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 30f;
        cameraObject.AddComponent<AudioListener>();
        var origin = originObject.AddComponent<XROrigin>();
        origin.Origin = originObject;
        origin.CameraFloorOffsetObject = offset;
        origin.Camera = camera;

        // Moves the camera with the phone. AR Foundation's own driver is marked obsolete in
        // 6.7 in favour of the Input System one, which would need the new input handling.
#pragma warning disable CS0618
        var poseDriver = cameraObject.AddComponent<ARPoseDriver>();
#pragma warning restore CS0618
        var cameraManager = cameraObject.AddComponent<ARCameraManager>();
        var background = cameraObject.AddComponent<ARCameraBackground>();
        var planes = originObject.AddComponent<ARPlaneManager>();
        planes.planePrefab = PlanePrefab();
        planes.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
        var raycasts = originObject.AddComponent<ARRaycastManager>();

        var viewObject = new GameObject("AR View");
        viewObject.AddComponent<ArUi>();
        viewObject.GetComponent<UIDocument>().panelSettings = PanelSettingsAsset();
        var controller = viewObject.AddComponent<ArController>();
        controller.arSession = session;
        controller.planes = planes;
        controller.raycasts = raycasts;
        controller.objectMaterial = ShapeMaterial();
        controller.arParts = new Behaviour[] { input, cameraManager, background, poseDriver, planes, raycasts };

        session.enabled = false;
        foreach (var part in controller.arParts)
        {
            part.enabled = false;
        }
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ArScenePath);
    }

    private static void BuildApk(BuildOptions options, string apkPath, string releaseAddress)
    {
        // The AR view is in development builds only. The release build has no AR scene, no
        // ARCore loader, and so no camera permission.
        var withAr = (options & BuildOptions.Development) != 0;
        ArSetup.Configure(withAr);
        if (withAr)
        {
            BuildArScene();
        }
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
        EditorBuildSettings.scenes = withAr
            ? new[] { new EditorBuildSettingsScene(ScenePath, true), new EditorBuildSettingsScene(ArScenePath, true) }
            : new[] { new EditorBuildSettingsScene(ScenePath, true) };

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
        // The project keeps the development setting, as it does for the address above.
        ArSetup.Configure(true);
        var succeeded = report.summary.result == BuildResult.Succeeded;
        Debug.Log(succeeded ? "LakesideBuild: succeeded" : "LakesideBuild: failed " + report.summary.result);
        EditorApplication.Exit(succeeded ? 0 : 1);
    }
}
