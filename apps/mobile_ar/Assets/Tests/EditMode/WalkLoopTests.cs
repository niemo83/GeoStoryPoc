using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class WalkLoopTests
    {
        // The nth square along a line north: 60.001, 60.002, and so on.
        private static RoundedPosition At(int n)
        {
            Assert.IsTrue(RoundedPosition.TryCreate(60.0 + n * 0.001, 24.941, out var position));
            return position;
        }

        private static StoryScene Scene(string title)
        {
            return new StoryScene(title, "Mist curls over the water.", "calm", SceneSetting.LakesideVillage);
        }

        private static WalkLoop StartedLoop()
        {
            var loop = new WalkLoop(new WalkSession());
            loop.Start();
            return loop;
        }

        // Walks into a new square, lets the request succeed, and checks it was asked for.
        private static void VisitNew(WalkLoop loop, int n, double now)
        {
            var move = loop.OnPosition(At(n), false, now);
            Assert.AreEqual(WalkAction.FetchNew, move.Action, "square " + n);
            loop.Session.Record(move.Square, Scene("Scene " + n), true);
            Assert.AreEqual(WalkAction.SameSquare, loop.RequestDone(true, true, now).Action);
        }

        [Test]
        public void OnPosition_DoesNothingBeforeWalkModeStarts()
        {
            var loop = new WalkLoop(new WalkSession());

            Assert.AreEqual(WalkAction.SameSquare, loop.OnPosition(At(1), false, 0).Action);
            Assert.IsFalse(loop.IsWalking);
        }

        [Test]
        public void OnPosition_ANewSquareIsAskedFor()
        {
            var loop = StartedLoop();

            var move = loop.OnPosition(At(1), false, 0);

            Assert.AreEqual(WalkAction.FetchNew, move.Action);
            Assert.AreEqual(SquareId.From(At(1)), move.Square);
            Assert.AreEqual(At(1).Latitude, move.Position.Latitude);
            Assert.AreEqual(At(1).Longitude, move.Position.Longitude);
        }

        [Test]
        public void OnPosition_TheSameSquareAgainDoesNothing()
        {
            var loop = StartedLoop();
            loop.OnPosition(At(1), false, 0);

            Assert.AreEqual(WalkAction.SameSquare, loop.OnPosition(At(1), false, 1).Action);
        }

        [Test]
        public void OnPosition_WhileARequestRunsNothingHappensUntilItIsDone()
        {
            var loop = StartedLoop();
            var first = loop.OnPosition(At(1), false, 0);
            loop.Session.Record(first.Square, Scene("One"), true);

            var during = loop.OnPosition(At(2), true, 1);
            var done = loop.RequestDone(true, true, 2);

            Assert.AreEqual(WalkAction.SameSquare, during.Action);
            Assert.AreEqual(WalkAction.FetchNew, done.Action);
            Assert.AreEqual(SquareId.From(At(2)), done.Square);
        }

        [Test]
        public void RequestDone_OnlyTheLatestHeldSquareIsActedOn()
        {
            var loop = StartedLoop();
            var first = loop.OnPosition(At(1), false, 0);
            loop.Session.Record(first.Square, Scene("One"), true);
            loop.OnPosition(At(2), true, 1);
            loop.OnPosition(At(3), true, 2);

            var done = loop.RequestDone(true, true, 3);

            Assert.AreEqual(SquareId.From(At(3)), done.Square);
            Assert.AreEqual(WalkAction.SameSquare, loop.OnPosition(At(3), false, 4).Action, "square 2 was skipped, not queued");
        }

        [Test]
        public void RequestDone_StillInTheSameSquareDoesNothing()
        {
            var loop = StartedLoop();
            var first = loop.OnPosition(At(1), false, 0);
            loop.OnPosition(At(1), true, 1);
            loop.Session.Record(first.Square, Scene("One"), true);

            Assert.AreEqual(WalkAction.SameSquare, loop.RequestDone(true, true, 2).Action);
        }

        [Test]
        public void OnPosition_WalkingBackShowsTheRememberedSceneWithoutARequest()
        {
            var loop = StartedLoop();
            VisitNew(loop, 1, 0);
            VisitNew(loop, 2, 1);

            var move = loop.OnPosition(At(1), false, 2);

            Assert.AreEqual(WalkAction.ShowVisited, move.Action);
            Assert.AreEqual("Scene 1", move.Scene.Title);
            Assert.AreEqual(2, loop.Session.AutomaticRequests);
        }

        [Test]
        public void OnPosition_ASceneFromExploreHereIsShownWhenWalkingIntoThatSquare()
        {
            var loop = new WalkLoop(new WalkSession());
            loop.Session.Record(SquareId.From(At(5)), Scene("Explored"), false);
            loop.Start();

            var move = loop.OnPosition(At(5), false, 0);

            Assert.AreEqual(WalkAction.ShowVisited, move.Action);
            Assert.AreEqual("Explored", move.Scene.Title);
        }

        [Test]
        public void RequestDone_AFailedSquareWaitsBeforeItIsTriedAgain()
        {
            var loop = StartedLoop();
            loop.OnPosition(At(1), false, 0);
            loop.RequestDone(false, true, 1);

            Assert.AreEqual(WalkAction.SameSquare, loop.OnPosition(At(1), false, 5).Action, "too soon");
            Assert.AreEqual(WalkAction.FetchNew, loop.OnPosition(At(1), false, 11).Action);
        }

        [Test]
        public void RequestDone_AFailureAlsoHoldsBackAnEarlyNewSquare()
        {
            var loop = StartedLoop();
            loop.OnPosition(At(1), false, 0);
            loop.OnPosition(At(2), true, 1);

            var done = loop.RequestDone(false, true, 2);

            Assert.AreEqual(WalkAction.SameSquare, done.Action, "the backend just failed");
            Assert.AreEqual(WalkAction.FetchNew, loop.OnPosition(At(2), false, 12).Action, "tried at the next update after the wait");
        }

        [Test]
        public void RequestDone_AFailureDoesNotUseUpTheLimit()
        {
            var loop = StartedLoop();
            loop.OnPosition(At(1), false, 0);

            loop.RequestDone(false, true, 1);

            Assert.AreEqual(0, loop.Session.AutomaticRequests);
        }

        [Test]
        public void RequestDone_AFailedExploreHereDoesNotDisturbTheWalk()
        {
            var loop = StartedLoop();
            VisitNew(loop, 1, 0);

            loop.OnPosition(At(1), true, 1);
            var done = loop.RequestDone(false, false, 2);

            Assert.AreEqual(WalkAction.SameSquare, done.Action, "the scene already shown is not replayed");
            Assert.AreEqual(WalkAction.SameSquare, loop.OnPosition(At(1), false, 3).Action);
            Assert.AreEqual(WalkAction.FetchNew, loop.OnPosition(At(2), false, 3).Action, "no wait after an Explore failure");
        }

        [Test]
        public void OnPosition_TheLimitStopsRequestsButVisitedSquaresStillShow()
        {
            var loop = StartedLoop();
            for (var n = 0; n < 20; n++)
            {
                VisitNew(loop, n, n);
            }

            Assert.AreEqual(WalkAction.LimitReached, loop.OnPosition(At(20), false, 30).Action);
            Assert.AreEqual(WalkAction.ShowVisited, loop.OnPosition(At(0), false, 31).Action);
        }

        [Test]
        public void Start_AfterTheLimitTheCountRestartsAndTheMemoryStays()
        {
            var loop = StartedLoop();
            for (var n = 0; n < 20; n++)
            {
                VisitNew(loop, n, n);
            }
            loop.Stop();

            loop.Start();

            Assert.AreEqual(0, loop.Session.AutomaticRequests);
            Assert.AreEqual(WalkAction.FetchNew, loop.OnPosition(At(20), false, 40).Action);
            Assert.AreEqual(WalkAction.ShowVisited, loop.OnPosition(At(3), false, 41).Action);
        }

        [Test]
        public void Stop_DropsAHeldPositionAndIgnoresLaterUpdates()
        {
            var loop = StartedLoop();
            var first = loop.OnPosition(At(1), false, 0);
            loop.Session.Record(first.Square, Scene("One"), true);
            loop.OnPosition(At(2), true, 1);

            loop.Stop();

            Assert.AreEqual(WalkAction.SameSquare, loop.RequestDone(true, true, 2).Action);
            Assert.AreEqual(WalkAction.SameSquare, loop.OnPosition(At(3), false, 3).Action);
        }

        [Test]
        public void Start_ForgetsAPositionHeldInTheLastRun()
        {
            var loop = StartedLoop();
            loop.OnPosition(At(1), true, 0);
            loop.Stop();

            loop.Start();

            Assert.AreEqual(WalkAction.SameSquare, loop.RequestDone(true, true, 1).Action);
        }
    }
}
