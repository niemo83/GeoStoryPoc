using GeoStory.Core;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// The phone's GPS moves the viewer inside the square.
// The first reading becomes the middle of the square. From then on only the
// offset from it, in metres, goes to StepControls. The first reading is kept in
// memory for that and nowhere else: it is never stored, logged, shown or sent.
// The only thing shown is the accuracy, which is a distance and not a place.
public class GpsOffset : MonoBehaviour
{
    private enum State { NeedPermission, WaitingForPermission, StartingService, WaitingForService, Running, Paused, Denied, Unavailable }

    private State state = State.NeedPermission;
    private bool hasOrigin;
    private double originLatitude;
    private double originLongitude;
    private double lastTimestamp;
    private float accuracyMeters;
    private StepControls steps;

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

    private void Start()
    {
        steps = GetComponent<StepControls>();
    }

    // Where you are now, already rounded. This is the only way the position leaves
    // this class, and only in rounded form, so it is safe to send to the scene API.
    public bool TryGetRoundedPosition(out RoundedPosition position)
    {
        position = null;
        if (state != State.Running || !hasOrigin)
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

        if (!hasOrigin)
        {
            originLatitude = data.latitude;
            originLongitude = data.longitude;
            hasOrigin = true;
        }

        if (steps != null)
        {
            steps.SetGpsOffset(SquareMotion.FromOrigin(originLatitude, originLongitude, data.latitude, data.longitude));
        }
    }
}
