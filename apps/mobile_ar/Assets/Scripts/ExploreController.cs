using System;
using GeoStory.Core;
using GeoStory.Net;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    private bool hasServer;
    private float requestStarted;

    public ExploreSession Session { get; } = new ExploreSession();

    public WalkLoop Walk { get; } = new WalkLoop(new WalkSession());

    private void Start()
    {
        gps = GetComponent<GpsOffset>();
        speech = GetComponent<Speech>();
        scenery = FindAnyObjectByType<SettingScene>();
        var release = GetComponent<ReleaseSceneApi>();
        var baseUrl = SceneApiConfig.BaseUrl(release == null ? null : release.BaseUrl);
        hasServer = baseUrl != null;
        client = new SceneClient(new UnityWebRequestTransport(), baseUrl, () => Application.internetReachability == NetworkReachability.NotReachable);
    }

    // How long the running request has waited, or 0 when none is running.
    public double SecondsWaiting
    {
        get { return Session.State == ExploreState.Loading ? Time.unscaledTime - requestStarted : 0; }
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

    // The message for the walk-mode switch, or null. Set when walk mode is refused or
    // stops, and when the limit is reached; cleared when the walk goes on.
    public string WalkMessage { get; private set; }

    // The one line shown with the switch.
    public string WalkNote
    {
        get { return WalkMessages.Note(Walk.IsWalking, WalkMessage, Location); }
    }

    private LocationState Location
    {
        get { return gps == null ? LocationState.Starting : gps.Location; }
    }

    // The walk-mode switch.
    public void ToggleWalking()
    {
        if (Walk.IsWalking)
        {
            StopWalking(null, "switch");
            return;
        }
        if (gps != null && Location == LocationState.ServiceOff)
        {
            // GPS may have been turned back on since it failed.
            gps.Retry();
        }
        var refusal = WalkStart.Refusal(hasServer, Location);
        if (refusal != null)
        {
            WalkMessage = refusal;
            Debug.Log("walk_refused");
            return;
        }
        WalkMessage = null;
        Walk.Start();
        // The reading already there counts as the first update of the run.
        lastReading = -1;
        Debug.Log("walk_started");
    }

    // Development builds only: opens the AR view. Walk mode stops first, because it works
    // only in this view, and the AR view is a scene of its own.
    public void OpenAr()
    {
        if (!Debug.isDebugBuild)
        {
            return;
        }
        if (Walk.IsWalking)
        {
            StopWalking(null, "ar");
        }
        speech.Stop();
        Debug.Log("ar_opening");
        SceneManager.LoadScene(ArController.SceneName);
    }

    private void StopWalking(string message, string reason)
    {
        Walk.Stop();
        WalkMessage = message;
        Debug.Log("walk_stopped reason=" + reason);
    }

    private void Update()
    {
        if (!Walk.IsWalking)
        {
            return;
        }
        var stopReason = WalkStart.StopReason(Location);
        if (stopReason != null)
        {
            StopWalking(stopReason, "location");
            return;
        }
        if (gps == null || gps.ReadingCount == lastReading)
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
        if (paused && Walk.IsWalking)
        {
            StopWalking(WalkMessages.Background, "background");
        }
    }

    private void Apply(WalkMove move)
    {
        switch (move.Action)
        {
            case WalkAction.FetchNew:
                Debug.Log("walk_new_square");
                WalkMessage = null;
                RequestScene(move.Position, true);
                break;
            case WalkAction.ShowVisited:
                Debug.Log("walk_visited_square");
                WalkMessage = null;
                speech.Stop();
                Session.ShowRemembered(move.Scene);
                Present(move.Scene, move.Square, Language());
                break;
            case WalkAction.LimitReached:
                Debug.Log("walk_limit_reached");
                WalkMessage = WalkMessages.LimitReached(WalkSession.DefaultMaxAutomaticRequests);
                break;
        }
    }

    private void RequestScene(RoundedPosition position, bool automatic)
    {
        Session.Begin();
        requestStarted = Time.unscaledTime;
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
