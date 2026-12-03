using System;
using GeoStory.Core;
using UnityEngine;

namespace GeoStory.Net
{
    // Where the scene API is. No address is built into the app. A development build
    // is given one when it is started (on Android, as the extra "sceneApiUrl" on the
    // launch intent) and remembers it, so it still has one after the app is closed and
    // opened again, for example during a walk away from the PC. The editor reads the
    // SCENE_API_URL variable. A release build ignores all of that and remembers nothing:
    // it uses only the https address it was given when it was built (releaseAddress), and
    // with none it makes no network calls until an address is chosen on purpose.
    public static class SceneApiConfig
    {
        private const string RememberedKey = "sceneApiUrl";

        public static string BaseUrl(string releaseAddress)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Debug.isDebugBuild)
            {
                return SceneApiUrl.ForRelease(releaseAddress);
            }
            // Plain http only in development builds, as a second guard next to Unity's own setting.
            var baseUrl = SceneApiUrl.Choose(ReadLaunchExtra(), PlayerPrefs.GetString(RememberedKey, null), true, out var toRemember);
            if (toRemember == null)
            {
                PlayerPrefs.DeleteKey(RememberedKey);
            }
            else
            {
                PlayerPrefs.SetString(RememberedKey, toRemember);
            }
            PlayerPrefs.Save();
            return baseUrl;
#else
            var text = Environment.GetEnvironmentVariable("SCENE_API_URL");
            return SceneApiUrl.TryNormalize(text, Debug.isDebugBuild, out var editorUrl) ? editorUrl : null;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static string ReadLaunchExtra()
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
                {
                    return intent.Call<string>("getStringExtra", "sceneApiUrl");
                }
            }
            catch (AndroidJavaException)
            {
                return null;
            }
        }
#endif
    }
}
