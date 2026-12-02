using GeoStory.Core;
using UnityEngine;

// Moves the viewer inside the square, from the GPS or from four step buttons that
// move it 10 m north, east, south or west, never further than 30 m from the middle.
// The camera glides to each new place. Indoors the phone's GPS is too coarse to walk
// with, so the buttons stand in for walking. The offset lives in memory only. The
// rules for steps, limits and smoothing are in SquareMotion, so they can be tested,
// and the buttons themselves are drawn by GameUi.
public class StepControls : MonoBehaviour
{
    private const float GlideSeconds = 0.5f;

    // Where the viewer is heading, and where the camera is on its way there.
    private Offset target;
    private Vector2 current;
    private Vector2 glideVelocity;

    // The GPS moves the viewer until a step button is pressed. UseGps hands control
    // back to it.
    private bool hasGps;
    private Offset latestGps;

    public bool UsingGps { get; private set; } = true;

    // Metres east and north of the middle of the square, where the viewer is heading.
    public Offset Target
    {
        get { return target; }
    }

    public void SetGpsOffset(Offset offset)
    {
        latestGps = SquareMotion.Limit(offset);
        hasGps = true;
        if (UsingGps)
        {
            target = SquareMotion.Smooth(target, latestGps);
        }
    }

    public void Step(Direction direction)
    {
        UsingGps = false;
        target = SquareMotion.Step(target, direction);
    }

    // Development only: stands the viewer in the middle of the square, where the
    // Flutter look-around view is drawn from.
    public void GoToMiddle()
    {
        UsingGps = false;
        target = new Offset(0f, 0f);
    }

    public void UseGps()
    {
        UsingGps = true;
        if (hasGps)
        {
            target = latestGps;
        }
    }

    private void Update()
    {
        current = Vector2.SmoothDamp(current, new Vector2(target.East, target.North), ref glideVelocity, GlideSeconds);
        var position = transform.position;
        position.x = current.x;
        position.z = current.y;
        transform.position = position;
    }
}
