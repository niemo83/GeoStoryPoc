using GeoStory.Core;
using GeoStory.Net;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class ExploreSessionTests
    {
        private static SceneResult SomeScene()
        {
            SceneValidation.TryCreate("The Shore", "One. Two.", "calm", "lakeside_village", out var scene);
            return SceneResult.Success(scene);
        }

        [Test]
        public void ItStartsIdleAndReadyToStart()
        {
            var session = new ExploreSession();

            Assert.AreEqual(ExploreState.Idle, session.State);
            Assert.IsTrue(session.CanStart);
        }

        [Test]
        public void BeginStartsLoading()
        {
            var session = new ExploreSession();

            Assert.IsTrue(session.Begin());
            Assert.AreEqual(ExploreState.Loading, session.State);
            Assert.IsFalse(session.CanStart);
        }

        [Test]
        public void OnlyOneRequestRunsAtATime()
        {
            var session = new ExploreSession();
            session.Begin();

            Assert.IsFalse(session.Begin());
            Assert.AreEqual(ExploreState.Loading, session.State);
        }

        [Test]
        public void ASceneMovesItToReady()
        {
            var session = new ExploreSession();
            session.Begin();

            session.Finish(SomeScene());

            Assert.AreEqual(ExploreState.Ready, session.State);
            Assert.AreEqual("The Shore", session.Scene.Title);
            Assert.IsNull(session.Message);
            Assert.IsTrue(session.CanStart);
        }

        [TestCase(SceneFailure.Network)]
        [TestCase(SceneFailure.Server)]
        [TestCase(SceneFailure.Offline)]
        [TestCase(SceneFailure.Busy)]
        public void AFailureMovesItToFailedWithTheFixedMessage(SceneFailure failure)
        {
            var session = new ExploreSession();
            session.Begin();

            session.Finish(SceneResult.Failed(failure));

            Assert.AreEqual(ExploreState.Failed, session.State);
            Assert.AreEqual(SceneMessages.For(failure), session.Message);
            Assert.IsTrue(session.CanStart);
        }

        [Test]
        public void EachKindOfFailureSaysSomethingDifferent()
        {
            var messages = new System.Collections.Generic.HashSet<string>
            {
                SceneMessages.For(SceneFailure.Offline),
                SceneMessages.For(SceneFailure.Network),
                SceneMessages.For(SceneFailure.Busy),
                SceneMessages.For(SceneFailure.Server),
            };

            Assert.AreEqual(4, messages.Count);
        }

        [TestCase(0.0, SceneMessages.Finding)]
        [TestCase(7.9, SceneMessages.Finding)]
        [TestCase(8.0, SceneMessages.FindingSlow)]
        [TestCase(25.0, SceneMessages.FindingSlow)]
        public void TheCardSaysItIsSlowOnlyAfterAWhile(double secondsWaited, string expected)
        {
            Assert.AreEqual(expected, SceneMessages.Loading(secondsWaited));
        }

        [Test]
        public void ItCanBeTriedAgainAfterAFailure()
        {
            var session = new ExploreSession();
            session.Begin();
            session.Finish(SceneResult.Failed(SceneFailure.Network));

            Assert.IsTrue(session.Begin());
            session.Finish(SomeScene());

            Assert.AreEqual(ExploreState.Ready, session.State);
            Assert.IsNull(session.Message);
        }

        [Test]
        public void ANewRequestClearsTheOldMessage()
        {
            var session = new ExploreSession();
            session.Begin();
            session.Finish(SceneResult.Failed(SceneFailure.Server));

            session.Begin();

            Assert.IsNull(session.Message);
        }

        [Test]
        public void NoPositionGivesAFixedMessageAndCanBeRetried()
        {
            var session = new ExploreSession();

            session.NoPosition();

            Assert.AreEqual(ExploreState.Failed, session.State);
            Assert.AreEqual(ExploreSession.NoPositionMessage, session.Message);
            Assert.IsTrue(session.Begin());
        }

        [Test]
        public void NoPositionIsIgnoredWhileARequestRuns()
        {
            var session = new ExploreSession();
            session.Begin();

            session.NoPosition();

            Assert.AreEqual(ExploreState.Loading, session.State);
        }

        [Test]
        public void AnAnswerWithNoRequestRunningIsIgnored()
        {
            var session = new ExploreSession();

            session.Finish(SomeScene());

            Assert.AreEqual(ExploreState.Idle, session.State);
            Assert.IsNull(session.Scene);
        }

        [Test]
        public void ARememberedSceneIsShownWithoutARequest()
        {
            var session = new ExploreSession();
            session.NoPosition();

            session.ShowRemembered(SomeScene().Scene);

            Assert.AreEqual(ExploreState.Ready, session.State);
            Assert.AreEqual("The Shore", session.Scene.Title);
            Assert.IsNull(session.Message);
            Assert.IsTrue(session.CanStart);
        }

        [Test]
        public void ARememberedSceneIsIgnoredWhileARequestRuns()
        {
            var session = new ExploreSession();
            session.Begin();

            session.ShowRemembered(SomeScene().Scene);

            Assert.AreEqual(ExploreState.Loading, session.State);
            Assert.IsNull(session.Scene);
        }

        [Test]
        public void ARememberedSceneNeedsAScene()
        {
            Assert.Throws<System.ArgumentNullException>(() => new ExploreSession().ShowRemembered(null));
        }

        [Test]
        public void ALateAnswerCannotOverwriteAFinishedOne()
        {
            var session = new ExploreSession();
            session.Begin();
            session.Finish(SomeScene());

            session.Finish(SceneResult.Failed(SceneFailure.Network));

            Assert.AreEqual(ExploreState.Ready, session.State);
        }
    }
}
