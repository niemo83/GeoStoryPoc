# GeoStory: Unity app privacy review

**Status:** reviewed 3 December 2026, at the end of phase 3 step 6. It covers the app in `apps/mobile_ar` on branch `unity-3d-phase3` and the scene API it talks to. It must be updated whenever the app's location, network, storage or permission behaviour changes, and redone before phase 4 (the camera). The results for phase 3 are recorded in the [phase 3 findings](../Architecture/GeoStory-Unity-Phase3-Findings.md), section 3. The rules behind this review are in AGENTS.md, section 2.

## 1. What the app does with data

| Data | Where it goes | How long | Rule it follows |
|---|---|---|---|
| **Position** from the phone's GPS | Read only while the app is open. Turned into an offset in metres inside the current square, which stays in memory and drives the view. Sent only as a position rounded to 3 decimals (about 100 m), and only when you press Explore here, or, in walk mode, once for each new square | Memory only. Nothing is saved on the phone | Rule 1. One rounding function in `GeoStory.Core`, and the network code accepts only the rounded type, so a raw coordinate cannot reach it |
| **Visited squares and their scenes** (walk mode) | Held in memory for the run | Gone when the app closes. Never saved or sent | Phase 3 plan, section 6 |
| **Request to the scene API** | 63 bytes: latitude and longitude with 3 decimals, `en` or `fi`, and one of four time-of-day labels. Standard Unity headers (host, user agent with the Unity and libcurl versions, accept, content type and length, the Unity version). No device id, no account, no cookies | Not stored by the app. The backend rounds again, caches by rounded square, language and time of day, and logs no position | Rules 1, 2 and 7 |
| **Logs** | Event names, status codes and language codes only (for example `walk_new_square`, `scene_request status=200`). The backend logs event, level, status, source, duration, port and reason | The phone's log buffer, the backend's log files | Rule 2 and AGENTS.md, section 4 |
| **Backend address** (development builds only) | Kept in the phone's app preferences so a development build survives a restart | Until it is replaced or cleared. A release build neither reads nor writes it | Rule 6 |

## 2. Permissions and build controls

- **Declared:** `INTERNET`, `ACCESS_NETWORK_STATE`, `ACCESS_FINE_LOCATION`, `ACCESS_COARSE_LOCATION` and Unity's own internal receiver permission. `ACCESS_NETWORK_STATE` is a normal permission with no prompt. It lets the app see whether the phone is online, so it can say "No internet connection" (added 3 December 2026, approved by the owner). Android adds `ACCESS_LOCAL_NETWORK` itself. No camera, no microphone, no background location, no storage, no advertising id.
- **Foreground only.** The location service stops when the app goes to the background, and walk mode stops with it.
- **No cleartext flag and no network-security config.** Plain HTTP is allowed only in development builds, by Unity's setting and again in the app's address check. A release build uses only an `https://` address given when it was built (an address, not a secret), and with none it makes no network calls.
- **No analytics, ads, purchasing or crash reporting.** All are switched off in the project's settings. The `unityanalytics` module is still in the package list, as the owner accepted in the spike. Its code is part of the engine and is not switched on.
- **No keys or secrets** in the app. The app never calls the AI. Only the backend does.
- **Development-only controls** (step buttons, setting picker, move 150 m north) are hidden or do nothing in a release build.

## 3. Review record

| Date | Scope | Who | Result |
|---|---|---|---|
| 3 Dec 2026 | Phase 3 walk mode: new code read, both APK manifests read with `aapt2`, package and service settings compared with the phase 2 merge, phone and backend logs scanned, one request watched on the wire | An AI agent | Nothing has to change. Three points are open (section 4) |
| 3 Dec 2026 | Phase 3: the release build's startup log (the one open point from the row above) | An AI agent | Clean: no network address, no player-connection line, no coordinate. Only the model and Android version line remains (section 4, point 1) |
| 3 Dec 2026 | Location and network code, read by the owner | The project owner | Nothing alarming found. Details not recorded. The owner will add any finding here and in the phase 3 findings |
| 3 Dec 2026 | Build-time `https://` address for release builds (added 3 Dec 2026 at the owner's request, so a release install can reach a host): the code, read by the owner | The project owner | The code is OK. The Edit Mode tests pass (252). Still to check: a release install against a real host (section 4, point 5) |
| 3 Dec 2026 | `ACCESS_NETWORK_STATE` added for the offline check, development APK manifest read with `aapt2` | An AI agent, approved by the owner | Normal permission, no prompt, shows only whether the phone is online. Not checked in a release build yet |

## 4. Open points

1. **Development builds log device details at startup.** The engine writes the phone's network addresses and model and announces itself on the local network. **Checked in the release build on 3 December: it does not.** Its whole-process log has no network address, no player-connection line and no coordinate. Both builds still print one engine line with the phone model and Android version. A model name is not a device identifier, but AGENTS.md rule 2 is the owner's to interpret, so the owner decides if it is acceptable. The owner accepted it for now on 3 December 2026, and it can be fixed later.
2. **A request already running when the app is paused still finishes and reads its scene aloud.** Found by reading, not tested. It sends nothing new.
3. **"Approximate" location probably reads as "permission refused".** Not tested.
4. **Post-walk log scan** is still to do after the outdoor walk.
5. **A release build can now reach a backend.** Until 3 December 2026 a release build had no address and made no calls. It now uses an `https://` address given at build time. This is a privacy-relevant change, approved by the owner. Its code (`SceneApiUrl.ForRelease`, `ReleaseSceneApi`, `SceneApiConfig`, `LakesideBuild`) was reviewed by the owner on 3 December 2026 and found OK, and the tests pass. Still open: the first release install against a real host, with the manifest of the release APK (it is expected to hold `INTERNET`, `ACCESS_NETWORK_STATE`, fine and coarse location), the wire request, and the logs on both sides. The app's data flow does not change: still only the rounded position, the language and the time of day.

## 5. How to repeat the checks

- **Manifest:** `aapt2 dump permissions <apk>` and `aapt2 dump xmltree --file AndroidManifest.xml <apk>` (the tool is in the Android SDK that Unity installs). Look for any new permission, any cleartext flag and any network-security config.
- **Settings:** compare `Packages/manifest.json` and `ProjectSettings/UnityConnectSettings.asset` with the last review.
- **Phone log:** `adb logcat -d -s Unity`, strip the time stamps, then search for numbers with 3 or more decimals and for words such as latitude, longitude and square. Device and network lines from the engine will match and are checked by eye.
- **Backend log:** read the keys used in the log lines and search them for the same numbers.
- **On the wire:** point a development build at a throwaway listener on the PC (a few lines of Node that print header names and the shape of the body, never the coordinate values), press Explore here, and compare. Stop the listener afterwards.
