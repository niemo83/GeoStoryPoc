using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;

// The project's AR settings, made from code so a build always has the same ones.
// - ARCore is "Optional": the app installs on phones without it, and the story view works there.
// - XR is not started at app start-up (ArController starts it once the user has allowed the camera).
// - The ARCore loader is on in development builds, which are the only ones with the AR view,
//   and off in the release build, so the release APK carries no camera permission or ARCore entries.
// - Cloud Anchors and the Geospatial API stay off: the AGENTS.md section 11 exception is for
//   them only "when a feature needs them", and none does yet.
public static class ArSetup
{
    private const string SettingsFolder = "Assets/XR";
    private const string LoaderType = "UnityEngine.XR.ARCore.ARCoreLoader";
    private const BuildTargetGroup Android = BuildTargetGroup.Android;

    public static void Configure(bool arEnabled)
    {
        var manager = AndroidManager();
        var general = AndroidGeneralSettings();
        general.InitManagerOnStart = false;

        var loader = manager.activeLoaders.FirstOrDefault(l => l != null && l.GetType().FullName == LoaderType);
        if (arEnabled && loader == null)
        {
            if (!XRPackageMetadataStore.AssignLoader(manager, LoaderType, Android))
            {
                Debug.LogError("ArSetup: could not assign the ARCore loader");
            }
        }
        else if (!arEnabled && loader != null)
        {
            manager.TryRemoveLoader(loader);
        }

        var arcore = ARCoreSettings.currentSettings;
        if (arcore == null)
        {
            Directory.CreateDirectory(SettingsFolder + "/Settings");
            arcore = ScriptableObject.CreateInstance<ARCoreSettings>();
            AssetDatabase.CreateAsset(arcore, SettingsFolder + "/Settings/ARCoreSettings.asset");
            ARCoreSettings.currentSettings = arcore;
        }
        arcore.requirement = ARCoreSettings.Requirement.Optional;
        arcore.depth = ARCoreSettings.Requirement.Optional;

        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(manager);
        AssetDatabase.SaveAssets();
    }

    private static XRGeneralSettings AndroidGeneralSettings()
    {
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
        if (perTarget == null)
        {
            Directory.CreateDirectory(SettingsFolder);
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(perTarget, SettingsFolder + "/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perTarget, true);
        }
        if (!perTarget.HasManagerSettingsForBuildTarget(Android))
        {
            perTarget.CreateDefaultManagerSettingsForBuildTarget(Android);
        }
        return perTarget.SettingsForBuildTarget(Android);
    }

    private static XRManagerSettings AndroidManager()
    {
        return AndroidGeneralSettings().Manager;
    }
}
