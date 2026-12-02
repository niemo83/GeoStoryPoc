using System;
using System.Collections.Generic;

namespace GeoStory.Core
{
    // What walk mode should do when the position moves into a square.
    public enum WalkAction
    {
        // Still in the square handled last. Nothing to do.
        SameSquare,

        // A square with a remembered scene. Show it, with no request.
        ShowVisited,

        // A new square with no scene. Ask the backend for one.
        FetchNew,

        // A new square with no scene, but this run has used up its automatic requests.
        LimitReached,
    }

    // The memory of one walk-mode run, and the rules for when it asks for a scene. This
    // is the Flutter app's WalkSession and the decisions in its walk loop. Scenes are
    // kept in memory only, per square, and are gone when the app closes. Nothing is
    // stored or sent, and no square is ever logged.
    //
    // The caller keeps one request running at a time: while a request is open it holds
    // back position updates, and enters the latest one when the request is done.
    public sealed class WalkSession
    {
        // The cost limit, the same as the Flutter app.
        public const int DefaultMaxAutomaticRequests = 20;

        private readonly int maxAutomaticRequests;
        private readonly Dictionary<SquareId, StoryScene> scenes = new Dictionary<SquareId, StoryScene>();
        private SquareId? lastHandled;
        private int automaticRequests;

        public WalkSession(int maxAutomaticRequests = DefaultMaxAutomaticRequests)
        {
            if (maxAutomaticRequests < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAutomaticRequests));
            }
            this.maxAutomaticRequests = maxAutomaticRequests;
        }

        // Scenes fetched automatically in this run.
        public int AutomaticRequests
        {
            get { return automaticRequests; }
        }

        public bool LimitReached
        {
            get { return automaticRequests >= maxAutomaticRequests; }
        }

        // A scene already fetched for the square, or null.
        public StoryScene SceneFor(SquareId square)
        {
            return scenes.TryGetValue(square, out var scene) ? scene : null;
        }

        // Starts a new walk-mode run. The count and the last square start over, and the
        // squares already visited stay in memory.
        public void StartWalk()
        {
            automaticRequests = 0;
            lastHandled = null;
        }

        // The position is now in the given square. The square counts as handled from
        // here on, so repeated updates in it give SameSquare. After LimitReached it stays
        // handled too, so the same message is not raised again until you move on.
        public WalkAction Enter(SquareId square)
        {
            if (lastHandled.HasValue && lastHandled.Value == square)
            {
                return WalkAction.SameSquare;
            }
            lastHandled = square;

            if (scenes.ContainsKey(square))
            {
                return WalkAction.ShowVisited;
            }
            return LimitReached ? WalkAction.LimitReached : WalkAction.FetchNew;
        }

        // A scene has arrived for the square. Only automatic requests use up the limit,
        // so Explore here can always be pressed.
        public void Record(SquareId square, StoryScene scene, bool automatic)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }
            scenes[square] = scene;
            if (automatic)
            {
                automaticRequests++;
            }
        }

        // The request for the current square failed. A failure does not use up the limit,
        // and the square is tried again at the next position update.
        public void FetchFailed()
        {
            lastHandled = null;
        }
    }
}
