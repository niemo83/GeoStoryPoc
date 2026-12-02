using UnityEngine;

// Spike step 4: the camera follows the way the phone is held and turned.
// The gyroscope gives a fast, smooth turn but starts facing an arbitrary
// direction. The compass (magnetic field) tells which way north is, so the view
// is turned until north is +Z, like in the scene. Without a gyroscope (the
// editor) the DragLook script stays in charge. Magnetic north is used, as in the
// Flutter app, so the local declination is not corrected.
public class PhoneLook : MonoBehaviour
{
    // A longer time hides compass jitter, a shorter one reacts to drift sooner.
    private const float NorthSmoothingSeconds = 1f;

    // While the phone turns faster than this (radians per second) the compass is
    // ignored, because it lags behind the gyroscope and would shake the view.
    private const float MaxTurnRateForCompass = 0.3f;

    private bool useSensors;
    private bool hasNorth;
    private float smoothedFrameSeconds = 1f / 60f;
    // Magnetic north in the gyroscope's own world, flat on the ground, length 1.
    private Vector3 north;
    private float headingDegrees;
    private GUIStyle labelStyle;

    private void Start()
    {
        // The view is the whole app, so the screen stays on while it is open.
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        // Android runs Unity at 30 frames per second unless told otherwise.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);

        useSensors = SystemInfo.supportsGyroscope;
        if (!useSensors)
        {
            return;
        }
        Input.gyro.enabled = true;
        Input.gyro.updateInterval = 1f / 120f;
        Input.compass.enabled = true;
        var drag = GetComponent<DragLook>();
        if (drag != null)
        {
            drag.enabled = false;
        }
    }

    private void Update()
    {
        if (!useSensors)
        {
            return;
        }

        var attitude = Input.gyro.attitude;
        // Unity's documented conversion from the gyroscope to a camera turn, for a phone held in portrait.
        var device = Quaternion.Euler(90f, 0f, 0f) * new Quaternion(attitude.x, attitude.y, -attitude.z, -attitude.w);

        smoothedFrameSeconds = Mathf.Lerp(smoothedFrameSeconds, Time.unscaledDeltaTime, 0.05f);

        var field = Input.compass.rawVector;
        var turningFast = hasNorth && Input.gyro.rotationRateUnbiased.magnitude > MaxTurnRateForCompass;
        if (field.sqrMagnitude > 0.01f && !turningFast)
        {
            // The sensor axes point out of the screen, a camera looks into it.
            var world = device * new Vector3(field.x, field.y, -field.z);
            var flat = new Vector3(world.x, 0f, world.z);
            if (flat.sqrMagnitude > 1e-6f)
            {
                flat.Normalize();
                if (!hasNorth)
                {
                    north = flat;
                    hasNorth = true;
                }
                else
                {
                    var step = 1f - Mathf.Exp(-Time.deltaTime / NorthSmoothingSeconds);
                    north = Vector3.Slerp(north, flat, step);
                }
            }
        }

        var yawFix = hasNorth ? -Mathf.Atan2(north.x, north.z) * Mathf.Rad2Deg : 0f;
        var rotation = Quaternion.Euler(0f, yawFix, 0f) * device;
        transform.rotation = rotation;
        headingDegrees = rotation.eulerAngles.y;
    }

    // A small readout of the direction, for checking against a compass app.
    // It shows the heading only, never a position.
    private void OnGUI()
    {
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 60 };
            labelStyle.normal.textColor = Color.white;
        }
        var text = useSensors
            ? string.Format("Heading {0:0}°\nPhone compass {1:0}°\nGyroscope + compass\n{2:0} frames/s",
                headingDegrees, Input.compass.magneticHeading, 1f / smoothedFrameSeconds)
            : "Drag to turn (no gyroscope)";
        GUI.Label(new Rect(Screen.width * 0.04f, Screen.height * 0.08f, Screen.width, Screen.height * 0.15f), text, labelStyle);
    }
}
