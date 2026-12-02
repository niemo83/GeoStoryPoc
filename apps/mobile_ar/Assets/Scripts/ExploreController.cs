using System;
using GeoStory.Core;
using GeoStory.Net;
using UnityEngine;

// "Explore here": asks the scene API for a scene for where you are. It takes the
// rounded position from GpsOffset, so a raw coordinate never gets this far, and
// lets ExploreSession keep the rules (one request at a time, a fixed message for
// every failure). GameUi shows the result.
public class ExploreController : MonoBehaviour
{
    private GpsOffset gps;
    private Speech speech;
    private SceneClient client;

    public ExploreSession Session { get; } = new ExploreSession();

    private void Start()
    {
        gps = GetComponent<GpsOffset>();
        speech = GetComponent<Speech>();
        client = new SceneClient(new UnityWebRequestTransport(), SceneApiConfig.BaseUrl());
    }

    public void Explore()
    {
        if (!Session.CanStart)
        {
            return;
        }
        if (gps == null || !gps.TryGetRoundedPosition(out var position))
        {
            Session.NoPosition();
            return;
        }
        Session.Begin();
        // A new Explore silences the last scene straight away.
        speech.Stop();
        var language = Application.systemLanguage == SystemLanguage.Finnish ? "fi" : "en";
        var timeOfDay = TimeOfDayLabel.For(DateTime.Now);
        StartCoroutine(client.Fetch(position, language, timeOfDay, result =>
        {
            Session.Finish(result);
            if (Session.State == ExploreState.Ready)
            {
                speech.Speak(Session.Scene.Text, language);
            }
        }));
    }
}
