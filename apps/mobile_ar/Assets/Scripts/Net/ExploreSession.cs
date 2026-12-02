using System;
using GeoStory.Core;

namespace GeoStory.Net
{
    public enum ExploreState { Idle, Loading, Ready, Failed }

    // What the Explore screen is doing: waiting, fetching, showing a scene, or
    // showing why there is none. Only one request can run at a time, and every
    // failure becomes a fixed message. It holds no position.
    public sealed class ExploreSession
    {
        public const string NoPositionMessage = "Waiting for your position. Try again in a moment.";

        public ExploreState State { get; private set; }

        // The latest scene that arrived. Only shown while State is Ready.
        public StoryScene Scene { get; private set; }

        // The fixed message to show while State is Failed.
        public string Message { get; private set; }

        public bool CanStart
        {
            get { return State != ExploreState.Loading; }
        }

        // False if a request is already running, so a second tap does nothing.
        public bool Begin()
        {
            if (!CanStart)
            {
                return false;
            }
            State = ExploreState.Loading;
            Message = null;
            return true;
        }

        // There is no position to ask about yet. Ignored while a request is running.
        public void NoPosition()
        {
            if (!CanStart)
            {
                return;
            }
            State = ExploreState.Failed;
            Message = NoPositionMessage;
        }

        // Shows a scene remembered from an earlier visit, with no request. Ignored while
        // a request is running, so it cannot be overwritten by or overwrite the answer.
        public void ShowRemembered(StoryScene scene)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }
            if (!CanStart)
            {
                return;
            }
            Scene = scene;
            State = ExploreState.Ready;
            Message = null;
        }

        // The answer to the running request. Ignored if none is running.
        public void Finish(SceneResult result)
        {
            if (State != ExploreState.Loading || result == null)
            {
                return;
            }
            if (result.IsSuccess)
            {
                Scene = result.Scene;
                State = ExploreState.Ready;
                Message = null;
            }
            else
            {
                State = ExploreState.Failed;
                Message = SceneMessages.For(result.Failure);
            }
        }
    }
}
