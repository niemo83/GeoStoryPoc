# GeoStory: Unity plan (3D and AR)

**Status:** phase 1 (the spike) is done and passes, see the [findings](GeoStory-Unity-Spike-Findings.md). Phase 2 (the scene API) is done and passes with two limits, see the [phase 2 findings](GeoStory-Unity-Phase2-Findings.md). Phase 3 (walk mode) is built and its indoor checks pass. Its outdoor walk is not measured yet, because the owner deferred it, so phase 3 is not passed as a whole, see the [phase 3 findings](GeoStory-Unity-Phase3-Findings.md). Phase 4 (AR) has started: its first step, a camera view with one placed object in development builds, works on the phone, see the [phase 4, step 1 findings](GeoStory-Unity-Phase4-Step1-Findings.md).

This plan describes how to add real 3D and, later, AR to GeoStory with the least risk. It builds on the [architecture plan](GeoStory-Architecture.md), which already names Unity for AR (`apps/mobile_ar`), and on the [Android POC guide](../Developer/GeoStory-Android-POC.md), section 12.

---

## 1. Why Unity, and why not yet

The Flutter app already has a drawn map and a 2.5D look-around view. A real 3D world that you walk through, and AR with the phone's camera, need a game engine. Unity is the engine the architecture plan chose. It is a big step (a new toolchain, new skills, new assets), so this plan starts with a small spike and decides on the rest from what it shows.

## 2. Scope

| In scope | Not in scope (for now) |
|---|---|
| Android first | iOS |
| A 3D scene of the current square, chosen by the `setting` id | Multiplayer |
| Turning the view with the phone's direction | Real map tiles |
| Later: AR with the camera | Background location tracking |
| The existing scene API, unchanged | New AI features |

## 3. What stays the same

- **Backend:** the scene API and its response, including the `setting` id, do not change. Unity is another client of it.
- **Privacy rules:** only positions rounded to 3 decimals are used; raw GPS never leaves the phone; the app never calls the AI directly; AI output stays untrusted and validated.
- **Flutter app:** it stays the main app until the Unity version matches it.

## 4. How Unity fits with the Flutter app

| Option | What it means | Assessment |
|---|---|---|
| **A. Separate Unity app** (`apps/mobile_ar`) | A second app. Unity and Flutter share only the backend. | Simplest. Matches the architecture plan. **Recommended for the spike.** |
| **B. Unity inside the Flutter app** | One app, with Unity embedded as a library. | One install for users, but harder builds, updates and testing. Decide after the spike. |
| **C. Flutter app opens the Unity app** | The two apps hand over to each other. | A workaround, not a design. Not recommended. |

## 5. Phases

| Phase | Goal | Done when |
|---|---|---|
| **0. Decide** | The owner answers the questions in section 9 and approves the dependencies in section 7. | The answers are written down. |
| **1. Spike** | A Unity project builds and runs on the test phone. It shows one hard-coded 3D setting (the lakeside village, simple low-poly) and turns with the phone's direction. The detailed plan is in the [spike plan](GeoStory-Unity-Spike-Plan.md). | It runs on a real phone at a steady frame rate. **Done:** 60 frames a second on the test phone, with step buttons and real GPS as well. See the [findings](GeoStory-Unity-Spike-Findings.md). |
| **2. Scene API** | The app sends the rounded position, language and time of day, shows the title and text, and speaks it. There is one set of objects for each of the six settings. | A walk-through of all six settings works against the real backend. **Done, with two limits:** the app gets a scene from the real backend, shows and speaks it in English and Finnish, and draws all six settings at 60 frames a second. The outdoor walks were shorter than planned, and a release build makes no network calls until the owner decides where the backend lives. See the [phase 2 findings](GeoStory-Unity-Phase2-Findings.md) and the [build guide](../Developer/GeoStory-Unity-Build-Guide.md). |
| **3. Walk mode** | The same behaviour as the Flutter app: a new scene when you enter a new square, the 20-request limit per run, and memory of visited squares. | The test table in the POC guide passes in Unity. **Built, indoor checks pass.** The walk-mode switch, the walk rules and the messages are in, with 238 Edit Mode tests. The 30 to 60 minute outdoor walk is not measured yet (battery, warmth, real GPS), because the owner deferred it on 3 December 2026. See the [phase 3 findings](GeoStory-Unity-Phase3-Findings.md). |
| **4. AR** | A camera view with objects placed in it. | The privacy review for the camera is done first (see section 6). **Started:** the first AR view works in development builds only, see the [step 1 findings](GeoStory-Unity-Phase4-Step1-Findings.md). |
| **5. Decide on embedding** | Choose option A or B for release. | Size, speed and update effort are measured. |

## 6. Privacy and security checklist

- Round positions to 3 decimals in **one place**, before anything else uses them. This rule is easy to break when the same logic exists in two apps.
- **Camera (AR):** use it only to show the live view. Never record, store or send images. Explain the permission clearly. This needs a privacy review before phase 4.
- **Privacy review of the app:** the data flow, permissions, log checks and the review record are in [docs/privacy](../privacy/GeoStory-Unity-Privacy-Review.md). Phase 3 was reviewed on 3 December 2026, with the points listed there still open. The review must be repeated before phase 4.
- No analytics, advertising or tracking packages, including ones that Unity packages enable by default.
- Cleartext HTTP only in development builds, never in release builds.
- No keys or secrets in the app.
- Every 3D asset (models, textures, sounds) must be your own or properly licensed. Keep a list of licences.

## 7. Dependencies and licences to approve

None of these are added yet, and each needs your approval first:

- **Unity Editor** and its Android build support. Check the current licence terms before starting.
- **AR Foundation** with the ARCore plugin, for phase 4 only.
- Any 3D asset packs. Each licence must be checked.

## 8. Risks

| Risk | What to do |
|---|---|
| Unity and C# skills are new to the project | Keep the spike small and learn from it before committing. |
| Larger app, longer builds, more heat and battery use | Measure in phase 1 on the real phone. |
| Not every phone supports AR | Make AR optional. The non-AR view must work everywhere. |
| The same rules live in two apps (squares, rounding, limits) | Keep a short written spec, and test both apps against it. |
| Unity's licence terms or prices may change | Check them at the start, and again before release. |
| GPS and compass accuracy | The view is square-level (about 100 m). Do not promise exact placement. |

## 9. Questions for the project owner

1. Should Unity be a separate app (A) or embedded in the Flutter app (B)?
2. Is there Unity experience in the team, or should the assets be bought?
3. Is AR with the camera acceptable for guests, privacy-wise?
4. What art style: simple low-poly, or more realistic?
5. Android only, or iOS later?
6. What time frame and budget are realistic?
