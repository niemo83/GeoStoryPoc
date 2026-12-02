using GeoStory.Core;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// The phone's GPS moves the viewer inside the square.
// Each reading becomes an offset in metres from the centre of the square it is in,
// the same square the scene API picks the scene for, and only that offset goes to
// StepControls. No reading is kept: raw coordinates are never stored, logged,
// shown or sent, and the only way a position leaves this class is rounded.
// The only thing shown is the accuracy, which is a distance and not a place.
public class GpsOffset : MonoBehaviour
{
    private enum State { NeedPermission, WaitingForPermission, StartingService, WaitingForService, Running, Paused, Denied, Unavailable }

    private State state = State.NeedPermission;
    private bool hasReading;
    private double lastTimestamp;
    private float accuracyMeters;
    private StepControls steps;
    // The square of the last reading, only to tell when a reading crosses into another.
    private SquareId? lastSquare;

    // What the readout shows about the GPS. Never a position.
    public string StatusText
    {
        get
        {
            switch (state)
            {
                case State.Running:
                    return string.Format("GPS accuracy {0:0} m", accuracyMeters);
                case State.Denied:
                    return "GPS: location permission refused";
                case State.Unavailable:
                    return "GPS: not available";
                case State.Paused:
                    return "GPS: paused";
                default:
                    return "GPS: starting";
            }
        }
    }

    // How the location is doing, with nothing about where you are.
    public LocationState Location
    {
        get
        {
            switch (state)
            {
                case State.Running:
                    return LocationState.Ready;
                case State.Denied:
                    return LocationState.PermissionRefused;
                case State.Unavailable:
                    return LocationState.ServiceOff;
                default:
                    return LocationState.Starting;
            }
        }
    }

    // Tries the location service again after it was off or failed, for example once
    // the owner has turned GPS back on. It uses the permission already granted.
    public void Retry()
    {
        if (state != State.Unavailable)
        {
            return;
        }
        Input.location.Stop();
        state = State.StartingService;
    }

    private void Start()
    {
        steps = GetComponent<StepControls>();
    }

    // Counts the readings so far. It tells a caller that a new reading has come, and
    // holds nothing about where it was.
    public int ReadingCount { get; private set; }

    // Where you are now, already rounded. This is the only way the position leaves
    // this class, and only in rounded form, so it is safe to send to the scene API.
    public bool TryGetRoundedPosition(out RoundedPosition position)
    {
        position = null;
        if (state != State.Running || !hasReading)
        {
            return false;
        }
        var data = Input.location.lastData;
        return RoundedPosition.TryCreate(data.latitude, data.longitude, out position);
    }

    // The position is read only while the app is open: the location service stops
    // when the app goes to the background and starts again when it comes back.
    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            if (state == State.Running || state == State.WaitingForService)
            {
                Input.location.Stop();
                // The last reading goes stale while paused, so a fresh one is needed.
                hasReading = false;
                lastSquare = null;
                state = State.Paused;
            }
        }
        else if (state == State.Paused)
        {
            state = State.StartingService;
        }
    }

    private void Update()
    {
        switch (state)
        {
            case State.NeedPermission:
                RequestPermission();
                break;
            case State.StartingService:
                StartService();
                break;
            case State.WaitingForService:
                WaitForService();
                break;
            case State.Running:
                ReadLocation();
                break;
        }
    }

    private void RequestPermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            state = State.StartingService;
            return;
        }
        state = State.WaitingForPermission;
        var callbacks = new PermissionCallbacks();
        callbacks.PermissionGranted += _ => state = State.StartingService;
        callbacks.PermissionDenied += _ => state = State.Denied;
        callbacks.PermissionDeniedAndDontAskAgain += _ => state = State.Denied;
        Permission.RequestUserPermission(Permission.FineLocation, callbacks);
#else
        state = State.StartingService;
#endif
    }

    private void StartService()
    {
        if (!Input.location.isEnabledByUser)
        {
            state = State.Unavailable;
            return;
        }
        Input.location.Start(5f, 1f);
        state = State.WaitingForService;
    }

    private void WaitForService()
    {
        switch (Input.location.status)
        {
            case LocationServiceStatus.Running:
                state = State.Running;
                break;
            case LocationServiceStatus.Failed:
                state = State.Unavailable;
                break;
        }
    }

    private void ReadLocation()
    {
        if (Input.location.status != LocationServiceStatus.Running)
        {
            state = State.Unavailable;
            return;
        }
        var data = Input.location.lastData;
        if (data.timestamp == lastTimestamp)
        {
            return;
        }
        lastTimestamp = data.timestamp;
        accuracyMeters = data.horizontalAccuracy;

        hasReading = true;
        ReadingCount++;

        var newSquare = true;
        if (RoundedPosition.TryCreate(data.latitude, data.longitude, out var rounded))
        {
            var square = SquareId.From(rounded);
            newSquare = !lastSquare.HasValue || lastSquare.Value != square;
            lastSquare = square;
        }

        if (steps != null)
        {
            steps.SetGpsOffset(SquareMotion.FromSquareCentre(data.latitude, data.longitude), newSquare);
        }
    }
}
