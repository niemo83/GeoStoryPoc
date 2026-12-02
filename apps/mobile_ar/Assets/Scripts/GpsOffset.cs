using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// Spike step 6: the phone's GPS moves the viewer inside the square.
// The first reading becomes the middle of the square. From then on only the
// offset from it, in metres, goes to StepControls. The first reading is kept in
// memory for that and nowhere else: it is never stored, logged, shown or sent.
// The only thing shown is the accuracy, which is a distance and not a place.
public class GpsOffset : MonoBehaviour
{
    private const float MetersPerDegreeLatitude = 111320f;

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

        var north = (float)(data.latitude - originLatitude) * MetersPerDegreeLatitude;
        var east = (float)(data.longitude - originLongitude) * MetersPerDegreeLatitude
            * Mathf.Cos((float)originLatitude * Mathf.Deg2Rad);
        if (steps != null)
        {
            steps.SetGpsOffset(new Vector2(east, north));
        }
    }
}
