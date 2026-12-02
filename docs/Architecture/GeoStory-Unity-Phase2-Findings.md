# GeoStory: Unity phase 2 findings

**Status:** phase 2 is done (steps 0 to 7 of the [phase 2 plan](GeoStory-Unity-Phase2-Plan.md), 2 December 2026). This note is the report (step 7). The owner decides on phase 3 of the [Unity plan](GeoStory-Unity-Plan.md). How to build and run the app is in the [build guide](../Developer/GeoStory-Unity-Build-Guide.md).

## 1. Result in short

**Phase 2 passes, with two limits.** The Unity app now asks the real scene API for a scene for the player's rounded position, shows the title and text, reads the text aloud in English and Finnish, and draws the matching setting from simple shapes. It ran at 60 frames a second on every setting, sent no coordinates anywhere that could be found in the phone's log, and the release build declares only location and internet. No stop rule was triggered.

The two limits:

1. **The walks were shorter than planned.** The plan asked for one 30 to 60 minute outdoor walk. There were two walks, of about 13 and about 5 to 7 minutes, and the first one ran with the AI key expired, so it only showed fallback scenes. The battery and heat figures are therefore thin (section 2).
2. **A release build cannot reach a backend, by design.** It gets no address, so it makes no network calls. Where the backend lives, and how a release build finds it, is still undecided (section 7).

What was built (branch `unity-3d-phase2`, folder `apps/mobile_ar`):

- **Shared rules in one tested place.** Rounding to 3 decimals, the offset maths, the 30 m limit, the time-of-day label, reading the `setting` id, the checks on a scene, the speech rules, the six layouts and the backend address rules are plain classes with no Unity code (`GeoStory.Core`). 174 Edit Mode tests cover them, and they run from the command line.
- **Scene client.** `POST /scene` with the rounded position, language and time of day. A 30 second timeout. Every failure becomes a fixed message. The network code accepts only a position that has been through the rounding, so a raw coordinate cannot reach it.
- **Explore flow and interface.** An "Explore here" button with a loading state and one request at a time, and a card with the title and text. It is drawn with Unity's built-in UI Toolkit. A development build also shows a readout, the four step buttons, a Middle button, "Use GPS" and a setting picker.
- **Speech.** Android's built-in text-to-speech through Unity's Java bridge, with no package, in English (`en-US`) and Finnish (`fi-FI`) like the Flutter app. It stops on a new Explore and when the app goes to the background.
- **Six settings.** Lakeside village, pine forest, stone harbour, windmill meadow, lookout hill and village square, plus a plain view for an unknown id. They are built from simple shapes with the same objects, counts, directions and distances as the Flutter look-around view. The arrangement is seeded from the rounded square with the Flutter app's tile seed. The random numbers are not Dart's, so a square is not arranged exactly as in Flutter.
- **Remembered backend address** in development builds, so a walk away from the PC survives closing the app.

## 2. The checks

Test phone, Android, Unity 6000.6.11f1. "Owner" means the project owner's own observation on the phone.

| Check | Pass rule | Result | Basis |
|---|---|---|---|
| A scene from the real backend | Title and text within 10 seconds, no crash | **Pass.** The backend answered with a fresh AI scene in 2.8, 3.3 and 4.2 seconds, and from its cache in under 1 millisecond. The app showed the scene and spoke it every time. It also worked over mobile data, through Tailscale, with Wi-Fi off. | Measured (the backend's log); mobile data confirmed by the owner |
| Failure handling | A fixed message, no blank screen, no crash | **Pass.** With the backend stopped the app shows "Could not reach the story server" after the 30 second timeout. With the AI key expired the backend served its fixed fallback scene 26 times in a row and the app showed it. A rate-limited request (HTTP 429) shows "The story server had a problem". No crash in any run. | Measured (app and backend logs) and seen on the phone |
| Speech | Read aloud in English and Finnish | **Pass.** English and Finnish were both heard. A new Explore cuts the old speech off, and sending the app home stops it. How it sounds was judged by ear. | Owner (sound); measured (the audio track starts and stops) |
| Six settings | Each recognisable, at 30 frames a second or better | **Pass.** All six and the plain view read 60 frames a second, including the meadow with its 70 flowers. The owner found all of them "okay" for now. Not compared side by side with Flutter in a structured way, and every direction was not checked. | Measured (the app's readout); owner |
| Rounding | The tests pass, and the log holds no coordinates | **Pass.** 174 Edit Mode tests pass. Across two walks the phone's log held 13,474 and 4,065 lines from the app, and none held a position. The backend's log holds events, sources and timings only. | Measured |
| Permissions | Location and internet only | **Pass.** The release and the development APK declare `INTERNET`, `ACCESS_FINE_LOCATION` and `ACCESS_COARSE_LOCATION`, plus Unity's own internal receiver permission. No cleartext flag and no network-security config. Android's package listing also shows `ACCESS_LOCAL_NETWORK`, which is not in the manifest and which Android adds itself (decision 1 in the plan). | Measured (`aapt`) |
| Plain HTTP | A release build refuses `http://` | **Pass.** A release build gets no address at all. Launched with `http://` and with an address stored by the development build, it showed "Could not reach the story server", and the backend's log gained no line. The refusal rule is also unit-tested. | Measured on the phone |
| Heat and battery | After 30 to 60 minutes outdoors | **Not met as planned.** Walk 1: about 13 minutes outdoors, battery 50 % to 45 % over 33 minutes in all. Walk 2: about 5 to 7 minutes, 45 % to 43 % in 7 minutes. The owner said the phone felt no warmer than usual. The temperatures read at home afterwards (25.6 °C and 21.7 °C) are not end-of-walk figures. | Measured (battery); owner (warmth) |
| App size and build time | Recorded, compared with the spike | **Release APK 21,521,136 bytes**, against 16,330,792 for the spike, so 5.2 MB more. About 4.4 MB of that came from Unity's UI toolkit in step 3, and everything else together (scene client, speech, six settings) added under 1 MB. The development APK is 39,179,021 bytes. A release build took **88 seconds** from the command to the finished file, including starting Unity. The spike's repeat builds took 46 to 55 seconds, and a full Flutter release build 88. | Measured |
| Effort | Notes | See section 5. | |

## 3. Privacy and security checks

| Rule | Result |
|---|---|
| Rounding in one place | Done. `PositionRounding` is the only way to make a `RoundedPosition`, and the network code accepts nothing else. The backend rounds again. Tests cover rounding and the rejection of invalid values. |
| Raw coordinates | The app no longer keeps a raw first position at all. Since decision 8 it works out where you stand from the live reading and the middle of the rounded square, and keeps only that offset, in memory. It is never stored, logged, shown or sent. The arrangement seed comes only from the rounded square. |
| Logs | Event names, status codes and the speech language only. The app never logs the request, the answer or the text. Checked on the phone's log after both walks, and on the backend's. |
| Internet permission | Used for the scene API only. A release build makes no calls. A development build calls only the address it was given. |
| Plain HTTP | Development builds only, through Unity's `DevelopmentOnly` setting and a second check in the app's own code. |
| Keys and secrets | None in the app. The AI key lives only in the backend, in `services/scene_api/.env`, which Git ignores and does not track. It expired during the work and was replaced. It was never printed or shown, and the backend was started from the file without copying it. |
| AI output is untrusted | The backend validates it, and the app checks lengths again and falls back to a plain view if the `setting` id is unknown. Speech takes only English or Finnish and refuses blank or over-long text. |
| Location only while open | Kept from the spike. The location service stops when the app goes to the background. |
| Camera, background location | None. |
| Packages | None added. The package list is unchanged since the spike. Speech, the interface and the scene client use only what is built into Unity. |
| Third-party tools | Tailscale was installed by the owner on the PC and the phone so the phone could reach the backend away from Wi-Fi. It is not part of the app. It keeps the link between the owner's own two devices, and nothing is published to the internet. Check its current terms before wider use. |
| Licence | Unchanged from the spike: Unity's free personal plan, not for commercial use. |
| Review | The change reads the position and sends the rounded position to a server. It is location handling and network code, so **a person must review it before the branch is merged.** It has not been merged. |

## 4. Decisions made

All of section 7 of the phase 2 plan is now decided or noted: the internet permission, speech, the interface, the setting picker, the branch and the middle of the square were decided during the work. **Decision 4:** simple shapes for all six settings, accepted on 2 December 2026. The owner will think about better environment models as the work goes on. **Decision 6:** the session limit of 5 is open. The number of sittings was not tracked, so the owner needs to say whether the limit was exceeded. If it was, this report is also the stop-rule report the plan asks for.

## 5. Effort notes: what was hard or surprising

- **Wireless debugging dropped again,** far more often than anything in Unity. Builds and installs were repeated several times because the phone had dropped between the two, and at least one test, of the release build, was run against the old development build and had to be thrown away and redone. After that, every test first checks that the right build is installed (the development build carries a `DEBUGGABLE` flag in Android's package listing).
- **Unity's built-in meshes are twice the size.** The sphere and cylinder files are double the size of the old primitives, so everything came out too big, and the plane faced away so the ground was missing. The scenery now makes its own cube, sphere, cylinder and ground, at known sizes. This also removed a `SphereCollider` error that every sphere logged.
- **The app reads the phone's language once, at start-up.** After changing the phone's language, the app must be restarted, or it speaks the old one.
- **An expired AI key looked like "only two stories".** The backend answered `ai_http_401` 26 times and served its fixed fallback scene. The app handled it safely, so nothing looked broken, which is exactly why the backend's log was the place to look. The setting varies with the position, not with the AI, so the scenery still changed while the text did not.
- **The backend does not read `.env` by itself.** It only uses the environment. `node --env-file=.env src/server.js` starts it from the file without printing the key. The existing Android POC guide wording suggests the file is read automatically, which is not the case.
- **Walking away from Wi-Fi needed a private link.** Tailscale gave the PC a private address the phone could reach over mobile data, with no router port opened. A development build now remembers the address, so closing the app does not lose it.
- **Pressing Explore quickly hits the backend's rate limit** (4 a minute for the walks, 10 by default). The message for it is correct but not friendly.
- **The AI repeats itself.** It gave "Lanterns on the Lake" again for different squares. That is a prompt-variety question for the backend, outside this phase.
- **Shared rules and tests paid off.** Moving the logic out of the scene scripts first made the later steps small and safe. The test count went 119, 135, 168, 174, and the tests caught several mistakes before the phone did.

## 6. What this does not tell us

- **A real 30 to 60 minute walk.** Heat and battery are only known for short walks, and the heat figure rests on the owner's feel. A longer walk with the GPS working hard is still the right test.
- **Real AI stories on a long walk.** Walk 2 had real AI, but it was short, and ten of its fourteen scenes came from the cache.
- **Finnish was tried on one scene.** The Finnish voice and text worked once. It was not tried across several squares or settings.
- **The scenery from every direction.** Each setting was seen from the directions the phone happened to face, and then by the owner. Lighthouse, lookout tower and clock tower were not examined closely.
- **Parity with the Flutter app** in distances and sizes was judged by eye, not measured. The arrangement of a square is not the same as in Flutter, because the random numbers differ.
- **Walk mode.** Crossing into a new square without pressing Explore keeps the old scenery, and the view jumps because its middle moves to the new square. This is expected until phase 3.
- **A hosted backend and HTTPS.** Nothing here tests a release build talking to an online backend.
- **One unexplained failure.** The first launch after one install showed "Could not reach the story server" twice, with no log line. It did not happen again in later runs, and the cause is not known.
- **One phone only,** and one Android version.
- **The number of sessions** against the limit of 5 (decision 6).

## 7. Recommendation

Go ahead with **phase 3** (walk mode: a new scene when you enter a new square, the 20-request limit per run, and memory of visited squares), with these conditions:

1. **Do the long walk** (30 to 60 minutes) early in phase 3, with the AI working, and record battery and heat. Walk mode will also show how it behaves when scenes arrive on their own.
2. **Decide where the backend lives** before any release build is meant to talk to it: the hosting place and region, HTTPS, and how a release build is given its address. AGENTS.md section 10 makes this the owner's decision.
3. **Get a person to review** the location and network code before merging the branch. Merging the spike and phase 2 branches is a separate decision.
4. **Make the rate-limit message friendlier,** and decide whether walk mode's own 20-request limit should replace what the backend's limit does.
5. **Ask the backend owner to look at prompt variety,** since the AI repeats titles, and at whether the fallback scene should vary a little by setting.
6. **Keep the development controls development-only,** and the release build free of any backend address.
7. **Think about better environment models** at the owner's pace, using the [world generation review](GeoStory-Unity-World-Generation-Review.md), and check licences and prices again before any business use.
