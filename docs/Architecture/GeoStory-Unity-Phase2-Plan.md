# GeoStory: Unity phase 2 plan (scene API)

**Status:** phase 2 is done, and it passes with two limits. See the [findings](GeoStory-Unity-Phase2-Findings.md) and the [build guide](../Developer/GeoStory-Unity-Build-Guide.md). Decisions 1 to 5, 7 and 8 in section 7 are made. Decision 6, the session limit, is open for the owner. The plan below is kept as it was written on 2 December 2026.

This is the detailed plan for phase 2 of the [Unity plan](GeoStory-Unity-Plan.md). It follows the [spike](GeoStory-Unity-Spike-Findings.md), which passed.

> **The question:** can the Unity app fetch a scene from the real scene API for the player's rounded position, show and speak it, and draw the matching setting from simple shapes, under the same privacy rules as the Flutter app?

---

## 1. Starting point

**What the spike gave us.** A Unity app in `apps/mobile_ar` that shows a lakeside square, turns with the phone's sensors, moves with step buttons and real GPS, and runs at 60 frames a second. It has no network access and no internet permission.

**What the backend already offers** (it does not change in this phase):
- `POST /scene` with `lat`, `lon`, `lang` (`en` or `fi`) and `timeOfDay` (`morning`, `afternoon`, `evening` or `night`). The backend rounds the position to 3 decimals again.
- A response with `title`, `text`, `mood` and `setting`. The `setting` is one of `lakeside_village`, `pine_forest`, `stone_harbour`, `windmill_meadow`, `lookout_hill` or `village_square`.
- A fixed fallback scene when the AI fails, a rate limit (10 requests a minute per address by default) and a 1 KB request limit.

**What the Flutter app already does.** An "Explore here" button, a one-off scene for where you are, speech through the phone's text-to-speech, and scenery for each setting. Unity should match it, so the two apps can be compared.

## 2. Scope

| In phase 2 | Not in phase 2 |
|---|---|
| An "Explore here" button: round the position, call the scene API, show the title and text | Walk mode: a new scene when you enter a new square, the 20-request limit and memory of visited squares (phase 3) |
| Speaking the text in English and Finnish | AR and the camera (phase 4) |
| Scenery for all six settings, from simple shapes, laid out like the Flutter look-around view | Real art, map data and generated models (see the [review](GeoStory-Unity-World-Generation-Review.md)) |
| One shared place for the rules (rounding, limits), with tests | iOS |
| A proper user interface in place of the spike's quick controls | The embedding decision (phase 5) |
| A guide for building and running the Unity app, in English and Finnish | Backend changes |

## 3. Approvals and checks before starting

1. **The internet permission.** The spike had none. Adding it is a privacy-relevant change, so it needed the owner's approval first (AGENTS.md section 10). Decided: approved, see section 7. It is used only for the scene API.
2. **Plain HTTP.** In development builds only, to the PC on the local network, as the Flutter app does. A release build must refuse plain HTTP. Unity has a player setting for this, to be confirmed in step 2.
3. **Speech.** Android's built-in text-to-speech, reached through Unity's Java bridge. This adds no package. The Flutter app uses the same Android feature through a package.
4. **No new dependencies planned.** The web request module, the Java bridge and Unity Test Framework are already in the project. If one turns out to be needed, it is named and approved first.
5. **Branch.** Decided: `unity-3d-phase2`, see section 7.

## 4. Steps

Sizes are rough. One session means one working sitting. The suggested limit is 5 sessions (section 6).

| Step | What | Done when | Size |
|---|---|---|---|
| **0. Decide** | The owner answers section 7 | The answers are written down | Short |
| **1. Shared logic and tests** | Move the pure logic out of the scene scripts into plain classes: rounding to 3 decimals, the 30 m limit, the offset maths, the time-of-day label and reading the `setting` id. Add Edit Mode tests with Unity Test Framework, runnable in batch mode | The tests pass from the command line | 1 session |
| **2. Scene client** | Call `POST /scene` with Unity's web requests. Read and check the response. Handle every failure with a fixed local message. Test with fake responses | Against the real backend, the app gets a scene. With the backend stopped, it shows the fallback, never a blank screen | 1 session |
| **3. Explore flow and interface** | The "Explore here" button, with a loading state, one request at a time, and the title and text on screen. Replace the quick controls with Unity's built-in user interface | The flow works on the phone with the step buttons and GPS | 1 session |
| **4. Speech** | Speak the text through Android text-to-speech, in `en` and `fi`. Stop when the app goes to the background | The text is read aloud in both languages | Short |
| **5. Six settings** | Build the object sets for each setting from simple shapes, using the same directions and distances as the Flutter view. Switch by the `setting` id. A development-only picker shows each setting without walking | All six settings look right next to the Flutter app | 1 session |
| **6. Measure and check privacy** | Fill in the table in section 5 on the phone, including one longer outdoor walk | Every row has a number or a yes or no | Short |
| **7. Report and guide** | Write the findings note and the build guide in English and Finnish, and update the Unity plan | You can decide on phase 3 | Short |

## 5. How we know whether it worked

| Check | Pass | What it tells us |
|---|---|---|
| A scene from the real backend | Title and text appear on the phone within 10 seconds, with no crash | The Unity app works as a client of the scene API |
| Failure handling | With the backend stopped, a fixed message appears. No blank screen, no crash | Failures are safe |
| Speech | The text is read aloud in English and in Finnish | The speech route works without a package |
| Six settings | Each looks recognisable, at 30 frames a second or better | The scenery carries over |
| Rounding | The Edit Mode tests pass. During a full run, Android's log holds no coordinates | One place for the rule, and it holds |
| Permissions | The built app declares location and internet only | No quiet extras |
| Plain HTTP | A release build refuses `http://` addresses | Development shortcuts do not reach release |
| Heat and battery | After 30 to 60 minutes outdoors with scene requests, battery drop and warmth recorded | Whether it is fine for a real walk |
| App size and build time | Recorded, and compared with the spike | The cost of the new parts |
| Effort | Notes on what was hard or surprising | How realistic phase 3 is |

## 6. Privacy and security checks

- **Rounding in one place.** The position is rounded to 3 decimals in one module, before anything sends it. The backend rounds again. Tests cover the rounding and the rejection of invalid values.
- **Raw coordinates stay in memory.** As in the spike, the first GPS reading is used only to work out the offset. It is never stored, logged, shown or sent.
- **Logs hold event names, status codes and timings only.** After a full run, search Android's log for coordinates to confirm.
- **The internet permission is used for the scene API only,** and the app makes no other network calls. Check the built app's manifest.
- **No keys or secrets in the app.** The AI key lives only in the backend. The app never calls the AI.
- **AI output is untrusted.** The backend validates it, and the app still checks lengths and falls back to a default setting if the `setting` id is unknown, before showing or speaking anything.
- **Cleartext HTTP in development builds only.**
- **No camera** and no background location, as before.
- **Licences.** Keep a list of every package and asset used. The aim is nothing beyond Unity itself.
- **Review.** Reading the position and sending it to a server is location handling, so a person reviews it before it is merged.

**Stop rules.** Stop and report if:
- the phase needs more than 5 sessions;
- the frame rate stays below 30 on these scenes;
- sending requests from Unity cannot be made to follow the privacy rules;
- it needs a paid asset, a tracking package or a permission that has not been approved.

## 7. Decisions for the owner

1. **The internet permission.** Decided (2 December 2026): yes, for the scene API only, with plain HTTP in development builds only. It was added in step 2. The built app's manifest declares only the internet permission and fine and coarse location. The phone's package listing also shows `ACCESS_LOCAL_NETWORK`, but it is not in the app's manifest, so Android adds it, most likely because the app holds the internet permission. The owner chose to keep things as they are. Open for later: whether a release build that talks to an online backend over HTTPS behaves any differently.
2. **Speech.** Decided (2 December 2026): yes, Android's built-in text-to-speech through the Java bridge, for English and Finnish only, with no package. If it proves fiddly, stop after one session and report before considering a package.
3. **Interface.** Decided (2 December 2026): yes, replace the quick controls with Unity's built-in user interface. The owner wants to see how it looks, even though the controls are mainly for testing. It was built in step 3 with UI Toolkit, which is built into Unity, because the project has no uGUI package and none was added. The readout and the step buttons show in development builds only.
4. **Art.** Decided (2 December 2026): yes, keep simple shapes for all six settings for now. The owner will think about better environment models as the work goes on.
5. **A development-only setting picker.** Decided (2 December 2026): yes, in development builds only, like the Flutter app's step buttons. It belongs to step 5, where the six settings exist to switch between.
6. **Session limit.** Open. The number of sittings was not tracked, so the owner needs to say whether the limit of 5 was exceeded. If it was, the [findings](GeoStory-Unity-Phase2-Findings.md) are also the stop-rule report.
7. **Branch.** Decided (2 December 2026): the spike is complete, so phase 2 continues on a new branch, `unity-3d-phase2`, created from `unity-3d-poc`. Merging the spike, and the review of its GPS code that comes before it, stays a separate decision for later.
8. **The middle of the square.** Decided (2 December 2026): use the Flutter definition, the centre of the 3-decimal square that the scene API picks the scene for. The spike measured from the first GPS reading instead. The change was made in step 3, and it also means the app no longer keeps a raw first position in memory. It can be changed back later if needed.

Decision 6 is the only one still open.

## 8. Risks

| Risk | What to do |
|---|---|
| The Unity app's first network code goes wrong on privacy | The rounding module, the tests and the log search come first, before the first request |
| Android text-to-speech through the Java bridge is fiddly | Keep it small. If it fails in one session, report it and consider a package, with approval |
| The settings take longer than simple shapes suggest | Share shapes between settings. Do the Flutter layouts one by one |
| The backend is only reachable from the local network | Fine for this phase. Hosting and HTTPS are an architecture question for later |
| The quick controls turn out hard to replace | Start with the "Explore here" button and the text panel. Move the rest across afterwards |

## 9. What comes after

If phase 2 passes, phase 3 adds walk mode: a new scene when you enter a new square, the 20-request limit per run, and memory of the squares you have visited, as in the Flutter app.
