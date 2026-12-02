using System;
using GeoStory.Core;
using GeoStory.Net;
using UnityEngine;

// Development builds only: one button that fetches a scene for where you are, so
// the scene client can be tried on the phone. The real "Explore here" flow replaces
// it in the next step. It shows the title and text, or the fixed failure message.
public class SceneProbe : MonoBehaviour
{
    private GpsOffset gps;
    private SceneClient client;
    private bool loading;
    private string result = "";
    private GUIStyle buttonStyle;
    private GUIStyle labelStyle;

    private void Start()
    {
        if (!Debug.isDebugBuild)
        {
            enabled = false;
            return;
        }
        gps = GetComponent<GpsOffset>();
        client = new SceneClient(new UnityWebRequestTransport(), SceneApiConfig.BaseUrl());
    }

    private void Fetch()
    {
        if (gps == null || !gps.TryGetRoundedPosition(out var position))
        {
            result = "No position yet. Wait for the GPS.";
            return;
        }
        loading = true;
        result = "Fetching...";
        var timeOfDay = TimeOfDayLabel.For(DateTime.Now);
        StartCoroutine(client.Fetch(position, "en", timeOfDay, Show));
    }

    private void Show(SceneResult scene)
    {
        loading = false;
        result = scene.IsSuccess
            ? scene.Scene.Title + "\n" + scene.Scene.Text + "\n(" + scene.Scene.Mood + ", " + scene.Scene.Setting + ")"
            : SceneMessages.For(scene.Failure);
    }

    private void OnGUI()
    {
        if (buttonStyle == null)
        {
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = Screen.height / 62 };
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 62, wordWrap = true };
            labelStyle.normal.textColor = Color.white;
        }
        var width = Screen.width * 0.92f;
        var left = Screen.width * 0.04f;
        GUI.enabled = !loading;
        if (GUI.Button(new Rect(left, Screen.height * 0.26f, Screen.width * 0.5f, Screen.height * 0.05f), "Fetch scene (test)", buttonStyle))
        {
            Fetch();
        }
        GUI.enabled = true;
        GUI.Label(new Rect(left, Screen.height * 0.32f, width, Screen.height * 0.3f), result, labelStyle);
    }
}
