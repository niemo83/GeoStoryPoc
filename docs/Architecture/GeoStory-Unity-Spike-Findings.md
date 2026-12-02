# GeoStory: Unity spike findings

**Status:** the spike is done (steps 0 to 7 of the [spike plan](GeoStory-Unity-Spike-Plan.md), 2 December 2026). This note is the report (step 8). The owner decides on phase 2 of the [Unity plan](GeoStory-Unity-Plan.md).

## 1. Result in short

**The spike passes.** Unity runs a simple 3D lakeside square on the test phone at 60 frames a second. The view turns with the phone, moves with the step buttons and with real GPS, and the app is about the same size as the Flutter app. No check failed and no stop rule was triggered.

What was built (branch `unity-3d-poc`, folder `apps/mobile_ar`): a lakeside scene from built-in shapes (ground, lake, five cottages, six pines, hills), placed by compass direction and distance with the horizon 50 m away; turning with the gyroscope and compass; four step buttons (10 m, up to 30 m from the middle) with a gliding move; and real GPS that keeps only the offset from the middle of the square, in memory.

## 2. The checks

Test phone, Android, Unity 6000.6.11f1. "Owner" means the project owner's own observation on the phone.

| Check | Pass rule | Result | Basis |
|---|---|---|---|
| Builds and runs | No crash in 5 minutes | **Pass.** No crash was logged in any run. The longest continuous run was 10 minutes. | Measured (Android crash log) |
| Frame rate | 30 or better | **Pass.** 60 frames a second while turning and stepping. Unity's default on Android is 30, so the app asks for the screen's refresh rate. | Measured (the app's readout) |
| Direction | About the same as a compass app | **Pass, roughly.** Facing the lake read 20°, and the phone's own compass read 15 to 20°. Later, outdoors, the owner found the app and a compass app "about the same". | One measured pair, the rest owner's impression |
| Step buttons | Objects grow and pass by | **Pass.** | Owner |
| Real GPS outdoors | Objects move as in Flutter, no wild jumps | **Pass, not measured.** The owner walked toward objects, which came closer. GPS accuracy read 4 m outdoors. The 15 to 20 m walk was not measured with a tape. | Owner, plus the app's accuracy readout |
| App size | Recorded | **16,330,792 bytes** (arm64 only). The Flutter app built for the same architecture is **16,415,506 bytes**. Flutter's release APK with three architectures is 46,781,960 bytes. | Measured |
| Heat and battery | Recorded after 10 minutes | **10 minutes unplugged, indoors, screen on:** battery 42 % to 42 % (under 1 %, as the level is in whole percent), temperature 33.7 °C to 32.4 °C (it fell). **3 to 4 minutes outdoors:** battery 21 % to 20 %, not warm. | Measured; the outdoor run was short and cold (about 5 °C) |
| Build time | Recorded | First build: several minutes (not timed). After a small script change: **46, 51 and 55 seconds**. For comparison, a full Flutter release build took 88 seconds. | Measured |
| Start-up | (extra) | The app window opens in about 0.15 seconds. The scene appears a little later and was not timed exactly. | Measured |
| Effort | Notes | See section 4. | |

## 3. Privacy and security checks

| Rule | Result |
|---|---|
| No analytics, ads or tracking | Unity Analytics, Ads, Purchasing, Crash Reporting and Engine Insights are switched off in the project settings. The `unityanalytics` module is still in the project, as the owner acknowledged. **Its type names are in the built app**, as part of the engine, but no Unity Ads or Analytics services code is in the Java part of the APK. |
| Permissions | The app asks for **fine and coarse location only**. It has **no internet permission**, so it cannot send anything anywhere. No camera and no background location. |
| Location only while open | **Done.** The location service stops when the app goes to the background and starts again on return. Checked with Android's location dump: while the app is open it holds active GPS, fused and network requests, and after pressing Home it holds none. (The first version did not do this. It was found in step 7 and fixed.) |
| Raw coordinates | The first GPS reading is kept in memory to work out the offset, and nowhere else. It is never stored, logged, shown or sent. The only location-related value shown on screen is the GPS accuracy in metres. |
| Packages | Only Unity's built-in modules and the two editor integrations (Rider and Visual Studio). No third-party package and no downloaded asset. |
| No keys or secrets | None in the project. |
| Git | Unity's generated folders and build outputs are ignored. |
| Licence | Unity's free personal plan, for the demonstration and then an individual hobby project. **Not for commercial use**, so the accommodation business must not use the spike or its output under this licence. Check Unity's current terms before any such use. |
| Review | Reading the position is location handling, so a person reviews it before the branch is merged. |

## 4. Effort notes: what was hard or surprising

- **Wireless debugging keeps dropping.** The connection kept dropping, and each time it needed turning off and on again on the phone. This cost far more time than any Unity problem. A USB cable would avoid it for daily work.
- **Magenta scene.** A shape made while the app runs gets a material whose shader the build leaves out, so everything turned magenta on the phone but looked fine in tests. The fix is a material asset referenced from the scene.
- **30 frames a second by default on Android.** The first sensor version looked jerky for that reason, and because the compass lags behind the gyroscope. Asking for the screen's refresh rate and ignoring the compass while turning fast fixed it.
- **Direction needs two sensors.** The gyroscope turns smoothly but does not know where north is. The compass knows north but is noisy and slow. The app uses the gyroscope for the turn and the compass to find north.
- **Batch builds work well.** Building from the command line with Unity closed made it easy to repeat builds and measure them.
- **Simple shapes go a long way.** Cubes, cylinders and spheres were enough to make the square recognisable. A cube turned 45° makes a roof.
- **The on-screen controls are a quick stand-in.** They use Unity's simplest drawing system. A real app should use a proper user interface.

## 5. What this does not tell us

- **GPS accuracy and the 15 to 20 m walk** were judged by the owner, not measured.
- **The direction check** has one measured pair of numbers. The later outdoor check was judged by eye.
- **Heat and battery** were measured for 10 minutes indoors and 3 to 4 minutes in the cold. They say little about a 30 to 60 minute walk with the GPS working hard. A longer walk is the right test.
- **Magnetic north is used**, as in the Flutter app. The local declination (a few degrees) is not corrected.
- **One phone only.** Other phones have other sensors and other GPS chips.
- **Real art and larger scenes** will cost more in size and speed than these simple shapes did.
- **The number of spike sessions** used against the limit of 4 is for the owner to confirm. Steps 0 to 7 were done in a few long sittings.

## 6. Recommendation

Go ahead with **phase 2** (connect the Unity app to the scene API), with these conditions:

1. Keep Unity as a **separate app** for now, as decided. The embedding choice (option B) is a later decision.
2. Before phase 2 ends, run **one longer outdoor walk** (30 to 60 minutes) and record battery and heat.
3. Add the **same rules as the Flutter app** in one place: rounding positions to 3 decimals before anything uses them, and the 20-request limit.
4. Replace the quick on-screen controls with a **proper user interface**.
5. Keep the privacy position in section 3: location only while open, no internet permission until phase 2 needs the scene API, then add it knowingly, as the first network permission, with cleartext HTTP in development builds only.
6. Check **licences and prices** again before any business use.
