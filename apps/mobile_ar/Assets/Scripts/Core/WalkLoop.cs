namespace GeoStory.Core
{
    // What the caller should do next, and for which square. Action is SameSquare when
    // there is nothing to do. Scene is set only for ShowVisited.
    public readonly struct WalkMove
    {
        public WalkMove(WalkAction action, SquareId square, RoundedPosition position, StoryScene scene)
        {
            Action = action;
            Square = square;
            Position = position;
            Scene = scene;
        }

        public WalkAction Action { get; }

        public SquareId Square { get; }

        // The rounded position the move is about, ready to send for a FetchNew.
        public RoundedPosition Position { get; }

        public StoryScene Scene { get; }

        public static WalkMove Nothing
        {
            get { return default(WalkMove); }
        }
    }

    // Walk mode's loop, without the phone: it takes position updates and says what to
    // do with each one. It adds to WalkSession what the Flutter screen does around it:
    // while a request runs, updates are held back and only the latest is acted on when
    // the request is done; and after a failed automatic request it waits before asking
    // again, because a phone gives updates every metre or so and a stopped backend
    // would otherwise be asked on almost every one. It holds rounded positions and
    // squares in memory only, and the caller never logs them.
    public sealed class WalkLoop
    {
        public const double RetryAfterFailureSeconds = 10;

        private readonly double retryAfterFailure;
        private RoundedPosition held;
        private double retryNotBefore;

        public WalkLoop(WalkSession session, double retryAfterFailureSeconds = RetryAfterFailureSeconds)
        {
            Session = session;
            retryAfterFailure = retryAfterFailureSeconds;
        }

        public WalkSession Session { get; }

        public bool IsWalking { get; private set; }

        // Starts a run. The count restarts and the visited squares stay in memory.
        public void Start()
        {
            Session.StartWalk();
            held = null;
            retryNotBefore = double.MinValue;
            IsWalking = true;
        }

        public void Stop()
        {
            IsWalking = false;
            held = null;
        }

        // A new position update. While a request is running the position is held back
        // and nothing happens until RequestDone. Times are in seconds from any clock
        // that only moves forward.
        public WalkMove OnPosition(RoundedPosition position, bool requestRunning, double now)
        {
            if (!IsWalking)
            {
                return WalkMove.Nothing;
            }
            if (requestRunning)
            {
                held = position;
                return WalkMove.Nothing;
            }
            held = null;
            return Handle(position, now);
        }

        // A request has ended. The caller records a scene in Session before calling
        // this. Only a failed automatic request makes the square wait to be tried again,
        // so a failed Explore here does not disturb the walk. Returns what to do with
        // the latest position held back during the request.
        public WalkMove RequestDone(bool succeeded, bool automatic, double now)
        {
            if (automatic && !succeeded)
            {
                Session.FetchFailed();
                retryNotBefore = now + retryAfterFailure;
            }
            var next = held;
            held = null;
            if (!IsWalking || next == null)
            {
                return WalkMove.Nothing;
            }
            return Handle(next, now);
        }

        private WalkMove Handle(RoundedPosition position, double now)
        {
            var square = SquareId.From(position);
            switch (Session.Enter(square))
            {
                case WalkAction.ShowVisited:
                    return new WalkMove(WalkAction.ShowVisited, square, position, Session.SceneFor(square));
                case WalkAction.FetchNew:
                    if (now < retryNotBefore)
                    {
                        // Not yet. Leave the square unhandled so a later update tries it.
                        Session.FetchFailed();
                        return WalkMove.Nothing;
                    }
                    return new WalkMove(WalkAction.FetchNew, square, position, null);
                case WalkAction.LimitReached:
                    return new WalkMove(WalkAction.LimitReached, square, position, null);
                default:
                    return WalkMove.Nothing;
            }
        }
    }
}
