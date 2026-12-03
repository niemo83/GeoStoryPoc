# GeoStory: Unity phase 3 plan (walk mode)

**Status:** decisions 1 to 8 are answered (2 December 2026, section 7), and step 0 is done. Nothing in this plan is built yet, and this plan is not committed yet. Written 2 December 2026.

This is the detailed plan for phase 3 of the [Unity plan](GeoStory-Unity-Plan.md). It follows [phase 2](GeoStory-Unity-Phase2-Findings.md), which passed with two limits: the outdoor walks were short, and a release build has no backend address.

> **The question:** can the Unity app give a new scene by itself when you walk into a new square, with the same limits and memory as the Flutter app, and do so without sending more than the owner has approved?

---

## 1. Starting point

**What phase 2 gave us.** Explore here, a scene client, speech in English and Finnish, six settings with shapes, a development-only setting picker, the shared rules in `GeoStory.Core` and 174 Edit Mode tests. Scenes come only when you press Explore.

**What the Flutter app does now** (the reference for this phase):
- **Walk mode** is a switch on the main screen. When it is on, the app takes a position update about every 20 m of movement. When you enter a square with no scene, it asks for one automatically, shows it and reads it aloud.
- **A limit of 20 automatic requests per walk run.** The counter restarts when walk mode is turned on again. Explore here does not count toward it.
- **Visited squares** are kept in memory for the run. Going back to a square shows its scene with no request.
- **Foreground only.** Walk mode stops when the app goes to the background, and a message explains this on return.
- **One request at a time,** and a failed square is tried again on the next position update.

**What the Unity app does not yet do:**
- It has no square identity and no notion of entering a new square.
- Its GPS offset is limited to 30 m from the middle. That limit was set for the step buttons in the spike. The GPS offset is already inside its own square by how it is worked out, so the limit cuts the view short while you walk (see decision 4).
- It keeps only the latest scene, not one per square.

## 2. Scope

| In phase 3 | Not in phase 3 |
|---|---|
| Walk mode switch: a new scene when you enter a new square | Background location, or walking with the app closed |
| The limit of 20 automatic requests per run | Hosting the backend, HTTPS, or a release build that reaches a backend (see decision 7) |
| Memory of visited squares, for the run only | Saving a walk to the phone or sending a walk history |
| Scenery remembered per square, with no request on a revisit | AR and the camera (phase 4) |
| Messages for the limit, a lost position, background stops and failures | Changes to the backend, the prompt or the AI |
| A development-only way to cross squares without walking | Better environment models (owner's pace) |

## 3. Approvals and checks before starting

1. **Automatic requests are a privacy change.** Until now the phone sent a rounded position only when you pressed Explore. In walk mode it sends one rounded position for each new square you enter, while the app is open. Under AGENTS.md section 10 this needs the owner's approval, which decision 1 gives. The code still needs a person's review before it is merged.
2. **No new permission.** Walk mode uses the location permission already granted. It works only while the app is open, as in Flutter.
3. **No new packages.** Everything is built from Unity and the plain classes already in `GeoStory.Core`.
4. **Branch.** Decided in decision 8: phase 2 is merged into `unity-3d-poc`, and phase 3 runs on `unity-3d-phase3`, created from the merged `unity-3d-poc`. Nothing is merged into `main`.

## 4. Steps

Sizes are rough. One session means one working sitting. The limit is 6 sessions (decision 6).

| Step | What | Done when | Size |
|---|---|---|---|
| **0. Decide** | The owner answers section 7 | The answers are written down | Short |
| **1. Shared logic and tests** | Plain classes in `GeoStory.Core`: a square identity made from the rounded position (the same rule as Flutter's `SquareId`), a walk session (the request counter, the limit of 20, the memory of visited squares, the rule that a failed square is retried), and the rule for "entered a new square". Edit Mode tests, including values checked against the Flutter rule | The tests pass from the command line | 1 session |
| **2. Walk loop and memory** | While walk mode is on, each position update is checked against the current square. A new square with no scene gets one automatic request, through the same one-request-at-a-time rule as Explore here. A visited square shows its remembered scene and scenery with no request. The GPS offset is no longer limited to 30 m (decision 4) | Walking into a new square gives one request and one new scene; walking back gives none | 1 session |
| **3. Walk mode in the interface** | The walk-mode switch, which is shown in release builds too. Messages for the limit, a lost position, a background stop (shown on return), a denied permission and a failed request. Walk mode stops when the app goes to the background | Each message appears when its case happens, and the app never goes blank | 1 session |
| **4. Crossing squares without walking** | A development-only "move across the square" control, which moves the offset past a square edge, as the Flutter debug control does. It lets the walk loop be tested indoors | Crossing 3 or more squares indoors gives 3 or more new scenes, and the limit can be reached on purpose | Short |
| **5. Measure** | Run the test table in section 5 on the phone, including one outdoor walk of 30 to 60 minutes with walk mode on | Every row has a number or a yes or no | 1 session |
| **6. Privacy review** | The log check, the backend log check, the permission check and a review of the new code by a person | The review is recorded, and the findings say whether anything must change | Short |
| **7. Report and guide** | Write the phase 3 findings and update the build guide, in English and Finnish, and update the Unity plan | The owner can decide on phase 4 | Short |

## 5. How we know whether it worked

| Check | Pass | What it tells us |
|---|---|---|
| Walk into a new square | One automatic request, one new scene, read aloud, scenery changes | Walk mode works |
| Walk back to a visited square | No request (the backend log shows no new `scene_served`), the old scene and scenery return | The memory works |
| The limit | After 20 new squares in one run, a message says the limit is reached and no request is sent. Turning walk mode off and on again starts a new count | The cost cap works |
| Background | Walk mode stops; a message explains it on return | Location is used only while open |
| Lost position or denied permission | A friendly message, no crash | Failures are safe |
| Backend stopped | A friendly message, and the next position update tries that square again | Retries work |
| One request at a time | A new square entered during a request waits its turn, and no two requests run together | The rule holds |
| Frame rate | 30 or better while walking with scenery | Walking does not slow the view |
| A 30 to 60 minute outdoor walk | Battery drop, warmth, number of automatic requests and their timing recorded | Whether walk mode is fine on a real walk |
| Phone log | No coordinates, no square identities | Privacy holds |
| Backend log | Events, sources and timings only | Privacy holds on the server too |
| Release build | Walk mode can be switched on and shows a friendly message, and the backend log gains no line | A release build still makes no calls |

## 6. Privacy and security checks

- **Automatic requests send one rounded position per new square.** Over a walk that is a sequence of squares, which is more than a single press. The owner approves this in decision 1, and it is written down.
- **Foreground only.** Walk mode stops in the background, the location service stops with it, and the app holds no position while closed.
- **Visited squares live in memory only** for the run. They are not saved on the phone or sent anywhere, and they are gone when the app closes.
- **Logs hold event names, counts and timings only.** No square identities, no positions. A walk-mode event is logged as, for example, `walk_new_square` or `walk_limit_reached`, never with a square in it.
- **The view reads the position often, but keeps only the offset,** in memory, as in phase 2.
- **Cost limits:** 20 automatic requests per run, one request at a time, the backend's rate limit and its cache.
- **No keys or secrets** in the app. The app still never calls the AI.
- **No camera and no background location,** as before.
- **Review.** Walk mode reads the position and sends it to a server, so a person reviews the code before it is merged.

**Stop rules.** Stop and report if:
- phase 3 needs more than the session limit the owner sets;
- the frame rate stays below 30 while walking;
- a request can be sent while the app is in the background;
- walk mode needs a permission that has not been approved, or a background location feature;
- the log check finds any coordinate or square identity.

## 7. Decisions for the owner

1. **Automatic requests while walking.** Decided (2 December 2026): yes, as in Flutter. Foreground only, one request per new square, within the limit below. This is the privacy change in section 3.
2. **Speaking automatic scenes.** Decided (2 December 2026): yes, as Flutter does.
3. **The limit.** Decided (2 December 2026): 20 automatic requests per run, as in Flutter. Turning walk mode off and on again restarts the count.
4. **The 30 m limit on the view.** Decided (2 December 2026): lifted for the GPS offset only, since the GPS offset is already inside its own square. The step buttons keep their 30 m limit.
5. **A development-only crossing control.** Decided (2 December 2026): yes, like Flutter's "Move 150 m north", so walk mode can be tested indoors where GPS is too coarse.
6. **Session limit.** Decided (2 December 2026): 4 sessions for this phase. Raised to 6 by the owner later the same day. Phase 2's session limit (decision 6 there) is still open.
7. **Release builds.** Decided (2 December 2026): phase 3 is tested in development builds over Tailscale only. A release build that reaches a backend needs the hosting decision (region, HTTPS and how the release build gets its address), which AGENTS.md section 10 leaves to the owner, and it is not part of phase 3.
8. **Branch.** Decided (2 December 2026): phase 2 is merged into `unity-3d-poc`, and phase 3 starts on `unity-3d-phase3`, created from the merged `unity-3d-poc`. Nothing is merged into `main`.

All eight decisions are answered, so step 2 can start.

## 8. Risks

| Risk | What to do |
|---|---|
| Automatic requests send more positions than people expect | Decision 1, the review in step 6, and the log check |
| Fast walking crosses several squares at once and requests pile up | One request at a time, the limit of 20, and the backend's rate limit. The message explains the wait |
| Walk mode drains the battery on a long walk | Measure it in step 5 and report honestly. Reduce the update rate only if the numbers ask for it |
| Lifting the 30 m limit makes the view jump at a square edge | Test it outdoors and indoors with the crossing control (step 4) |
| The phone's log buffer fills during a long walk | Enlarge it before the walk, as in phase 2 |
| The backend is only reachable through Tailscale | Fine for this phase. Hosting is a separate decision (decision 7) |
| Walk mode invites the AI to repeat itself more often | Note it in the findings. Prompt variety is a backend question |

## 9. What comes after

If phase 3 passes, phase 4 adds AR with the camera. Its privacy review comes first, as the Unity plan requires, and the camera is used only for the live view, never recorded, stored or sent.
