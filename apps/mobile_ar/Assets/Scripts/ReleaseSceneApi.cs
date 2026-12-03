using UnityEngine;

// Holds the scene API address that a release build was given when it was built (see
// LakesideBuild). It is an address and not a secret. The build script fills it in for the
// release build only and clears it again afterwards, so a development build, and the
// scene file in the repository, carry none. SceneApiConfig checks it before use: only an
// https address is accepted, and with none the release build makes no network calls.
public class ReleaseSceneApi : MonoBehaviour
{
    [SerializeField] private string baseUrl = "";

    public string BaseUrl
    {
        get { return baseUrl; }
        set { baseUrl = value; }
    }
}
