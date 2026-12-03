namespace GeoStory.Core
{
    public enum ArStage
    {
        // The explanation before the camera permission. Nothing is asked or started yet.
        Explaining,
        // Android's own camera dialog is open.
        AskingCamera,
        // The AR session is starting (and may be installing Google Play Services for AR).
        Starting,
        // The camera is on and the phone is looking for a surface.
        Searching,
        // A surface is found, so an object can be placed.
        Ready,
        Stopped,
    }

    public enum ArStop
    {
        None,
        CameraRefused,
        Unsupported,
        StartFailed,
        Background,
    }

    // The rules of the AR view, apart from the engine: what comes after what, when the
    // camera may be on, and when an object can be placed. ArController tells it what
    // happened and does what it says. The camera is on only in Starting, Searching and
    // Ready, and it is off again as soon as the view stops or the app goes to the background.
    public sealed class ArViewSession
    {
        public ArStage Stage { get; private set; } = ArStage.Explaining;

        public ArStop StopReason { get; private set; } = ArStop.None;

        public bool HasObject { get; private set; }

        public bool CameraOn
        {
            get { return Stage == ArStage.Starting || Stage == ArStage.Searching || Stage == ArStage.Ready; }
        }

        // The user can try again after anything except a phone that cannot do AR.
        public bool CanRestart
        {
            get { return Stage == ArStage.Stopped && StopReason != ArStop.Unsupported; }
        }

        public void Continue()
        {
            if (Stage == ArStage.Explaining)
            {
                Stage = ArStage.AskingCamera;
            }
        }

        public void CameraAnswered(bool granted)
        {
            if (Stage != ArStage.AskingCamera)
            {
                return;
            }
            if (granted)
            {
                Stage = ArStage.Starting;
            }
            else
            {
                Stop(ArStop.CameraRefused);
            }
        }

        public void SessionUnsupported()
        {
            if (CameraOn)
            {
                Stop(ArStop.Unsupported);
            }
        }

        public void SessionFailed()
        {
            if (CameraOn)
            {
                Stop(ArStop.StartFailed);
            }
        }

        public void Tracking()
        {
            if (Stage == ArStage.Starting)
            {
                Stage = ArStage.Searching;
            }
        }

        public void SurfaceFound()
        {
            if (Stage == ArStage.Starting || Stage == ArStage.Searching)
            {
                Stage = ArStage.Ready;
            }
        }

        // One object at a time: placing again moves it. False when there is no surface yet.
        public bool Place()
        {
            if (Stage != ArStage.Ready)
            {
                return false;
            }
            HasObject = true;
            return true;
        }

        public void Clear()
        {
            HasObject = false;
        }

        // The app went to the background: the camera goes off at once.
        public void Pause()
        {
            if (CameraOn)
            {
                Stop(ArStop.Background);
            }
        }

        public void Restart()
        {
            if (!CanRestart)
            {
                return;
            }
            StopReason = ArStop.None;
            Stage = ArStage.AskingCamera;
        }

        private void Stop(ArStop reason)
        {
            Stage = ArStage.Stopped;
            StopReason = reason;
            HasObject = false;
        }
    }
}
