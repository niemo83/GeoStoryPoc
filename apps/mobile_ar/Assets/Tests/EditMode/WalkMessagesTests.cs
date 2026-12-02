using GeoStory.Core;
using NUnit.Framework;

namespace GeoStory.Tests
{
    public class WalkMessagesTests
    {
        [Test]
        public void Refusal_ABuildWithNoServerCannotWalk()
        {
            Assert.AreEqual(WalkMessages.NoServer, WalkStart.Refusal(false, LocationState.Ready));
        }

        [Test]
        public void Refusal_NoServerComesBeforeALocationProblem()
        {
            Assert.AreEqual(WalkMessages.NoServer, WalkStart.Refusal(false, LocationState.PermissionRefused));
        }

        [Test]
        public void Refusal_ARefusedPermissionPointsToTheSettings()
        {
            Assert.AreEqual(WalkMessages.PermissionRefused, WalkStart.Refusal(true, LocationState.PermissionRefused));
        }

        [Test]
        public void Refusal_LocationSwitchedOffAsksForGps()
        {
            Assert.AreEqual(WalkMessages.ServiceOff, WalkStart.Refusal(true, LocationState.ServiceOff));
        }

        [TestCase(LocationState.Ready)]
        [TestCase(LocationState.Starting)]
        public void Refusal_AReadyOrStartingLocationMayWalk(LocationState location)
        {
            Assert.IsNull(WalkStart.Refusal(true, location));
        }

        [Test]
        public void StopReason_ALocationProblemStopsAWalk()
        {
            Assert.AreEqual(WalkMessages.ServiceOff, WalkStart.StopReason(LocationState.ServiceOff));
            Assert.AreEqual(WalkMessages.PermissionRefused, WalkStart.StopReason(LocationState.PermissionRefused));
        }

        [TestCase(LocationState.Ready)]
        [TestCase(LocationState.Starting)]
        public void StopReason_WaitingForAPositionDoesNotStopAWalk(LocationState location)
        {
            Assert.IsNull(WalkStart.StopReason(location));
        }

        [Test]
        public void LimitReached_NamesTheLimit()
        {
            StringAssert.Contains("(20 new scenes)", WalkMessages.LimitReached(20));
            StringAssert.Contains("(3 new scenes)", WalkMessages.LimitReached(3));
        }

        [Test]
        public void Note_AMessageComesFirst()
        {
            Assert.AreEqual(WalkMessages.Background, WalkMessages.Note(false, WalkMessages.Background, LocationState.Ready));
            Assert.AreEqual(WalkMessages.Background, WalkMessages.Note(true, WalkMessages.Background, LocationState.Starting));
        }

        [Test]
        public void Note_WhenOffItShowsTheHint()
        {
            Assert.AreEqual(WalkMessages.Hint, WalkMessages.Note(false, null, LocationState.Ready));
            Assert.AreEqual(WalkMessages.Hint, WalkMessages.Note(false, "", LocationState.Starting));
        }

        [Test]
        public void Note_WhenWalkingItWaitsForAPositionAndThenSaysNothing()
        {
            Assert.AreEqual(WalkMessages.Waiting, WalkMessages.Note(true, null, LocationState.Starting));
            Assert.IsNull(WalkMessages.Note(true, null, LocationState.Ready));
        }
    }
}
