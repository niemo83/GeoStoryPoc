using System;
using System.Collections;
using GeoStory.Core;
using GeoStory.Net;
using NUnit.Framework;

namespace GeoStory.Tests
{
    // A fake network: it answers at once with what the test gives it, and keeps what
    // it was asked, so no test ever calls a real server.
    internal sealed class FakeTransport : ISceneTransport
    {
        private readonly TransportResponse response;

        public FakeTransport(TransportResponse response)
        {
            this.response = response;
        }

        public int Calls { get; private set; }

        public string Url { get; private set; }

        public string Body { get; private set; }

        public IEnumerator Post(string url, string json, int timeoutSeconds, Action<TransportResponse> done)
        {
            Calls++;
            Url = url;
            Body = json;
            done(response);
            yield break;
        }
    }

    public class SceneClientTests
    {
        private const string ValidScene =
            "{\"title\":\"The Whispering Shore\",\"text\":\"Mist curls over the water. A lantern flickers.\","
            + "\"mood\":\"mysterious\",\"setting\":\"lakeside_village\"}";

        private static RoundedPosition Position()
        {
            RoundedPosition.TryCreate(61.12349, 25.45651, out var position);
            return position;
        }

        private static SceneResult Run(FakeTransport transport, string baseUrl)
        {
            SceneResult result = null;
            var client = new SceneClient(transport, baseUrl);
            Drive(client.Fetch(Position(), "en", "evening", answer => result = answer));
            return result;
        }

        // Plays a coroutine to the end, including any coroutine it waits for, as
        // Unity does while the app runs. The fake network answers at once.
        private static void Drive(IEnumerator steps)
        {
            while (steps.MoveNext())
            {
                if (steps.Current is IEnumerator inner)
                {
                    Drive(inner);
                }
            }
        }

        private static FakeTransport Answering(long status, string body)
        {
            return new FakeTransport(new TransportResponse(true, status, body));
        }

        [Test]
        public void ASceneIsReturnedForAGoodAnswer()
        {
            var result = Run(Answering(200, ValidScene), "http://pc:3000");

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual("The Whispering Shore", result.Scene.Title);
            Assert.AreEqual(SceneSetting.LakesideVillage, result.Scene.Setting);
        }

        [Test]
        public void TheRequestGoesToTheSceneEndpointWithOnlyTheRoundedPosition()
        {
            var transport = Answering(200, ValidScene);

            Run(transport, "http://pc:3000");

            Assert.AreEqual("http://pc:3000/scene", transport.Url);
            Assert.AreEqual("{\"lat\":61.123,\"lon\":25.457,\"lang\":\"en\",\"timeOfDay\":\"evening\"}", transport.Body);
        }

        [Test]
        public void NoAnswerIsANetworkFailure()
        {
            var transport = new FakeTransport(new TransportResponse(false, 0, null));

            var result = Run(transport, "http://pc:3000");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(SceneFailure.Network, result.Failure);
        }

        [Test]
        public void NoAddressIsANetworkFailureAndNothingIsSent()
        {
            var transport = Answering(200, ValidScene);

            var result = Run(transport, null);

            Assert.AreEqual(SceneFailure.Network, result.Failure);
            Assert.AreEqual(0, transport.Calls);
        }

        [Test]
        public void NoConnectionAtAllFailsAtOnceAndNothingIsSent()
        {
            var transport = Answering(200, ValidScene);
            SceneResult result = null;
            var client = new SceneClient(transport, "http://pc:3000", () => true);

            Drive(client.Fetch(Position(), "en", "evening", answer => result = answer));

            Assert.AreEqual(SceneFailure.Offline, result.Failure);
            Assert.AreEqual(0, transport.Calls);
        }

        [Test]
        public void TooManyRequestsIsBusyAndNotAServerProblem()
        {
            var result = Run(Answering(429, ValidScene), "http://pc:3000");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(SceneFailure.Busy, result.Failure);
        }

        [TestCase(400L)]
        [TestCase(413L)]
        [TestCase(500L)]
        [TestCase(503L)]
        [TestCase(204L)]
        public void AnyStatusButOkIsAServerFailure(long status)
        {
            var result = Run(Answering(status, ValidScene), "http://pc:3000");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(SceneFailure.Server, result.Failure);
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("[]")]
        [TestCase("{\"title\":\"T\"}")]
        [TestCase("{\"title\":\"\",\"text\":\"One. Two.\",\"mood\":\"calm\"}")]
        [TestCase("{\"title\":\"T\",\"text\":\"One. Two.\",\"mood\":\"calm\",\"setting\":")]
        public void AnAnswerThatIsNotAScene_IsAServerFailure(string body)
        {
            var result = Run(Answering(200, body), "http://pc:3000");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(SceneFailure.Server, result.Failure);
        }

        [Test]
        public void AnAnswerWithATooLongTextIsAServerFailure()
        {
            var body = "{\"title\":\"T\",\"text\":\"" + new string('a', SceneValidation.MaxTextLength + 1)
                + "\",\"mood\":\"calm\",\"setting\":\"village_square\"}";

            var result = Run(Answering(200, body), "http://pc:3000");

            Assert.AreEqual(SceneFailure.Server, result.Failure);
        }

        [Test]
        public void AnAnswerWithAnUnknownSettingStillGivesAScene()
        {
            var body = "{\"title\":\"T\",\"text\":\"One. Two.\",\"mood\":\"calm\",\"setting\":\"space_station\"}";

            var result = Run(Answering(200, body), "http://pc:3000");

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(SceneSetting.Unknown, result.Scene.Setting);
        }

        [Test]
        public void ExtraFieldsFromANewerBackendAreIgnored()
        {
            var body = "{\"title\":\"T\",\"text\":\"One. Two.\",\"mood\":\"calm\",\"setting\":\"pine_forest\",\"extra\":42}";

            var result = Run(Answering(200, body), "http://pc:3000");

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(SceneSetting.PineForest, result.Scene.Setting);
        }
    }
}
