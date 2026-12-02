using UnityEngine;

// Spike step 5: four buttons step the viewer 10 m north, east, south or west, and
// the camera glides there. The viewer cannot go further than 30 m from the middle
// of the square. Indoors the phone's GPS is too coarse to walk with, so the
// buttons stand in for walking. The offset lives in memory only.
public class StepControls : MonoBehaviour
{
    private const float StepMeters = 10f;
    private const float LimitMeters = 30f;
    private const float GlideSeconds = 0.5f;

    // Each GPS reading pulls the target this far towards the reading, so a
    // jumpy reading does not throw the view around.
    private const float GpsSmoothing = 0.35f;

    // Metres east (x) and north (y) of the middle of the square.
    private Vector2 target;
    private Vector2 current;
    private Vector2 glideVelocity;
    private GUIStyle buttonStyle;
    private GUIStyle labelStyle;

    // The GPS moves the viewer until a step button is pressed. "Use GPS" hands
    // control back to it.
    private bool usingGps = true;
    private bool hasGps;
    private Vector2 latestGps;
    private GpsOffset gps;

    private void Start()
    {
        gps = GetComponent<GpsOffset>();
    }

    public void SetGpsOffset(Vector2 metres)
    {
        latestGps = LimitToSquare(metres);
        hasGps = true;
        if (usingGps)
        {
            target = Vector2.Lerp(target, latestGps, GpsSmoothing);
        }
    }

    private static Vector2 LimitToSquare(Vector2 metres)
    {
        return metres.magnitude > LimitMeters ? metres.normalized * LimitMeters : metres;
    }

    private void Update()
    {
        current = Vector2.SmoothDamp(current, target, ref glideVelocity, GlideSeconds);
        var position = transform.position;
        position.x = current.x;
        position.z = current.y;
        transform.position = position;
    }

    private void Step(Vector2 direction)
    {
        usingGps = false;
        target = LimitToSquare(target + direction * StepMeters);
    }

    private void UseGps()
    {
        usingGps = true;
        if (hasGps)
        {
            target = latestGps;
        }
    }

    private void OnGUI()
    {
        if (buttonStyle == null)
        {
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = Screen.height / 62 };
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Screen.height / 60,
                alignment = TextAnchor.MiddleCenter,
            };
            labelStyle.normal.textColor = Color.white;
        }

        // A cross of four buttons at the bottom of the screen.
        var size = Screen.width * 0.24f;
        var gap = size * 0.1f;
        var centreX = Screen.width * 0.5f;
        var bottom = Screen.height * 0.97f;
        var top = bottom - (3f * size * 0.9f + 2f * gap);

        var source = usingGps ? "Moving with GPS" : "Moving with the step buttons";
        var gpsStatus = gps != null ? gps.StatusText : "GPS: off";
        GUI.Label(new Rect(0f, top - size * 0.75f, Screen.width, size * 0.7f),
            string.Format("{0:0} m east, {1:0} m north of the middle\n{2}\n{3}", target.x, target.y, source, gpsStatus),
            labelStyle);

        if (GUI.Button(new Rect(centreX - size * 0.5f, top, size, size * 0.9f), "North 10 m", buttonStyle))
        {
            Step(Vector2.up);
        }
        if (GUI.Button(new Rect(centreX - size * 1.5f - gap, top + size * 0.9f + gap, size, size * 0.9f), "West 10 m", buttonStyle))
        {
            Step(Vector2.left);
        }
        if (GUI.Button(new Rect(centreX + size * 0.5f + gap, top + size * 0.9f + gap, size, size * 0.9f), "East 10 m", buttonStyle))
        {
            Step(Vector2.right);
        }
        if (GUI.Button(new Rect(centreX - size * 0.5f, top + 2f * (size * 0.9f + gap), size, size * 0.9f), "South 10 m", buttonStyle))
        {
            Step(Vector2.down);
        }
        if (GUI.Button(new Rect(centreX + size * 0.5f + gap, top + 2f * (size * 0.9f + gap), size, size * 0.9f), "Use GPS", buttonStyle))
        {
            UseGps();
        }
    }
}
