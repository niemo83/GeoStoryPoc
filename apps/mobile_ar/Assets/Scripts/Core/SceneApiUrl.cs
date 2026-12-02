using System;

namespace GeoStory.Core
{
    // Checks the backend address before anything is sent to it. Only http and https
    // addresses of a host are accepted, with no login, query or fragment in them.
    // Plain http is for development builds only, so it is refused unless allowed.
    public static class SceneApiUrl
    {
        public static bool TryNormalize(string text, bool allowPlainHttp, out string baseUrl)
        {
            baseUrl = null;
            if (string.IsNullOrWhiteSpace(text) || !Uri.TryCreate(text.Trim(), UriKind.Absolute, out var uri))
            {
                return false;
            }
            var isAllowedScheme = uri.Scheme == Uri.UriSchemeHttps
                || (allowPlainHttp && uri.Scheme == Uri.UriSchemeHttp);
            if (!isAllowedScheme || string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo)
                || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                return false;
            }
            baseUrl = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
            return true;
        }
    }
}
