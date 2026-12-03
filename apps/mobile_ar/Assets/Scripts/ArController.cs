using System.Collections.Generic;
using GeoStory.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// The AR view, in its own scene (Ar). It shows the camera picture on the screen and nothing
// else: the picture is never recorded, saved, sent or logged, and nothing from the camera
// reaches the scene API. ArViewSession keeps the rules, this class does what they say. The
// AR parts below stay switched off until the user has read the explanation and allowed the
// camera, and are switched off again when the view stops or the app goes to the background.
// The log gets event names only.
public class ArController : MonoBehaviour
{
    public const string SceneName = "Ar";
    public const string MainSceneName = "Lakeside";

    // Set when the scene is built.
    public ARSession arSession;
    public ARPlaneManager planes;
    public ARRaycastManager raycasts;
    public Material objectMaterial;
    // Everything that works the camera or the tracking, switched on and off with the view.
    public Behaviour[] arParts;

    private const float ObjectSize = 0.2f;

    private readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    private GameObject placed;
    private ArUi ui;
    private int cameraAnswer; // 0 none yet, 1 granted, 2 refused
    private float frameSeconds = 1f / 60f;

    public ArViewSession Session { get; } = new ArViewSession();

    public int PlaneCount { get; private set; }

    public float FramesPerSecond
    {
        get { return 1f / Mathf.Max(frameSeconds, 0.0001f); }
    }

    private void Start()
    {
        ui = GetComponent<ArUi>();
        // The story view's sensors and GPS keep running across a scene change. The AR view
        // does not use them, and ARCore reads the same motion sensors, so they are switched
        // off here. The story view starts them again when it is loaded.
        Input.gyro.enabled = false;
        Input.compass.enabled = false;
        Input.location.Stop();
        SetArParts(false);
        Debug.Log("ar_opened");
    }

    // The "Continue" button: Android's camera dialog comes next.
    public void Continue()
    {
        if (Session.Stage != ArStage.Explaining)
        {
            return;
        }
        Session.Continue();
        AskForCamera();
    }

    // The button after a stop: back through the camera step, so a permission that was
    // allowed in the meantime is noticed.
    public void TryAgain()
    {
        if (!Session.CanRestart)
        {
            return;
        }
        Session.Restart();
        AskForCamera();
    }

    public void Clear()
    {
        Session.Clear();
        DestroyObject();
        Debug.Log("ar_cleared");
    }

    public void Leave()
    {
        Debug.Log("ar_closed");
        SceneManager.LoadScene(MainSceneName);
    }

    private void AskForCamera()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            cameraAnswer = 1;
            return;
        }
        var callbacks = new PermissionCallbacks();
        callbacks.PermissionGranted += _ => cameraAnswer = 1;
        callbacks.PermissionDenied += _ => cameraAnswer = 2;
        callbacks.PermissionDeniedAndDontAskAgain += _ => cameraAnswer = 2;
        Permission.RequestUserPermission(Permission.Camera, callbacks);
#else
        // The editor has no camera to ask for.
        cameraAnswer = 2;
#endif
    }

    private void Update()
    {
        frameSeconds = Mathf.Lerp(frameSeconds, Time.unscaledDeltaTime, 0.05f);
        if (cameraAnswer != 0 && Session.Stage == ArStage.AskingCamera)
        {
            var granted = cameraAnswer == 1;
            cameraAnswer = 0;
            Session.CameraAnswered(granted);
            Debug.Log(granted ? "ar_camera_granted" : "ar_camera_refused");
            if (granted && !SetArParts(true))
            {
                Debug.Log("ar_unsupported");
                Session.SessionUnsupported();
            }
        }
        if (!Session.CameraOn)
        {
            return;
        }
        WatchSession();
        HandleTap();
    }

    private void WatchSession()
    {
        if (ARSession.state == ARSessionState.Unsupported)
        {
            Debug.Log("ar_unsupported");
            Stop();
            Session.SessionUnsupported();
            return;
        }
        if (!arSession.enabled)
        {
            // AR Foundation switches the session off when it could not start.
            Debug.Log("ar_start_failed");
            Stop();
            Session.SessionFailed();
            return;
        }
        if (ARSession.state == ARSessionState.SessionInitializing || ARSession.state == ARSessionState.SessionTracking)
        {
            Session.Tracking();
        }
        PlaneCount = planes.trackables.count;
        if (PlaneCount > 0)
        {
            Session.SurfaceFound();
        }
        ShowOnlyAimedPlane();
    }

    // ARCore keeps several planes that overlap, and more after it loses tracking. Drawn together
    // they pile up, so only the plane under the middle of the screen is drawn.
    private void ShowOnlyAimedPlane()
    {
        var aimed = TrackableId.invalidId;
        var middle = new Vector2(Screen.width / 2f, Screen.height / 2f);
        if (raycasts.Raycast(middle, hits, TrackableType.PlaneWithinPolygon))
        {
            aimed = hits[0].trackableId;
        }
        foreach (var plane in planes.trackables)
        {
            var drawing = plane.GetComponent<ARPlaneMeshVisualizer>();
            if (drawing != null && plane.subsumedBy == null)
            {
                drawing.enabled = plane.trackableId == aimed;
            }
        }
    }

    private void HandleTap()
    {
        if (Session.Stage != ArStage.Ready || Input.touchCount != 1)
        {
            return;
        }
        var touch = Input.GetTouch(0);
        if (touch.phase != TouchPhase.Began || (ui != null && ui.IsOverButton(touch.position)))
        {
            return;
        }
        if (raycasts.Raycast(touch.position, hits, TrackableType.PlaneWithinPolygon) && Session.Place())
        {
            Place(hits[0].pose);
        }
    }

    // A plain cube resting on the surface that was tapped. Only its position is used, and
    // only while the view is open.
    private void Place(Pose pose)
    {
        if (placed == null)
        {
            placed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(placed.GetComponent<Collider>());
            placed.transform.localScale = Vector3.one * ObjectSize;
            placed.GetComponent<Renderer>().sharedMaterial = objectMaterial;
        }
        placed.transform.SetPositionAndRotation(pose.position + pose.up * (ObjectSize / 2f), pose.rotation);
        Debug.Log("ar_object_placed");
    }

    private void DestroyObject()
    {
        if (placed != null)
        {
            Destroy(placed);
            placed = null;
        }
    }

    // The camera goes off the moment the app is not in the foreground.
    private void OnApplicationPause(bool paused)
    {
        if (paused && Session.CameraOn)
        {
            Debug.Log("ar_paused");
            Stop();
            Session.Pause();
        }
    }

    // Leaving the view shuts the XR system down, whatever state the scene objects are in.
    private void OnDestroy()
    {
        StopXr();
    }

    private void Stop()
    {
        SetArParts(false);
        DestroyObject();
        PlaneCount = 0;
    }

    // The XR system is started here and not at app start-up, so the camera cannot come on
    // before the user has allowed it. The session goes first when switching on, and last when
    // switching off. Returns false when this phone or build has no AR to start.
    private bool SetArParts(bool on)
    {
        if (arSession == null)
        {
            return false;
        }
        if (on)
        {
            if (!StartXr())
            {
                return false;
            }
            arSession.enabled = true;
        }
        foreach (var part in arParts)
        {
            if (part != null)
            {
                part.enabled = on;
            }
        }
        if (!on)
        {
            arSession.enabled = false;
            StopXr();
        }
        return true;
    }

    private static bool StartXr()
    {
        var general = XRGeneralSettings.Instance;
        if (general == null || general.Manager == null)
        {
            return false;
        }
        if (!general.Manager.isInitializationComplete)
        {
            general.Manager.InitializeLoaderSync();
        }
        return general.Manager.activeLoader != null;
    }

    private static void StopXr()
    {
        var general = XRGeneralSettings.Instance;
        if (general != null && general.Manager != null && general.Manager.isInitializationComplete)
        {
            general.Manager.DeinitializeLoader();
        }
    }
}
