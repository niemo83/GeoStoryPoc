using System;
using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class WalkSessionTests
    {
        // The nth square along a line north: 60.001, 60.002, and so on.
        private static SquareId Square(int n)
        {
            return new SquareId(60000 + n, 24941);
        }

        private static StoryScene Scene(string title)
        {
            return new StoryScene(title, "Mist curls over the water.", "calm", SceneSetting.LakesideVillage);
        }

        // Walks into a new square and lets the request succeed, as an automatic fetch.
        private static void VisitNew(WalkSession session, int n)
        {
            Assert.AreEqual(WalkAction.FetchNew, session.Enter(Square(n)), "square " + n);
            session.Record(Square(n), Scene("Scene " + n), true);
        }

        [Test]
        public void Enter_ANewSquareAsksForAScene()
        {
            var session = new WalkSession();

            Assert.AreEqual(WalkAction.FetchNew, session.Enter(Square(1)));
        }

        [Test]
        public void Enter_TheSameSquareAgainDoesNothing()
        {
            var session = new WalkSession();
            session.Enter(Square(1));

            Assert.AreEqual(WalkAction.SameSquare, session.Enter(Square(1)));
            Assert.AreEqual(WalkAction.SameSquare, session.Enter(Square(1)));
        }

        [Test]
        public void Enter_WalkingBackShowsTheRememberedSceneWithoutARequest()
        {
            var session = new WalkSession();
            VisitNew(session, 1);
            VisitNew(session, 2);

            Assert.AreEqual(WalkAction.ShowVisited, session.Enter(Square(1)));

            Assert.AreEqual("Scene 1", session.SceneFor(Square(1)).Title);
            Assert.AreEqual(2, session.AutomaticRequests, "a revisit costs nothing");
        }

        [Test]
        public void Enter_AllowsTwentyAutomaticRequestsAndRefusesTheNext()
        {
            var session = new WalkSession();
            for (var n = 0; n < 20; n++)
            {
                VisitNew(session, n);
            }

            Assert.IsTrue(session.LimitReached);
            Assert.AreEqual(WalkAction.LimitReached, session.Enter(Square(20)));
            Assert.AreEqual(20, session.AutomaticRequests);
        }

        [Test]
        public void Enter_AfterTheLimitVisitedSquaresStillShowTheirScenes()
        {
            var session = new WalkSession();
            for (var n = 0; n < 20; n++)
            {
                VisitNew(session, n);
            }
            session.Enter(Square(20));

            Assert.AreEqual(WalkAction.ShowVisited, session.Enter(Square(0)));
        }

        [Test]
        public void Enter_TheLimitIsNotRaisedAgainUntilYouMoveOn()
        {
            var session = new WalkSession();
            for (var n = 0; n < 20; n++)
            {
                VisitNew(session, n);
            }
            Assert.AreEqual(WalkAction.LimitReached, session.Enter(Square(20)));

            Assert.AreEqual(WalkAction.SameSquare, session.Enter(Square(20)));
            Assert.AreEqual(WalkAction.LimitReached, session.Enter(Square(21)));
        }

        [Test]
        public void Record_ExploreHereDoesNotUseUpTheLimit()
        {
            var session = new WalkSession();
            for (var n = 0; n < 25; n++)
            {
                session.Record(Square(n), Scene("Explored " + n), false);
            }

            Assert.AreEqual(0, session.AutomaticRequests);
            Assert.IsFalse(session.LimitReached);
        }

        [Test]
        public void Record_ASceneFromExploreHereIsShownWhenWalkingIntoThatSquare()
        {
            var session = new WalkSession();
            session.Record(Square(5), Scene("Explored"), false);

            Assert.AreEqual(WalkAction.ShowVisited, session.Enter(Square(5)));
        }

        [Test]
        public void FetchFailed_DoesNotCountAndTheSquareIsTriedAgain()
        {
            var session = new WalkSession();
            Assert.AreEqual(WalkAction.FetchNew, session.Enter(Square(1)));

            session.FetchFailed();

            Assert.AreEqual(0, session.AutomaticRequests);
            Assert.AreEqual(WalkAction.FetchNew, session.Enter(Square(1)));
        }

        [Test]
        public void StartWalk_RestartsTheCountAndKeepsTheVisitedSquares()
        {
            var session = new WalkSession();
            for (var n = 0; n < 20; n++)
            {
                VisitNew(session, n);
            }
            Assert.IsTrue(session.LimitReached);

            session.StartWalk();

            Assert.IsFalse(session.LimitReached);
            Assert.AreEqual(0, session.AutomaticRequests);
            Assert.IsNotNull(session.SceneFor(Square(3)));
            Assert.AreEqual(WalkAction.FetchNew, session.Enter(Square(20)));
        }

        [Test]
        public void StartWalk_ForgetsTheLastSquareSoTheCurrentOneIsHandledAgain()
        {
            var session = new WalkSession();
            VisitNew(session, 1);
            Assert.AreEqual(WalkAction.SameSquare, session.Enter(Square(1)));

            session.StartWalk();

            Assert.AreEqual(WalkAction.ShowVisited, session.Enter(Square(1)));
        }

        [Test]
        public void SceneFor_IsNullForASquareNeverVisited()
        {
            Assert.IsNull(new WalkSession().SceneFor(Square(9)));
        }

        [Test]
        public void Record_RefusesAMissingScene()
        {
            Assert.Throws<ArgumentNullException>(() => new WalkSession().Record(Square(1), null, true));
        }

        [Test]
        public void Session_ACustomLimitIsHonoured()
        {
            var session = new WalkSession(2);
            VisitNew(session, 1);
            VisitNew(session, 2);

            Assert.AreEqual(WalkAction.LimitReached, session.Enter(Square(3)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WalkSession(0));
        }
    }
}
