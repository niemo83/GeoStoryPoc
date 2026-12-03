# GeoStory: Unity phase 3 findings (walk mode)

**Status:** final report (step 7), 3 December 2026. Steps 0 to 4 and 6 are done. Step 5 (measure) is done indoors. The 30 to 60 minute outdoor walk is deferred by the owner, so its rows say "not measured yet". The owner decides on phase 4 with that gap in mind (section 6). The plan is in the [phase 3 plan](GeoStory-Unity-Phase3-Plan.md). The standing description of what the app sends, stores and logs is in the [Unity privacy review](../privacy/GeoStory-Unity-Privacy-Review.md).

## 1. Result in short

**Phase 3's indoor checks pass, and no stop rule has been triggered. The outdoor checks are not measured, so phase 3 is not passed as a whole.** The Unity app asks for a scene by itself when you enter a new square in walk mode, with the same limit of 20 automatic requests per run and the same memory of visited squares as the Flutter app. Revisits make no request. In every check made, the phone and the backend agreed on the number of requests, and no coordinate appeared in any log.

**Still open:** the 30 to 60 minute outdoor walk (battery, warmth, real GPS behaviour, weak-GPS flips and frame rate outdoors) and the log scan after it, both deferred by the owner, and the product decision about weak GPS (section 4). The owner's own code review of the location and network code is done and found nothing alarming.

What was built (branch `unity-3d-phase3`, folder `apps/mobile_ar`):

- **Walk rules in `GeoStory.Core`** (commit 6b493df): a square identity made from the rounded position, the visited-squares memory, the limit of 20, and the rule that a failed square is tried again. Tested, with values checked against the Flutter rule.
- **Walk loop and remembered scenes** (a67204b): a new square gets one automatic request, a visited square shows its remembered scene with no request, only one request runs at a time, and the GPS offset is no longer limited to 30 m.
- **Walk switch and messages** (26aed9f): shown in release builds too. Messages for the limit, a lost position, a refused permission, a background stop (shown on return) and a failed request.
- **Development-only crossing control** (8de74fb): "Move 150 m north" and "Real position", so walk mode can be tested indoors. It does nothing in a release build.
- **Edit Mode tests:** 238 pass from the command line (174 at the end of phase 2).

## 2. The checks

Test phone, Android, Unity 6000.6.11f1, development build over Tailscale or the home network. "Owner" means the project owner's own observation.

| Check | Pass rule | Result | Basis |
|---|---|---|---|
| Walk into a new square | One request, one new scene, read aloud, scenery changes | **Pass.** 3 new squares gave 3 `walk_new_square`, 3 requests with status 200 and 3 backend `scene_served` lines (AI, 3.0 to 3.6 seconds). A further 3 presses of the crossing control, 8 to 10 seconds apart, gave 3 requests. | Measured (app and backend logs) |
| Walk back to a visited square | No request, old scene returns | **Pass.** 3 revisits made no request and played the scene again at once. The counter held on revisits. Memory survives turning walk mode off and on, and the count restarts. | Measured |
| The limit | After 20 new squares a message appears and no request is sent. Off and on restarts the count | **Pass.** 20 automatic requests, then `walk_limit_reached` once and no request for the 21st square. Off and on restarted the count at 1, then 2. The owner confirmed the message text. This ran against the backend without the AI key (fallback scenes, no cost). | Measured; owner (text) |
| One request at a time | No two requests run together | **Pass.** 3 quick presses within 0.36 seconds gave 2 requests: the first, then only the latest. The middle square was never requested. | Measured |
| Background | Walk mode stops, a message explains it on return | **Pass.** `walk_stopped reason=background`, and the Flutter wording appears on return. | Measured; seen on the phone |
| Lost position or denied permission | A friendly message, no crash | **Pass for GPS off at the tap and for a refused permission** (owner confirmed). **Gap:** GPS dying in the middle of a walk was not tested as intended, because pulling the quick-settings shade pauses the app, so the stop was the background one. | Owner; gap stated |
| Backend stopped | A friendly message, the next position update tries again | **Pass, with a slow message.** The card shows "Could not reach the story server..." after the 30 second timeout. The count stays 0, and the retry happens at the next position update after a 10 second wait once the backend is back. | Measured; seen on the phone |
| Frame rate | 30 or better while walking with scenery | **Pass indoors:** 60 frames a second in walk mode with scenery, speech playing, after crossing squares. **Outdoors: not measured yet.** | Measured |
| GPS offset past 30 m | The old limit is gone for GPS | **Pass.** The readout showed 35 m north of the middle. | Measured |
| Release build | Walk mode can be switched on and shows a friendly message, the backend log gains no line | **Pass.** The switch is there, the development row is absent, the switch shows "This build has no story server...", and the backend log gained no line. | Measured; screenshot |
| 30 to 60 minute outdoor walk | Battery drop, warmth, number and timing of requests recorded | **Not measured yet.** The owner was ill. For comparison, phase 2 measured 5 % in 33 minutes and 2 % in 7 minutes. | |
| Request counts | Phone and backend agree | **Pass so far.** 22 requests on the phone and 22 on the backend in the limit test. No 429, no failures. | Measured |
| App size | Recorded | Release APK 21,539,732 bytes (phase 2 end: 21,521,136). Development APK 39,179,021 bytes. | Measured |

## 3. Privacy review (step 6)

Done on 3 December 2026 by reading the new code, checking the built apps, scanning the logs and watching one request on the wire. The standing description is in the [privacy review](../privacy/GeoStory-Unity-Privacy-Review.md). **Result: nothing has to change.** The owner has also reviewed the location and network code themselves, as the plan (section 6) asks, on 3 December 2026, and found nothing alarming. No details were recorded. The owner will add any finding to this note.

| Check | Result |
|---|---|
| Phone log | **Pass.** Every log call in the scripts writes an event name, a status code or a language code. Today's logs (316 and 235 lines) and the earlier ones (1,645 and 1,507 lines) hold no coordinate and no square identity. |
| Backend log | **Pass.** Log lines carry only event, level, status, source, duration, port and reason. The 41 saved lines hold no coordinate. The backend is unchanged since phase 2. |
| Permissions | **Pass, nothing new.** Release and development APK declare `INTERNET`, fine location and coarse location, plus Unity's internal receiver permission. No cleartext flag and no network-security config. Android adds `ACCESS_LOCAL_NETWORK` itself. |
| Analytics and packages | **Pass.** The package list and the Unity analytics, ads, purchasing, crash-reporting and insights settings are identical to the phase 2 merge. |
| What leaves the phone | **Pass.** One request is 63 bytes: latitude and longitude with 3 decimals, the language and the time of day. The headers are Unity's standard ones (host, user agent with the Unity and libcurl versions, accept, accept-encoding, content type and length, and the Unity version). Both Explore and the walk start sent this and nothing else. |
| Code review (by an agent) | **Pass.** A position leaves the location class only as a rounded position. Walk mode stops on pause. A release build refuses walk mode before any request. The development controls do nothing in a release build. Visited squares and positions are held in memory only. This does not replace the owner's own review, which is recorded above. |

Points found:

1. **The development build's engine logs device details at startup.** It writes the phone's network addresses and model, and announces itself on the local network (Unity's player connection). It happens in development builds only. **Checked in the release build on 3 December: the release build does not do this.** Its log for the whole process (339 lines, 28 from Unity) has no network address, no player-connection line and no coordinate. It still prints one engine line with the phone model and Android version, which the development build prints too. A model name is shared by every phone of that type and is not a device identifier, but AGENTS.md rule 2 is the owner's to interpret, so the owner decides if even that is acceptable. The owner accepted it for now on 3 December 2026, and it can be fixed later.
2. **A request already running when the app is paused still finishes and reads its scene aloud** (found by reading, not tested). It sends nothing new, because walk mode has already stopped.
3. **Choosing "approximate" in Android's location dialog probably shows "permission refused"** (not tested). The app asks for fine location only.

## 4. Findings and options

1. **Weak GPS near a square edge makes spurious squares.** Indoors, accuracy of 20 to 30 m caused three problems: two requests at the start of a walk after a cold first fix (twice), replayed visited scenes when readings flipped between two squares, and one request used early, so the limit came one press early. The Flutter app has no accuracy filter either. Options, a product decision for the owner: ignore readings worse than a set accuracy, or hold a new square for a short time before it counts. Measure outdoors, where accuracy is about 4 m, before proposing one.
2. **A stopped backend or no Tailscale shows "Finding your story..." for the whole 30 seconds** before the failure message. This is the existing Explore timeout. Changed on 3 December 2026: after 8 seconds the card now says the server is slow to answer. A phone with no connection at all already fails within a fraction of a second, with the "Could not reach" message (seen in the phone log). An offline check was tried and removed: it did not fire in the phone test, possibly because of the VPN, and it needed an extra permission. The 30 second limit itself is unchanged. It could be 20 seconds, because the backend gives up on the AI after 15, but that is the owner's call. Not yet checked on the phone.
3. **The 429 rate-limit message is the generic "story server had a problem".** Changed on 3 December 2026: it now says the server is busy and to wait a minute. Not yet checked on the phone.
4. **Tailscale had silently disconnected on the phone on 3 December.** Check it before a walk.
5. **Starting walk mode with GPS unavailable logs `walk_started` and then `walk_stopped reason=location` within one frame.** Cosmetic.
6. **Explore here in a release build says "Could not reach the story server. Check your connection",** which is misleading for a build that has no server. Noted, not changed.

## 5. Deferred and open

- The 30 to 60 minute outdoor walk (deferred by the owner on 3 December 2026): battery, warmth, automatic requests and their timing, weak-GPS flips outdoors, whether the limit of 20 is reached, outdoor frame rate.
- The log scan after the walk, on the phone and the backend.
## 6. Decisions and open points

**Decided by the owner (3 December 2026)**
1. The outdoor walk and its results are recorded later, when the walk is done.
2. Weak GPS near a square edge is dealt with after the walk, using the outdoor numbers.
3. Friendlier messages are to be made, and each failure message is shown as soon as the failure is noted, not after the 30-second wait. The rate-limit (429) message is included. This is a code change, to be done with the owner's approval first.
4. The engine's model and Android version line in the release build's log is acceptable for now. It can be fixed later.

**Open**
5. Release build hosting. The release build can now take an `https://` address at build time (added 3 December 2026, see the [privacy review](../privacy/GeoStory-Unity-Privacy-Review.md), open point 5). Which host it points at is still undecided. Proposed: Azure Container Apps in Sweden Central, served over HTTPS. Alternatives are on-premises and hybrid, compared in the [release host options](../release/GeoStory-Release-Host-Options.md). The AI provider is a separate decision.
6. Possible later: an offline check. A check for "the phone has no connection" could give a more specific message than "Could not reach the story server". The first try used Android's connectivity state through Unity. It did not fire in the phone test (possibly because of the Tailscale VPN) and it made Unity add the `ACCESS_NETWORK_STATE` permission, so it was removed. If it is wanted later: decide on the permission first (the owner's call), then try again on a phone with and without a VPN, and consider using a request that fails at once as the signal instead. Not planned now.

Before phase 4 starts, the camera privacy review is needed (Unity plan, section 6), and the app's privacy review must be repeated.
