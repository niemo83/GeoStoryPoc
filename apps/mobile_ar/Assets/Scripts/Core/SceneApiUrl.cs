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

        // The address a release build was given when it was built. It is plain https
        // only, and a missing or wrong one gives no address, so the build makes no calls.
        public static string ForRelease(string buildAddress)
        {
            return TryNormalize(buildAddress, false, out var baseUrl) ? baseUrl : null;
        }

        // For development builds: picks the address to use from the one given at launch
        // and the one remembered from last time, and says what to remember next. An
        // address given at launch replaces the remembered one. A blank one clears it.
        // With none given, the remembered one is used. A bad one gives no address and
        // leaves the remembered one alone, so a typo shows up as "could not reach the
        // server" and not as a quiet switch to an old address.
        public static string Choose(string fromLaunch, string saved, bool allowPlainHttp, out string toRemember)
        {
            toRemember = saved;
            if (fromLaunch == null)
            {
                return TryNormalize(saved, allowPlainHttp, out var remembered) ? remembered : null;
            }
            if (string.IsNullOrWhiteSpace(fromLaunch))
            {
                toRemember = null;
                return null;
            }
            if (!TryNormalize(fromLaunch, allowPlainHttp, out var given))
            {
                return null;
            }
            toRemember = given;
            return given;
        }
    }
}
