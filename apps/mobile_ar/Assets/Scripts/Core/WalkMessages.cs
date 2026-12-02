namespace GeoStory.Core
{
    // How the phone's location is doing, as far as walk mode needs to know. It says
    // nothing about where you are.
    public enum LocationState
    {
        // Asking for permission, starting the service or waiting for the first position.
        Starting,

        // Positions are arriving.
        Ready,

        // The location permission was refused.
        PermissionRefused,

        // Location is switched off or the service failed.
        ServiceOff,
    }

    // What the walk-mode switch says and does in each case. The wording follows the
    // Flutter app. None of the messages names a square or a position.
    public static class WalkMessages
    {
        public const string Hint = "A new scene when you enter a new square. Works only while the app is open.";
        public const string Waiting = "Waiting for your position.";
        public const string Background = "Walk mode stopped because the app went to the background. Turn it on again to continue.";
        public const string PermissionRefused = "Location permission is blocked. Turn it on for GeoStory in the phone's app settings, then try again.";
        public const string ServiceOff = "Location is turned off. Turn on GPS and try again.";
        public const string NoServer = "This build has no story server, so walk mode cannot get scenes.";

        public static string LimitReached(int limit)
        {
            return "Walk limit reached (" + limit + " new scenes). Turn walk mode off and on again to continue.";
        }

        // The one line shown under the card: a message if there is one, else a waiting
        // note while walk mode has no position yet, else the hint while it is off.
        public static string Note(bool walking, string message, LocationState location)
        {
            if (!string.IsNullOrEmpty(message))
            {
                return message;
            }
            if (!walking)
            {
                return Hint;
            }
            return location == LocationState.Ready ? null : Waiting;
        }
    }

    // When walk mode may be switched on, and when it must stop.
    public static class WalkStart
    {
        // The reason walk mode cannot be switched on now, or null if it can. Still
        // waiting for the first position is fine: walk mode starts and waits.
        public static string Refusal(bool hasServer, LocationState location)
        {
            if (!hasServer)
            {
                return WalkMessages.NoServer;
            }
            return StopReason(location);
        }

        // The reason a walk that is running must stop, or null if it can go on.
        public static string StopReason(LocationState location)
        {
            switch (location)
            {
                case LocationState.PermissionRefused:
                    return WalkMessages.PermissionRefused;
                case LocationState.ServiceOff:
                    return WalkMessages.ServiceOff;
                default:
                    return null;
            }
        }
    }
}
