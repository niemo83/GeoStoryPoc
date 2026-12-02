using System;
using GeoStory.Core;
using UnityEngine;

namespace GeoStory.Net
{
    // Where the scene API is. No address is built into the app. A development build
    // is given one when it is started (on Android, as the extra "sceneApiUrl" on the
    // launch intent), and the editor reads the SCENE_API_URL variable. A release
    // build gets none, so it makes no network calls until an address is chosen on
    // purpose.
    public static class SceneApiConfig
    {
        public static string BaseUrl()
        {
            var text = Read();
            // Plain http only in development builds, as a second guard next to Unity's own setting.
            return SceneApiUrl.TryNormalize(text, Debug.isDebugBuild, out var baseUrl) ? baseUrl : null;
        }

        private static string Read()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Debug.isDebugBuild)
            {
                return null;
            }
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
#else
            return Environment.GetEnvironmentVariable("SCENE_API_URL");
#endif
        }
    }
}
