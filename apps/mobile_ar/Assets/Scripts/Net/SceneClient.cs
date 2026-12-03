using System;
using System.Collections;
using GeoStory.Core;
using UnityEngine;

namespace GeoStory.Net
{
    // Either a scene, or the reason there is none.
    public sealed class SceneResult
    {
        private SceneResult(StoryScene scene, SceneFailure failure)
        {
            Scene = scene;
            Failure = failure;
        }

        public bool IsSuccess
        {
            get { return Scene != null; }
        }

        public StoryScene Scene { get; }

        public SceneFailure Failure { get; }

        public static SceneResult Success(StoryScene scene)
        {
            return new SceneResult(scene, SceneFailure.Server);
        }

        public static SceneResult Failed(SceneFailure failure)
        {
            return new SceneResult(null, failure);
        }
    }

    [Serializable]
    internal class SceneDto
    {
        public string title;
        public string text;
        public string mood;
        public string setting;
    }

    // Asks the scene API for a scene. It takes a RoundedPosition, checks what comes
    // back, and turns every problem into a SceneFailure. It never logs the request
    // or the answer, only a status code.
    public sealed class SceneClient
    {
        // The same limit as the Flutter app.
        public const int TimeoutSeconds = 30;

        private readonly ISceneTransport transport;
        private readonly string baseUrl;

        private readonly Func<bool> isOffline;

        // baseUrl comes from SceneApiUrl.TryNormalize, or is null when no address is set.
        // isOffline says whether the phone reports no connection at all. With none, the
        // failure is reported at once and nothing is sent. A phone with a VPN switched on
        // can still report a connection, and then the failure shows up as a network failure
        // instead. Without isOffline the phone is taken to be online.
        public SceneClient(ISceneTransport transport, string baseUrl, Func<bool> isOffline = null)
        {
            this.transport = transport;
            this.baseUrl = baseUrl;
            this.isOffline = isOffline ?? (() => false);
        }

        public IEnumerator Fetch(RoundedPosition position, string lang, string timeOfDay, Action<SceneResult> done)
        {
            if (baseUrl == null)
            {
                done(SceneResult.Failed(SceneFailure.Network));
                yield break;
            }
            if (isOffline())
            {
                Debug.Log("scene_request offline");
                done(SceneResult.Failed(SceneFailure.Offline));
                yield break;
            }
            if (!SceneRequestBody.TryBuild(position, lang, timeOfDay, out var body))
            {
                done(SceneResult.Failed(SceneFailure.Server));
                yield break;
            }

            var response = new TransportResponse(false, 0, null);
            yield return transport.Post(baseUrl + "/scene", body, TimeoutSeconds, answer => response = answer);

            if (response.Reached)
            {
                Debug.Log("scene_request status=" + response.StatusCode);
            }
            else
            {
                Debug.Log("scene_request not_reached");
            }
            done(Interpret(response));
        }

        public static SceneResult Interpret(TransportResponse response)
        {
            if (!response.Reached)
            {
                return SceneResult.Failed(SceneFailure.Network);
            }
            if (response.StatusCode == 429)
            {
                return SceneResult.Failed(SceneFailure.Busy);
            }
            if (response.StatusCode != 200)
            {
                return SceneResult.Failed(SceneFailure.Server);
            }

            SceneDto dto;
            try
            {
                dto = JsonUtility.FromJson<SceneDto>(response.Body);
            }
            catch (ArgumentException)
            {
                return SceneResult.Failed(SceneFailure.Server);
            }
            if (dto == null || !SceneValidation.TryCreate(dto.title, dto.text, dto.mood, dto.setting, out var scene))
            {
                return SceneResult.Failed(SceneFailure.Server);
            }
            return SceneResult.Success(scene);
        }
    }
}
