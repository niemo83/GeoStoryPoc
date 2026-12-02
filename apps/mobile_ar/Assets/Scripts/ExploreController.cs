using System;
using GeoStory.Core;
using GeoStory.Net;
using UnityEngine;

// Asks the scene API for scenes: when you press "Explore here", and, while walk mode is
// on, once for each new square you walk into. Both use the one request path below, so
// only one request runs at a time. The position comes from GpsOffset already rounded,
// so a raw coordinate never gets this far. ExploreSession keeps the request rules
// (a fixed message for every failure), WalkLoop decides what each position update
// means, and GameUi shows the result.
//
// Walk mode works only while the app is open: it stops when the app goes to the
// background. Squares and positions are held in memory only and never logged; the log
// gets event names alone.
public class ExploreController : MonoBehaviour
{
    private GpsOffset gps;
    private Speech speech;
    private SettingScene scenery;
    private SceneClient client;
    private int lastReading = -1;

    public ExploreSession Session { get; } = new ExploreSession();

    public WalkLoop Walk { get; } = new WalkLoop(new WalkSession());

    private void Start()
    {
        gps = GetComponent<GpsOffset>();
        speech = GetComponent<Speech>();
        scenery = FindAnyObjectByType<SettingScene>();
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
        RequestScene(position, false);
    }

    public void SetWalking(bool on)
    {
        if (on == Walk.IsWalking)
        {
            return;
        }
        if (on)
        {
            Walk.Start();
            // The reading already there counts as the first update of the run.
            lastReading = -1;
            Debug.Log("walk_started");
        }
        else
        {
            Walk.Stop();
            Debug.Log("walk_stopped");
        }
    }

    private void Update()
    {
        if (!Walk.IsWalking || gps == null || gps.ReadingCount == lastReading)
        {
            return;
        }
        if (!gps.TryGetRoundedPosition(out var position))
        {
            return;
        }
        lastReading = gps.ReadingCount;
        Apply(Walk.OnPosition(position, !Session.CanStart, Time.unscaledTime));
    }

    // Walk mode only runs in the foreground.
    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SetWalking(false);
        }
    }

    private void Apply(WalkMove move)
    {
        switch (move.Action)
        {
            case WalkAction.FetchNew:
                Debug.Log("walk_new_square");
                RequestScene(move.Position, true);
                break;
            case WalkAction.ShowVisited:
                Debug.Log("walk_visited_square");
                speech.Stop();
                Session.ShowRemembered(move.Scene);
                Present(move.Scene, move.Square, Language());
                break;
            case WalkAction.LimitReached:
                Debug.Log("walk_limit_reached");
                break;
        }
    }

    private void RequestScene(RoundedPosition position, bool automatic)
    {
        Session.Begin();
        // A new request silences the last scene straight away.
        speech.Stop();
        var language = Language();
        var timeOfDay = TimeOfDayLabel.For(DateTime.Now);
        var square = SquareId.From(position);
        StartCoroutine(client.Fetch(position, language, timeOfDay, result =>
        {
            Session.Finish(result);
            var succeeded = Session.State == ExploreState.Ready;
            if (succeeded)
            {
                Walk.Session.Record(square, Session.Scene, automatic);
                Present(Session.Scene, square, language);
            }
            Apply(Walk.RequestDone(succeeded, automatic, Time.unscaledTime));
        }));
    }

    // The arrangement of the scenery comes from the square, as in Flutter, so the same
    // square always looks the same.
    private void Present(StoryScene scene, SquareId square, string language)
    {
        scenery.Show(scene.Setting, SquareSeed.For(square));
        speech.Speak(scene.Text, language);
    }

    private static string Language()
    {
        return Application.systemLanguage == SystemLanguage.Finnish ? "fi" : "en";
    }
}
