# GeoStory: Unity spike plan

**Status:** the spike is done (steps 0 to 7, 2 December 2026) and passes. The result, the measurements and a recommendation are in the [findings](GeoStory-Unity-Spike-Findings.md). The owner's decisions are recorded in section 8, and the Unity project is in `apps/mobile_ar`.

This is the detailed plan for phase 1 of the [Unity plan](GeoStory-Unity-Plan.md). A spike is a small, time-limited experiment. Its job is to answer one question cheaply, not to build a product.

> **The question:** can Unity show a simple 3D version of a GeoStory square on our test phone, turn it with the phone's direction, and let us walk through it smoothly, at an acceptable cost in effort, app size and battery?

---

## 1. Assumptions

The owner has confirmed these (section 8).

| Assumption | Why |
|---|---|
| Unity is a **separate app** (option A in the Unity plan), not embedded in the Flutter app | Simplest, and nothing in the Flutter app is put at risk |
| **Android only**, tested on the same phone as the Flutter app | Same wireless debugging setup |
| The spike uses **Unity's built-in shapes** (cubes, cylinders, cones) with plain colours, no downloaded 3D assets. Real designs come later | No asset licences to check, and it shows the engine, not the art |
| The spike is **hard-coded**: no backend and no speech | Keeps it small. These come in later phases |

## 2. What the spike builds

One scene that matches the lakeside setting of the Flutter look-around view:
- a sky, a ground, hills on the horizon, a lake, and a few cottages and pine trees made from simple shapes;
- objects placed by compass direction and distance from the middle of the square, with the horizon 50 m away. These are the same numbers the Flutter view uses, so the two apps can be compared side by side;
- the view turns with the phone's direction;
- **real GPS:** as you walk outdoors, the view moves with you inside the square, as in the Flutter app. Only the offset from the middle of the square is used, and it stays in memory;
- four on-screen buttons, **Step 10 m north / east / south / west**, for testing indoors, where GPS is too inaccurate. They work like the debug buttons in the Flutter app: they move you 10 m, up to 30 m from the middle, and the view glides to the new place. After the first step the real position is ignored, and a **Use GPS** button hands control back to it.

**Not in the spike:** the backend, scene text, speech, walk mode (a new scene when you enter a new square), AR and the camera, iOS, and real art.

## 3. Before starting: approvals and checks

All of these were settled before the spike started.

1. **Unity Hub and the Unity Editor** with Android build support, using the current long-term-support release. The owner installs them manually and gives the paths when needed. The download is large (several GB), so check the free disk space.
2. **Unity's licence terms.** Decided by the owner: the project uses Unity's free personal plan, for a demonstration and then as an individual hobby project, not for commercial use. The owner must re-check the current terms before any commercial or business use, because Unity's plans and limits change. The accommodation business must not use the spike or its output under this licence.
3. **Branch and folder.** Decided: the branch is `unity-3d-poc`, created from `graphical-poc`, and the Unity project goes in `apps/mobile_ar`. This matches the Flutter app's folder, `mobile_2d`. The architecture plan now uses the same folder name, `apps/mobile_ar`.
4. **Android tools.** Unity can use the Android tools that are already installed, or bring its own. I would point it to the existing ones where possible, to avoid two copies.

## 4. Steps

Sizes are rough. One session means one working sitting, like the ones we have had. The limit is 4 sessions (section 7).

| Step | What | Done when | Size |
|---|---|---|---|
| **0. Decide** | The owner answers section 8 and checks the licence | Done: the answers and the licence are written down | Short |
| **1. Hello world** | Install Unity, create the project, build an empty scene and run it on the phone over wireless debugging | A coloured scene runs on the phone | 1 session |
| **2. Privacy set-up** | Add the right `.gitignore` for Unity, remove any analytics or advertising packages from the project template, and check the permissions in the built app | Section 6 checks pass for the empty project | Short |
| **3. The lakeside square** | Build the scene from simple shapes, with objects placed from direction and distance | The scene looks right when you turn the view with the editor's tools | 1 session |
| **4. Turn with the phone** | Read the phone's direction sensors and turn the camera | The view follows you as you turn around | 1 session |
| **5. Step buttons and glide** | Add the four buttons, the 30 m limit and the gliding movement | Objects ahead get bigger and lower on the screen as you step towards them | Short |
| **6. Real GPS** | Read the position while the app is open, keep only the offset inside the square, and move the view with it | Walking outdoors moves the objects as in the Flutter app | Short to 1 session |
| **7. Measure** | Fill in the table in section 5 on the phone | Every row has a number or a yes or no | Short |
| **8. Report** | Write a short findings note and update phase 1 of the Unity plan | You can decide on phase 2 | Short |

**Done:** steps 0 to 7 are done, and step 8 is the [findings](GeoStory-Unity-Spike-Findings.md) note.

Total: about 4 sessions, which is the limit, so there is little room for trouble. Most of the unknown risk is in steps 1 and 4. If time runs short, real GPS (step 6) is the first thing to leave out, and the report says so.

## 5. How we know whether it worked

Everything is checked on the phone, so you can see each result yourself.

| Check | Pass | What it tells us |
|---|---|---|
| Builds and runs on the phone | No crash in 5 minutes of use | The toolchain works for us |
| Frame rate while turning and stepping | Steady at 30 frames a second or better | 3D is practical on this phone |
| Direction | Facing a known direction (for example north on a compass app) gives about the same view as in the Flutter app | The sensor reading is trustworthy |
| Walking with the step buttons | Stepping towards an object makes it grow and move lower on the screen, and passing it moves it sideways | The movement idea carries over |
| Walking outdoors with real GPS | Walking 15 to 20 m towards an object moves it as in the Flutter app, with no wild jumps | Real GPS works in Unity |
| App size | Recorded. We then compare it with the Flutter app | The cost of adding Unity |
| Heat and battery | After 10 minutes of use, battery drop and how warm the phone is, recorded | Whether it is fine for a walk of 30 to 60 minutes |
| Build time | Time for a first build and for a small change, recorded | How slow the daily work will be |
| Effort | Notes on what was hard or surprising | How realistic the later phases are |

## 6. Privacy and security checks

These repeat the checklist in the Unity plan, for the spike.

- **No analytics, advertising or tracking.** Check the project's package list and Unity's service settings, and remove or turn off anything of that kind that the template adds.
  - **Crash reporting and engine insights stay off.** They send data to Unity's servers. Turning either on needs the owner's approval first. Logs stay local (the Unity console and Android's `logcat`) and never contain location, only event names, status codes and timings.
  - **Known leftover, acknowledged by the owner:** the template includes the `unityanalytics` module. Unity Analytics, Ads, Purchasing, Crash Reporting and Engine Insights are all switched off in `UnityConnectSettings.asset`. The module may remain in the project and the build. Before the first build is shared, check whether its code is in the APK, and record the result in the findings note.
- **No camera.** The spike does not use it.
- **Location:** ask only for "while using the app" permission, never background location. Read the position only while the app is open, and cancel it when the app goes to the background. Keep only the offset inside the square, in memory. Raw coordinates are never stored, logged or sent, and the spike sends nothing anywhere.
- **Permissions:** after building, read the merged Android manifest. It should hold only the location permission and nothing else the spike does not need. No internet permission is needed in a release build, because the spike makes no network calls.
- **No keys or secrets** in the project.
- **Git:** never commit Unity's generated folders (`Library`, `Temp`, `Obj`, `Logs`, `UserSettings`) or build outputs. They are large and machine-specific.
- **Licences:** keep a list of every package and asset used. For the spike it should hold only Unity itself and its standard packages.
- **Review:** reading the position is location handling, so a person reviews it before it is merged.

## 7. Stop rules

The spike stops after **4 sessions**, whatever the result. Stop and report earlier if:
- step 1 (hello world on the phone) is not working after 2 sessions;
- the frame rate stays below 30 on a scene this simple;
- the licence does not allow our use;
- the spike needs a paid asset, a tracking package or a permission we have not approved.

Stopping is a valid result. It would tell us that Unity is not right for us now, which is what a spike is for.

## 8. Decisions (owner, 2 December 2026)

1. **Separate app, Android only, for now.**
2. **Simple shapes first, designs later.**
3. **Stop after 4 sessions.**
4. **Real GPS is part of phase 1**, not a stretch goal, with the privacy rules in section 6.
5. **Branch** `unity-3d-poc`, created from `graphical-poc`. **Folder** `apps/mobile_ar`.
6. **Install:** the owner installs Unity Hub and the Editor manually, and gives the paths when needed.

**Licence:** Unity's free personal plan, for a demonstration and then an individual hobby project, not commercial use (section 3, item 2).

## 9. What comes after

If the spike passes, phase 2 of the Unity plan connects the app to the scene API, with the same privacy rules as the Flutter app. If it fails, the 2.5D view in the Flutter app stays as it is, and nothing has been lost except the spike's time.
