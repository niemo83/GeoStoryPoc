# GeoStory: camera privacy review before Unity phase 4 (AR)

**Status:** draft for the owner's decision, written 3 December 2026 and updated the same day to the owner's direction (section 5). The first AR view was built on the same day, for development builds only: the results of the checks in section 7 are in section 10 and in the [phase 4, step 1 findings](../Architecture/GeoStory-Unity-Phase4-Step1-Findings.md). The [Unity plan](../Architecture/GeoStory-Unity-Plan.md), section 6, requires this review before phase 4, and AGENTS.md section 10 requires the owner's approval for a new permission, SDK or dependency. The review of the app as it is today is in the [Unity privacy review](GeoStory-Unity-Privacy-Review.md). This one must be repeated after phase 4 is built, with the checks in section 7.

## 1. The question

Can the Unity app show the live camera view with story objects in it, using Google's AR libraries where the functionality needs them, without the camera becoming a privacy problem for guests, who may include minors?

## 2. What the app's camera code must never do (any option)

These come from the Unity plan, section 6, and AGENTS.md section 2. They are about what the **app's own code** does with the image, and they hold for every option below.

- **Show only.** The app shows the camera image on the phone's screen and nothing else. It never records, saves, photographs, screenshots, sends or logs it.
- **Only while the AR view is open and the app is in the foreground.** The camera stops when the app goes to the background.
- **Asked for at the moment of use,** after a plain explanation, and never at start-up. If it is refused, the view without the camera still works. AR stays optional, and the non-AR view must work on every phone.
- **No microphone, no storage, no background location.**
- **No face, people or place recognition** by the app, and no camera frames passed on by the app code.
- **The request to the GeoStory scene API stays as it is:** a position rounded to about 100 m, the language and the time of day.

What the AR libraries themselves send to Google is a separate question, covered in section 4 and decided in section 5.

## 3. The options

| | **A. Plain camera view, objects placed by the phone's compass and gyroscope** | **B. AR Foundation with the ARCore plug-in** (motion tracking, image markers) | **C. ARCore Geospatial API or Cloud Anchors** |
|---|---|---|---|
| What it is | The camera image as a background, with the 3D objects held in place by the sensors the app already uses | Google's AR tracking, with the phone's camera and motion sensors | Google's visual positioning: Google processes camera imagery and precise location |
| New packages or services | None expected: Unity's own camera feed (to be confirmed when it is built) | AR Foundation, the ARCore plug-in, and Google Play Services for AR on the phone | As B, plus Google's cloud services, and possibly a Google Cloud key |
| Camera data leaves the phone | No | Google's pages do not say whether tracking is processed on the phone | Yes. Video and precise location go to Google |
| Google collects data about the app's users | No | **Yes, whatever the features:** see section 4 | Yes, more |
| Fit with AGENTS.md today | Fits | Needs the owner's approval (rule 9, section 10) | **Breaks rule 1** (raw GPS never leaves the device) and needs rule 3 checked (no secrets in the app) |
| What it can do | Objects appear to hang in the view. They drift, and they do not stick to surfaces | Stable placement, surfaces, and image markers (a sign on the pier) | Sub-metre placement outdoors |
| Phones | Any phone with a camera and the sensors the app already needs | Only phones that support ARCore | Only phones that support ARCore |

## 4. What Google says about ARCore (options B and C)

Read from Google's own pages on 3 December 2026 ([user privacy requirements](https://developers.google.com/ar/develop/privacy-requirements), [data safety form](https://developers.google.com/ar/develop/play-safety-label), [how visual data is used](https://developers.google.com/ar/data-privacy), [what Google Play Services for AR collects](https://support.google.com/ar?p=how-google-play-services-for-ar-handles-your-data)). The pages say they describe the latest ARCore version and give no date, so they must be read again when phase 4 starts.

- **Always collected, whatever ARCore features the app uses:** Google account identifiers if the user is signed in (device identifiers if not), performance and diagnostic data, and which ARCore functions the app calls. Google calls this collection "required" and says it is stored "to produce analytics". It says the data is not shared with third parties, and that it is encrypted in transit. **The pages describe no way for the app or the user to switch it off.** So for ARCore's own collection there is nothing to turn on or off.
- **Collected only with some features:** video and precise location with the Geospatial API, and video with Cloud Anchors.
- **Not stated on those pages:** whether plain motion tracking and the camera view are processed entirely on the phone, and what the always-collected data is tied to.
- **What the app must do:** disclose the use of Google Play Services for AR and how it collects data, prominently in the app, and, for Cloud Anchors or Geospatial, show a notice that Google processes camera and location sensor data. An app published on Google Play must also answer the Data safety form honestly. The phone also needs Google Play Services for AR installed, which the app has to check at run time.

## 5. The owner's direction (3 December 2026)

1. **AR is part of the early development of phase 4,** not left for later.
2. **Google's AR libraries, and the Geospatial API and Cloud Anchors, are possible if the functionality needs them.** That means the rule that raw GPS never leaves the device has to be reviewed for this case.
3. **Analytics may be turned on for AR if it helps the AR development.** This needs to be made exact: see question 1 in section 8.
4. **iOS comes later,** because there is no iPhone to test with.

**What this means, and what I suggest.** These are the owner's decisions to make, and the rules in AGENTS.md section 2 can only be changed by the owner. A change that opens the door for camera, precise location and identifiers is largest where the audience may include minors, so I suggest opening it in steps:

- **Build B first,** with image markers and surfaces, in development builds for named internal testers. This accepts Google's required collection for those builds.
- **Use C only when a concrete feature needs it,** and then only in the same internal builds, until a data protection impact assessment (DPIA) is done, as the architecture plan, section 3.2, already says it must be. Builds that guests, who may include minors, can install do not use C before that.
- **Keep A as the fallback** for phones without ARCore and for guests' builds in the meantime. It is also the way to keep the non-AR view working everywhere.

**The owner's answers (3 December 2026, later):**
- **Analytics:** ARCore's own collection is accepted.
- **Geospatial and Cloud Anchors:** the owner asked whether they are needed to build the game. They are not (below), so they stay a later option.
- **Location sent to Google:** the owner takes the approach people accept in navigation apps, and asks for a review if it turns out to affect individuals' security.
- **Testers are told** about the camera permission and about ARCore. Draft texts are in section 9.
- **Dependencies approved** where AR needs them: AR Foundation, the ARCore plug-in, Google Play Services for AR and the XR Interaction Toolkit. The first three are needed for option B and not for option A.

**Are Geospatial and Cloud Anchors needed to build the game?** No. ARCore tracking (option B) gives the camera view, motion tracking, surfaces and image markers, which is what a first AR scene needs. The Geospatial API is for placing something at an exact outdoor spot, to sub-metre accuracy, so that it looks the same for everyone and stays there, for example a story object fixed to the pier. Cloud Anchors are for sharing a placed object between devices or visits. GeoStory's scenes are square-level (about 100 m), and the architecture plan already recommends GPS for "you are near" plus image markers for precise AR. They come into question only if the story needs exact real-world placement or shared AR.

**Sending location the way a navigation app does.** The comparison holds in part: in both cases the user's location goes to Google to make a feature work. What differs: in navigation the user starts the feature and knows it is Google's, while here Google also receives camera video, the guest may be a minor, and the place is the property where they stay. So the notice must be clear, and for guests it should ask for consent. For internal testers a clear notice is enough. That is why the exception covers only the AR view, starts with testers, and is reviewed before any guest build.

## 6. Proposed wording for AGENTS.md, section 11 (for the owner to add)

I will not edit AGENTS.md myself (its section 9). This is wording for you to adapt and add, if you agree. It follows section 11's rule that the owner's additions take precedence over the defaults above.

> **AR development (phase 4), added by the owner on <date>.**
> 1. **Rule 1 exception for Google ARCore.** While the AR view is open, Google's ARCore (Geospatial API or Cloud Anchors, when a feature needs them) may process precise location and camera data. This applies to builds for named internal testers only. It never reaches the GeoStory backend, prompts, logs, analytics or tests, and the backend keeps rounding positions. Builds that guests can install do not use these APIs until a DPIA is done and the owner has approved it in writing. The exception is reviewed again if it turns out to affect individuals' security.
> 2. **Rule 9 exception for AR.** Google's built-in ARCore data collection is accepted for AR development. No other analytics, advertising or tracking SDK is added without the owner naming it.
> 3. **Rule 3 still holds.** No Google Cloud key or other secret goes into the app. The Geospatial authorisation method is chosen and approved before it is used.
> 4. **Camera.** The app's own code never records, stores, sends or logs camera images. The camera runs only while the AR view is open and the app is in the foreground.
> 5. **Dependencies approved:** AR Foundation, the ARCore XR plug-in, Google Play Services for AR and the XR Interaction Toolkit (the first three are needed for option B, not for A).
> 6. **Android only for now.** iOS (ARKit) needs its own review and is done later.

## 7. What to check once phase 4 is built

- **Manifest:** `CAMERA` and each ARCore entry that Unity adds, each explained. No microphone, no storage.
- **No capture code:** search the code for screenshots, pixel reads, image encoding, file writes and uploads that touch the camera image, and find none. Check that ARCore's Recording and Playback is off.
- **Network traffic:** with the AR view open, the scene API request is still the only request the app code makes. Anything else is ARCore's, and is listed and explained.
- **Foreground only:** the camera stops on pause, and the log shows it.
- **Refusal works:** with the camera permission refused, the app still shows the non-AR view and a friendly message.
- **Logs:** event names only, nothing from the camera and no precise location.
- **ARCore features:** which are switched on, the exact notice shown to testers, and a fresh read of Google's pages.
- **Which builds can use which feature,** as section 6 sets out.

## 8. The owner's answers and what is still open

| Question | Answer (3 December 2026) |
|---|---|
| Which analytics | ARCore's own collection is accepted. No other analytics tool is named |
| Who gets Geospatial and Cloud Anchors builds | Not needed now (section 5). When a feature needs them: internal testers first, until a DPIA is done |
| The rule 1 exception | Only Google ARCore while the AR view is open, as drafted in section 6, and reviewed if it affects individuals' security |
| Notice and explanation | Testers are told about the camera permission. Wording drafted in section 9 |
| Dependencies | Approved where AR needs them: AR Foundation, the ARCore plug-in, Google Play Services for AR and the XR Interaction Toolkit |

**Still open:** the review after phase 4 is built (section 10 is only the first AR step), and text 9.2 for the testers. iOS comes later. The owner has added the section 6 wording to AGENTS.md (section 11) and approved text 9.1 on 3 December 2026.

## 9. Draft texts for the owner's approval

**9.1 Before the camera permission** (shown in the app, before Android's own dialog):

> GeoStory uses your camera to show the story in the world around you. The picture stays on your phone: the app does not record, save or send it. The AR view uses Google Play Services for AR (ARCore), which is provided by Google and governed by the Google Privacy Policy. ARCore collects some device and usage information, as Google describes. Watch where you walk, especially near water and roads.
> [Continue] [Not now]

**9.2 Note to testers** (given with the test build, outside the app):

> This test build has an AR view. When you open it, the app asks for permission to use the camera. The camera picture is shown on the screen only, and the app does not record, save or send it. The AR view runs on Google Play Services for AR (ARCore), which collects some device and usage information as Google describes. You can avoid that by not opening the AR view. If a build also uses Google's location features, the app shows this text when they start: "To power this session, Google will process sensor data (e.g., camera and location)." with a "learn more" link.

## 10. The first AR build (3 December 2026)

The first AR view was built in step 1 of phase 4, in **development builds only**. The details, with the packages and versions, are in the [phase 4, step 1 findings](../Architecture/GeoStory-Unity-Phase4-Step1-Findings.md). In short, against the checks of section 7:

| Check | State |
|---|---|
| Manifest | Development APK: CAMERA and the ARCore entry set to "optional", no microphone or storage. **Release APK: no camera permission and no ARCore entries.** The private permission `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` comes from `androidx.core` and is not caused by AR |
| No capture code | Done by code search: none. ARCore Recording and Playback is not used |
| Network traffic | By code, the AR scene has no network code. **Not measured.** ARCore's own traffic is not listed yet |
| Foreground only | By code. **Not tried on the phone** |
| Refusal works | By code and tests. **Not tried on the phone** |
| Logs | Event names only. The phone log of the last run was scanned: no coordinates, nothing from the camera |
| ARCore features | Tracking, plane detection and ray casts. Cloud Anchors off, Geospatial not installed |
| Notice to testers | Text 9.1 (approved) is shown in the app. Text 9.2 is not yet given out |
| Which builds | Development builds only. Turning AR on in release builds needs the owner's decision first, see section 9 of the findings |

The review must still be repeated after phase 4 is built, with the open checks above.
