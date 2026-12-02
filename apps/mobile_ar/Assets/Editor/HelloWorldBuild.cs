using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Spike step 1: builds one scene with a cube into Builds/Android/. Run in batch
// mode with -executeMethod HelloWorldBuild.Build.
public static class HelloWorldBuild
{
    private const string ScenePath = "Assets/Scenes/HelloWorld.unity";
    private const string ApkPath = "Builds/Android/GeoStoryAR.apk";

    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Hello cube";
        cube.transform.position = new Vector3(0f, 0f, 5f);

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.productName = "GeoStory AR";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.geostory.mobilear");
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, ApkPath, BuildTarget.Android, BuildOptions.None);
        var succeeded = report.summary.result == BuildResult.Succeeded;
        Debug.Log(succeeded ? "HelloWorldBuild: succeeded" : "HelloWorldBuild: failed " + report.summary.result);
        EditorApplication.Exit(succeeded ? 0 : 1);
    }
}
