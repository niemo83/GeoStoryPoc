using System;
using System.Collections;
using System.Text;
using UnityEngine.Networking;

namespace GeoStory.Net
{
    // What came back from the server. Reached is false when there was no answer at
    // all: no connection, a timeout, or plain HTTP that this build refuses.
    public readonly struct TransportResponse
    {
        public TransportResponse(bool reached, long statusCode, string body)
        {
            Reached = reached;
            StatusCode = statusCode;
            Body = body;
        }

        public bool Reached { get; }

        public long StatusCode { get; }

        public string Body { get; }
    }

    // The one place that talks to the network, behind an interface so that tests
    // can use a fake and never call a real server.
    public interface ISceneTransport
    {
        IEnumerator Post(string url, string json, int timeoutSeconds, Action<TransportResponse> done);
    }

    public sealed class UnityWebRequestTransport : ISceneTransport
    {
        public IEnumerator Post(string url, string json, int timeoutSeconds, Action<TransportResponse> done)
        {
            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = timeoutSeconds;

                yield return request.SendWebRequest();

                var reached = request.result == UnityWebRequest.Result.Success
                    || request.result == UnityWebRequest.Result.ProtocolError;
                done(new TransportResponse(reached, request.responseCode, reached ? request.downloadHandler.text : null));
            }
        }
    }
}
