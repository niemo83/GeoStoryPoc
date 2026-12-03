using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class ArViewSessionTests
    {
        private static ArViewSession Started()
        {
            var session = new ArViewSession();
            session.Continue();
            session.CameraAnswered(true);
            return session;
        }

        private static ArViewSession WithSurface()
        {
            var session = Started();
            session.Tracking();
            session.SurfaceFound();
            return session;
        }

        [Test]
        public void TheCameraStaysOffUntilTheUserHasContinuedAndAllowedIt()
        {
            var session = new ArViewSession();
            Assert.IsFalse(session.CameraOn);
            session.CameraAnswered(true);
            Assert.AreEqual(ArStage.Explaining, session.Stage);
            session.Continue();
            Assert.AreEqual(ArStage.AskingCamera, session.Stage);
            Assert.IsFalse(session.CameraOn);
            session.CameraAnswered(true);
            Assert.IsTrue(session.CameraOn);
        }

        [Test]
        public void ARefusedCameraStopsTheViewAndSaysWhy()
        {
            var session = new ArViewSession();
            session.Continue();
            session.CameraAnswered(false);
            Assert.AreEqual(ArStage.Stopped, session.Stage);
            Assert.AreEqual(ArStop.CameraRefused, session.StopReason);
            Assert.IsFalse(session.CameraOn);
            StringAssert.Contains("story view works without the camera", ArMessages.For(session));
        }

        [Test]
        public void AFoundSurfaceLetsOneObjectBePlacedAndPlacingAgainKeepsItOne()
        {
            var session = WithSurface();
            Assert.IsTrue(session.Place());
            Assert.IsTrue(session.Place());
            Assert.IsTrue(session.HasObject);
            session.Clear();
            Assert.IsFalse(session.HasObject);
        }

        [Test]
        public void NothingCanBePlacedBeforeASurfaceIsFound()
        {
            var session = Started();
            session.Tracking();
            Assert.IsFalse(session.Place());
            Assert.IsFalse(session.HasObject);
        }

        [Test]
        public void ASurfaceCanBeFoundBeforeTheTrackingReportIsSeen()
        {
            var session = Started();
            session.SurfaceFound();
            Assert.AreEqual(ArStage.Ready, session.Stage);
        }

        [Test]
        public void GoingToTheBackgroundTurnsTheCameraOffAndDropsTheObject()
        {
            var session = WithSurface();
            session.Place();
            session.Pause();
            Assert.IsFalse(session.CameraOn);
            Assert.AreEqual(ArStop.Background, session.StopReason);
            Assert.IsFalse(session.HasObject);
        }

        [Test]
        public void PausingBeforeTheCameraIsOnChangesNothing()
        {
            var session = new ArViewSession();
            session.Pause();
            Assert.AreEqual(ArStage.Explaining, session.Stage);
        }

        [Test]
        public void AViewStoppedInTheBackgroundCanBeStartedAgainThroughThePermissionStep()
        {
            var session = WithSurface();
            session.Pause();
            Assert.IsTrue(session.CanRestart);
            session.Restart();
            Assert.AreEqual(ArStage.AskingCamera, session.Stage);
            Assert.AreEqual(ArStop.None, session.StopReason);
            Assert.IsFalse(session.CameraOn);
        }

        [Test]
        public void APhoneWithoutARCannotTryAgain()
        {
            var session = Started();
            session.SessionUnsupported();
            Assert.AreEqual(ArStop.Unsupported, session.StopReason);
            Assert.IsFalse(session.CanRestart);
            session.Restart();
            Assert.AreEqual(ArStage.Stopped, session.Stage);
        }

        [Test]
        public void AFailedStartStopsTheViewButAllowsAnotherTry()
        {
            var session = Started();
            session.SessionFailed();
            Assert.AreEqual(ArStop.StartFailed, session.StopReason);
            Assert.IsFalse(session.CameraOn);
            Assert.IsTrue(session.CanRestart);
        }

        [Test]
        public void EveryStopHasItsOwnFixedMessage()
        {
            var texts = new System.Collections.Generic.HashSet<string>();
            foreach (var reason in new[] { ArStop.CameraRefused, ArStop.Unsupported, ArStop.Background, ArStop.StartFailed })
            {
                var session = Started();
                switch (reason)
                {
                    case ArStop.Unsupported: session.SessionUnsupported(); break;
                    case ArStop.Background: session.Pause(); break;
                    case ArStop.StartFailed: session.SessionFailed(); break;
                    default: session = new ArViewSession(); session.Continue(); session.CameraAnswered(false); break;
                }
                Assert.AreEqual(reason, session.StopReason);
                Assert.IsTrue(texts.Add(ArMessages.For(session)));
            }
        }

        [Test]
        public void TheExplanationNamesTheCameraAndGoogleAndSaysNothingIsRecordedOrSent()
        {
            var text = ArMessages.For(new ArViewSession());
            StringAssert.Contains("camera", text);
            StringAssert.Contains("Google Play Services for AR", text);
            StringAssert.Contains("does not record, save or send", text);
        }
    }
}
