namespace GeoStory.Core
{
    // The fixed texts of the AR view.
    public static class ArMessages
    {
        // Shown before Android's camera dialog. The wording was approved by the owner on
        // 3 December 2026 (camera privacy review, section 9.1).
        public const string Explanation =
            "GeoStory uses your camera to show the story in the world around you. The picture stays on your phone: " +
            "the app does not record, save or send it. The AR view uses Google Play Services for AR (ARCore), which is " +
            "provided by Google and governed by the Google Privacy Policy. ARCore collects some device and usage " +
            "information, as Google describes. Watch where you walk, especially near water and roads.";

        public static string For(ArViewSession session)
        {
            switch (session.Stage)
            {
                case ArStage.Explaining:
                    return Explanation;
                case ArStage.AskingCamera:
                    return "Waiting for the camera permission...";
                case ArStage.Starting:
                    return "Starting AR. If you are asked to install or update Google Play Services for AR, please do.";
                case ArStage.Searching:
                    return "Move the phone slowly to find a surface, such as a floor, a table or a wall.";
                case ArStage.Ready:
                    return session.HasObject
                        ? "Tap another spot to move the object."
                        : "Aim at a surface until a blue sheet shows in the middle of the screen, then tap to place an object.";
                default:
                    return Stopped(session.StopReason);
            }
        }

        private static string Stopped(ArStop reason)
        {
            switch (reason)
            {
                case ArStop.CameraRefused:
                    return "The camera was not allowed, so the AR view cannot open. You can allow it in the phone's settings. " +
                        "The story view works without the camera.";
                case ArStop.Unsupported:
                    return "This phone does not support AR, so the AR view cannot open. The story view works without it.";
                case ArStop.Background:
                    return "The AR view stopped because the app went to the background. The camera is off.";
                default:
                    return "The AR view could not start. Google Play Services for AR is needed for it.";
            }
        }
    }
}
