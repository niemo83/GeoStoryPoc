using UnityEngine;

// Turns the camera by dragging sideways. Used until the phone's direction
// sensors take over (spike step 4). A drag across the whole screen turns 90 degrees.
public class DragLook : MonoBehaviour
{
    private const float DegreesPerScreenWidth = 90f;

    private float yaw;

    private void Update()
    {
        var dragPixels = 0f;
        if (Input.touchCount == 1)
        {
            var touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Moved)
            {
                dragPixels = touch.deltaPosition.x;
            }
        }
#if UNITY_EDITOR
        else if (Input.GetMouseButton(0))
        {
            dragPixels = Input.GetAxis("Mouse X") * 20f;
        }
#endif

        // Dragging the view to the right turns you to the left.
        yaw -= dragPixels / Screen.width * DegreesPerScreenWidth;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }
}
