# GeoStory: Unity phase 4, step 1 findings (first AR view)

**Status:** written 3 December 2026 after the first checks on the owner's phone. The AR view exists in **development builds only**. Release builds contain no AR (section 4). The camera rules are in the [camera privacy review](../privacy/GeoStory-Unity-Camera-Privacy-Review.md), and the rules for AR in AGENTS.md section 11. This step is not a pass or fail of phase 4. It shows whether AR runs on the phone and what is still open.

## 1. Result in short

**The AR view works on the phone.** After a plain explanation and Android's own camera dialog, the camera picture is shown on the screen, ARCore finds surfaces, one blue sheet is drawn on the surface under the middle of the screen, and a tap puts a small cube on it. **Back** returns to the story view (the log shows `ar_closed`, and the AR view could be opened again). Nothing from the camera is recorded, saved, sent or logged by the app's own code.

What works and what does not (owner's phone, a OnePlus with Android 17 and Google Play Services for AR 1.58):
- **Floors and tables:** the sheet stays steady once ARCore is tracking.
- **Walls:** hit and miss. On a flat wallpaper that is printed like bricks, ARCore mostly lost tracking and found no wall (section 6).
- **Tracking resets:** ARCore sometimes loses tracking completely and starts a new map. Objects placed before the reset jump or are lost. This went from 7 resets in 2 minutes to 3 in 4 minutes after the AR view stopped the story view's sensors and GPS (section 6).
- **Frame rate:** a constant 30 frames a second. This is ARCore's camera rate, which AR Foundation matches, and not a performance problem.

**Still open** (section 8): the AR view is not yet joined to the story scenes, the pause and camera-refused cases were not tried on the phone, and it was not looked at whether the compass and GPS in the story view start again after coming back from AR, ARCore's own network traffic was not measured, and the release decision.

## 2. What was built

Branch `unity-3d-phase4-AR` (from `unity-3d-phase3`), folder `apps/mobile_ar`.

- **A separate AR scene** (`Ar`), built by `LakesideBuild` with the Lakeside scene. The camera, the ARCore session and all tracking parts are saved **switched off**. They are switched on only after the user has read the explanation and allowed the camera, and switched off again when the view stops.
- **`ArViewSession`, `ArMessages`** in `GeoStory.Core` (plain C#, no engine references, 12 Edit Mode tests): the stages (explanation, asking the camera, starting, searching, ready, stopped), when the camera may be on, one object at a time, and the fixed texts. The explanation is the owner's approved text 9.1.
- **`ArController`, `ArUi`:** the camera permission request, starting and stopping the XR system, surface finding, the tap to place, and the interface. The XR system is started here and not at app start-up, so the camera cannot come on before the user has allowed it.
- **`ArSetup` (editor):** makes the project's AR settings from code: ARCore "Optional", XR not started at start-up, the ARCore loader on for development builds and off for release builds.
- **An "AR view" button** in the development controls of the story view. Opening AR stops walk mode and the speech first. In AR the view stops the story view's gyroscope, compass and GPS, and the story view starts them again when it is loaded.
- Edit Mode tests: **264 pass** (252 before, 12 new).

## 3. Packages

All were approved by the owner in AGENTS.md section 11 (item 5 for the AR packages, item 8 for the helpers Unity resolves). These are the versions Unity resolved on 3 December 2026.

| Package | Version | Kind |
|---|---|---|
| AR Foundation | 6.7.1 | approved (item 5) |
| ARCore XR Plug-in | 6.7.1 | approved (item 5) |
| XR Plug-in Management | 4.7.0 | helper (item 8) |
| XR Core Utils | 2.6.0 | helper (item 8) |
| Input System | 1.20.1 | helper (item 8). It is installed, but the project's input handling is still the old Input Manager, so GPS, compass and gyroscope are unaffected |
| XR Legacy Input Helpers | 3.0.1 | helper (item 8) |
| ugui 2.6.0, mathematics 1.4.0, editor coroutines 6.6.0 | built into Unity 6 | helpers |

Google Play Services for AR is not a package: it is an app on the phone (version 1.58 on the test phone) that ARCore uses, and AR Foundation offers to install or update it when it is missing. ARCore Extensions (Geospatial, Cloud Anchors) is **not** installed, as AGENTS.md item 5 asks.

## 4. Permissions and the release build

| | Development APK | Release APK |
|---|---|---|
| INTERNET, ACCESS_NETWORK_STATE, FINE and COARSE location | yes | yes |
| **CAMERA** | **yes** (added by the ARCore plug-in) | **no** |
| ARCore entries in the manifest (`com.google.ar.core`, set to "optional") | yes | **no** |
| ARCore native library, AR scene, AR button | yes | **no** |
| Size | 39 MB | 26 MB |

- **ARCore is "Optional"**, so the app installs on phones without ARCore. No required AR feature is declared.
- **`DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`** appears in both APKs. The manifest merge report shows it comes from the Android support library `androidx.core 1.9.0`, which Unity's Android activity pulls in. It is private to the app (signature level) and is not something the user is asked about. It is not caused by AR.
- A 147-byte `UnitySubsystemsManifest.json` for ARCore remains in the release APK. It is a list of names, with no code and no permission.
- **The release APK has no camera and no ARCore data collection.** The AR code is still compiled in, but nothing can reach it: no scene, no loader, no button, no permission, and `OpenAr()` refuses to run outside a development build.
- Unity adds `unityplayer.SkipPermissionsDialog` with ARCore, which stops Unity's own start-up permission dialog. The app's GPS still asks for its permission by itself, as before.

## 5. The checks of the camera review (section 7 there)

| Check | Result |
|---|---|
| Manifest: CAMERA and each ARCore entry explained, no microphone, no storage | Done (section 4). No microphone, storage or background-location entry |
| No capture code | Done by code search. The app scripts contain no screenshot, pixel read, image encoding, file write, player-prefs, camera-image (CPU image) or recording call. ARCore Recording and Playback is not used. The camera picture is drawn by AR Foundation's camera background and the app never touches it |
| Network traffic: the scene API request is the only request the app code makes | By code: the AR scripts do not reference the network code at all, and the AR scene has no scene client. **The traffic itself was not measured** (no wire check or proxy). ARCore's own traffic is Google's and is not measured |
| Foreground only | By code: the view stops when the app is paused (`ar_paused`) and the parts are switched off. **Not tried on the phone** |
| Refusal works | By code and by the 12 tests (a refused camera stops the view with a friendly message and the story view still works). **Not tried on the phone**, because the permission was granted in the first run |
| Logs: event names only | The app's own AR log lines are event names only: `ar_opening`, `ar_opened`, `ar_camera_granted`, `ar_object_placed`, `ar_cleared`, `ar_closed`, and `ar_paused`, `ar_unsupported`, `ar_start_failed`, `ar_camera_refused` in the other cases. In the last phone run, 260 lines from the app (Unity and Unity-ARCore tags) were scanned, with the device addresses removed. The 26 lines with long decimal numbers are the engine's sensor specification and timing lines. **No coordinates and nothing from the camera**. The engine's sensor-name lines are in the same class as the model line the owner already accepted for development builds |
| ARCore features | Tracking, horizontal and vertical plane detection and ray casts only. Cloud Anchors off (the default), Geospatial not installed, Recording not used. Planes are drawn only for the surface under the middle of the screen |
| Notice to testers | The explanation (text 9.1, approved 3 December 2026) is shown in the app before Android's camera dialog. The tester note (text 9.2) is **not yet given out** |
| Which builds | Development builds only. Release builds contain no AR |

ARCore's own collection of device and usage data (Google account or device identifiers, diagnostics, API usage) is accepted by the owner for AR development (AGENTS.md section 11, item 2). The phone log shows ARCore's analytics component starting (`ARCore.Analytics`) and a warning that no Google AR API key was found, which is expected, because no Google Cloud key is used.

## 6. Findings from the phone

1. **The first build's blue sheet flew out of sight.** The camera in the app did not follow the phone, so surfaces fixed in the world seemed to swing away. The log showed ARCore's session was running and tapping placed objects. Changing the pose driver to AR Foundation's own `ARPoseDriver` fixed most of it. It is marked obsolete in AR Foundation 6.7 in favour of the Input System one. Unity prints a harmless warning about that. Using the Input System driver means switching the project's input handling to include the new Input System, which is a project setting for the owner to decide, and it is not needed now.
2. **Blue sheets piled up.** ARCore keeps several overlapping planes, and more after it loses tracking. They were drawn together. Now only the plane under the middle of the screen is drawn, and the owner confirmed that one sheet shows.
3. **The story view's sensors and GPS ran during AR.** They are not switched off by a scene change. The gyroscope was running at 120 updates a second, and the GPS ran for no reason. ARCore's log had "IMU data too old" lines and often reset its map. The AR view now stops them. Resets fell from 7 in 2 minutes to 3 in 4 minutes. The two runs were not identical, so this is an improvement and not a measured effect.
4. **Walls.** Vertical detection was switched on after the owner asked whether walls work. On the owner's flat, printed-brick wallpaper, ARCore was "not tracking" for most of the last 2 minutes, and without tracking it makes no planes. A repeating pattern gives it ambiguous points, and a flat wall gives it no depth from movement. This is a known hard case and not a code fault. A textured, non-repeating wall (a bookshelf, a poster) was not tried. The owner decided to look at walls later, if they cause trouble.
5. **30 frames a second** is ARCore's camera rate. It is not a performance problem.
6. **Outdoors** was not tried. ARCore needs texture on the ground (grass, gravel, paving, a wooden pier) and does poorly on water, shiny or very plain surfaces and in glare. It does not know where on Earth it is, so a story object cannot be placed "at the pier" by ARCore alone. The story's rounded GPS position stays the way to know the place.

## 7. Decisions made in this step (owner, 3 December 2026)

- Branch `unity-3d-phase4-AR`, built from `unity-3d-phase3`.
- The AR view is reachable in development builds only.
- Text 9.1 (the explanation before the camera permission) is approved as written.
- Phase 4 gets the same limit as phase 3: 6 sessions.
- Only the blue sheet that is aimed at is drawn.
- Vertical surfaces are detected as well as horizontal ones.
- The AR code stays in the project so AR can be enabled in release builds if the proof of concept succeeds (section 9).

## 8. Open points and what comes next

1. **Join AR and the story.** The next step I suggest: "Explore here" inside the AR view asks the scene API as it does today (the same rounded position, language and time of day), and shows the story scene's scenery as a small model on the surface you aimed at, with the story text spoken as today. Nothing from the camera goes anywhere. This is the first test of whether AR is worth continuing.
2. **Try on the phone:** pause (home button during AR), a refused camera (Settings, Apps, GeoStory AR, Permissions), and the compass look-around and GPS in the story view after **Back**. Then read the log.
3. **Measure ARCore's network traffic** with the AR view open, and list it.
4. **Walls** and **outdoor ground**, when they matter.
5. **The Input System pose driver** instead of the obsolete one, if the owner wants to change the project's input handling.
6. **Tracking resets:** make placed objects survive them, or tell the user that tracking was lost.
7. **Tester note (text 9.2)** to give out with the test build.
8. **Review again after phase 4**, as the camera review requires, and read Google's pages again at that time.
9. A **backend log line for rate-limited requests** and the other phase 3 leftovers are unchanged.

## 9. How to turn AR on in release builds later

This needs the owner's decision first: a release build would then carry the camera permission and Google's ARCore, and guests, who may include minors, could install it. AGENTS.md section 11 limits the Google exception to builds for named internal testers, and the camera review asks for a data protection impact assessment (DPIA) and consent wording before guest builds.

If the decision is yes, the code change is small:
1. In `LakesideBuild.BuildApk`, make `withAr` true for every build, so the AR scene and the ARCore loader are in the release build.
2. In `GameUi`, show the "AR view" button in release builds too (it sits inside the `development` block), and remove the `Debug.isDebugBuild` check in `ExploreController.OpenAr`.
3. Build the release APK and repeat the checks of section 5 and the release manifest check of section 4. The CAMERA permission and the ARCore entries will then be in the release manifest, and the camera review and the [Unity privacy review](../privacy/GeoStory-Unity-Privacy-Review.md) must be updated with the new permission.
4. Make sure the explanation (text 9.1) and a clear notice are shown to guests, and that the app still works fully without AR on phones that do not support it or when the camera is refused.
