# GeoStory: Unity app build and run guide

How to build, test and run the Unity app in `apps/mobile_ar` (branch `unity-3d-phase3`, which includes phase 2), and how to point it at the scene API. For what it does and what the checks showed, see the [phase 2 findings](../Architecture/GeoStory-Unity-Phase2-Findings.md) and the [phase 3 findings](../Architecture/GeoStory-Unity-Phase3-Findings.md) for walk mode. The privacy review is in [docs/privacy](../privacy/GeoStory-Unity-Privacy-Review.md). For the backend itself and the AI key, see the [Android POC guide](GeoStory-Android-POC.md).

Commands are PowerShell, run from the repository root unless stated. Paths use Unity's default install location and the usual Android SDK folder. Change them if yours differ.

## 1. What you need (one time)

| What | Notes |
|---|---|
| **Unity 6000.6.11f1** with **Android Build Support** | Installed with Unity Hub. The editor is at `C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe`. Unity's free personal plan is for non-commercial use only. Check its current terms. |
| **Android SDK platform-tools** (`adb`) and **build-tools** (`aapt`) | Usually in `%LOCALAPPDATA%\Android\Sdk`. |
| **Node.js 20 or newer** | For the backend. |
| **An Android phone** with developer options and either USB debugging or wireless debugging | Wireless debugging drops often. A USB cable avoids it. |
| **Tailscale** (optional) | Only for walking away from your Wi-Fi, see section 6. |

No Unity package beyond Unity's own modules is used, so nothing else is downloaded.

## 2. The project

| Folder | What is in it |
|---|---|
| `Assets/Scripts/Core/` | Plain C# with no Unity code (`GeoStory.Core`): rounding, the 30 m limit and offset maths, the layouts of the six settings, the speech and backend address rules. |
| `Assets/Scripts/Net/` | The scene client and the Explore session (`GeoStory.Net`). |
| `Assets/Scripts/Scenery/` | Builds the scenery from simple shapes. |
| `Assets/Scripts/` | The scripts on the camera: sensors, GPS, steps, speech, Explore and the interface. |
| `Assets/Tests/EditMode/` | The Edit Mode tests. |
| `Assets/Editor/LakesideBuild.cs` | The build script. The name is left over from the spike. It builds the whole scene. |
| `Builds/Android/` | The built APKs. Git ignores this folder. |

## 3. Run the tests

Close the Unity editor first, because a project can only be open once. Then:

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe"
$p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList "-batchmode","-nographics","-projectPath","$PWD\apps\mobile_ar","-runTests","-testPlatform","EditMode","-testResults","$env:TEMP\tests.xml","-logFile","$env:TEMP\tests.log"
$p.ExitCode
```

Exit code 0 means every test passed. The results are in `tests.xml`, and compile errors are in `tests.log` (search for `error CS`). There are 252 tests.

## 4. Build

Two builds, about 90 seconds each, from the command line with the editor closed:

| Build | Command (`-executeMethod`) | File |
|---|---|---|
| **Release** | `LakesideBuild.Build` | `apps/mobile_ar/Builds/Android/GeoStoryAR.apk` |
| **Development** | `LakesideBuild.BuildDevelopment` | `apps/mobile_ar/Builds/Android/GeoStoryAR-dev.apk` |

```powershell
$p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList "-batchmode","-nographics","-quit","-projectPath","$PWD\apps\mobile_ar","-executeMethod","LakesideBuild.BuildDevelopment","-logFile","$env:TEMP\build.log"
Select-String "$env:TEMP\build.log" -Pattern "LakesideBuild: ","error CS"
```

`LakesideBuild: succeeded` in the log means it worked. Every build regenerates `Assets/Scenes/Lakeside.unity` with new internal IDs, so it shows as changed in Git. That is noise, not a real change.

**Release and development builds differ on purpose:**

| | Release | Development |
|---|---|---|
| Backend address | None, unless an `https://` address was given when it was built (the `GEOSTORY_RELEASE_SCENE_API_URL` variable, see [testing a release build against your own Azure](../release/GeoStory-Release-Test-In-Azure.md)). With none it makes **no network calls**. | Given at launch and remembered. Plain `http://` is allowed. |
| On-screen extras | The walk-mode switch and its messages only | Readout, step buttons, Middle, Use GPS, Move 150 m north, Real position, setting picker |
| Size | about 21.5 MB | about 39 MB |

## 5. Install and run on the phone

```powershell
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
& $adb devices                      # the phone must be listed as "device"
& $adb install -r .\apps\mobile_ar\Builds\Android\GeoStoryAR-dev.apk
& $adb shell am start -n com.geostory.mobilear/com.unity3d.player.UnityPlayerGameActivity --es sceneApiUrl http://<address>:3000
```

- **The address rules (development builds):** an address given at launch replaces the remembered one and is remembered. A blank one (`--es sceneApiUrl ""`) forgets it. With none given, the remembered one is used. A bad address gives no address and leaves the remembered one alone. A release build ignores all of this.
- **Always check what is installed before you test.** If the phone dropped, the install may not have happened and the old build answers. A development build shows `DEBUGGABLE` here and a release build does not: `& $adb shell dumpsys package com.geostory.mobilear | Select-String pkgFlags`.
- **The language** (English or Finnish) is read from the phone once, when the app starts. Restart the app after changing the phone's language.
- **Speech** uses the phone's own voice. Turn the volume up. Finnish needs a Finnish voice installed on the phone.

## 6. The backend, and walking away from Wi-Fi

**Start the backend** from `services/scene_api`. It reads its settings from the environment only. `npm start` (which is `node src/server.js`) does **not** read `.env`. To start it from the `.env` file, with the key never printed:

```powershell
cd services\scene_api
npm install
npm test
Remove-Item Env:OPENAI_API_KEY -ErrorAction SilentlyContinue   # a variable already set would win over the file
$env:RATE_LIMIT_PER_MINUTE = "4"                                # optional cost cap, the default is 10
node --env-file=.env src\server.js
```

Without a key it still runs and answers with fixed fallback scenes. The log shows `scene_served` with a `source` of `ai`, `cache` or `fallback`, and `ai_call_failed` with a reason. `ai_http_401` means the AI provider rejected the key, for example because it expired. Never paste a key into a chat, a commit or a document.

**On your own Wi-Fi:** find the PC's address with `ipconfig` and launch the app with `http://<that address>:3000`. The phone and the PC must be on the same network, and Windows Firewall must allow Node on private networks.

**Away from Wi-Fi, with Tailscale:** a private link between your own devices, with nothing published to the internet and no router port opened.

1. Install Tailscale on the PC and on the phone, and sign in to the same account on both.
2. `tailscale ip -4` on the PC gives its `100.x.y.z` address.
3. Start the backend, then launch the development build once with `--es sceneApiUrl http://100.x.y.z:3000`. It remembers the address.
4. Test it on Wi-Fi first. Then turn the phone's Wi-Fi off and press Explore, which proves it works over mobile data.
5. Keep the PC awake and online for the whole walk. Plain HTTP over Tailscale is acceptable for a development build because the link itself is encrypted.

**Walk mode** is the switch on the main screen. It needs a backend address, so it works in a development build, and in a release build only if that was built with an address (section 4). A release build without one shows "This build has no story server" and makes no calls. While it is on, the app asks for a scene once for each new square you enter, up to 20 times per run. Going back to a square shows its remembered scene with no request. It works only while the app is open: it stops when the app goes to the background and says so on return. Turning it off and on again starts a new count. Check that Tailscale is connected on the phone before you leave, because it can disconnect without a warning.

Wireless debugging only works on your Wi-Fi, so you cannot read logs while you are out. Before you leave, enlarge the phone's log buffer and clear it, which resets at reboot. Read it when you are back.

```powershell
& $adb logcat -G 16M
& $adb logcat -c
```

## 7. The development controls

| Control | What it does |
|---|---|
| Explore here | Asks the backend for a scene for the square you stand in. Wait about 15 seconds between presses if the rate limit is 4 a minute. |
| Readout (top left) | The heading, the phone's compass, the frame rate. |
| Position box | Metres east and north of the middle of the square, the GPS accuracy and the speech state. |
| North, East, South, West 10 m | Move 10 m, up to 30 m from the middle. This takes over from the GPS. |
| Middle | Stand in the middle of the square, where the Flutter view is drawn from. |
| Use GPS | Hand control back to the GPS. |
| Setting (top right) | Step through the six settings and a plain view without walking. |
| Walk mode (switch) | Turns walk mode on or off. See section 6. In every build. |
| Move 150 m north | Moves the view 150 m north, past a square edge, to test walk mode indoors. Does nothing in a release build. |
| Real position | Goes back to the real GPS position after Move 150 m north. Does nothing in a release build. |

A square is about 110 m north to south and 50 to 55 m east to west at Finnish latitudes. A scene changes when you press Explore, or, with walk mode on, when you enter a new square. Without walk mode, crossing into a new square gives no new scene, so the old scenery stays.

## 8. Checking privacy

- **Permissions** of a built app: `& "$env:LOCALAPPDATA\Android\Sdk\build-tools\<version>\aapt.exe" dump permissions <apk>`. Expect `INTERNET`, `ACCESS_NETWORK_STATE`, `ACCESS_FINE_LOCATION`, `ACCESS_COARSE_LOCATION` and Unity's own internal receiver permission, and nothing else.
- **Coordinates in the log.** After a run, `adb logcat -d > run.log` and search the app's own lines for numbers that look like positions. The phone's log is very noisy, so look at lines with the `Unity` tag or the package name, and read what matches before deciding. Sensor sampling rates and power records look like coordinates to a simple search and are not. Do not paste any real position into a document or chat.
- **The backend's log** holds events, sources and timings only. It must never hold a position.
- **A release build made without an address must make no calls:** launch it with an `http://` address, press Explore, and check that the backend's log gains no line. A release build made with an address calls only that `https://` address.
- **The development build logs its network addresses at startup**, and announces itself on the local network. A release build does not (checked on 3 December 2026). Both print one engine line with the phone model and Android version. Walk mode logs event names only, never a square or a position.

## 9. Troubleshooting

| Problem | Likely cause and fix |
|---|---|
| The phone is not listed by `adb devices` | Wireless debugging dropped. Turn it off and on again on the phone, or use a USB cable. |
| "Could not reach the story server" | No address was given (a release build, or a new development build), the backend is stopped or the PC is asleep, the address is wrong, or the phone is not on the same network or tailnet. The app waits 30 seconds before giving up. |
| "The story server had a problem" | The backend answered with an error. |
| "The story server is busy right now" | A burst of presses hit the rate limit (HTTP 429). Wait a minute. |
| "No internet connection" | The phone reports no connection at all. It is shown at once and nothing is sent. Turn on Wi-Fi or mobile data. A phone with a VPN on (such as Tailscale) can still report a connection, and then you get "Could not reach the story server" instead. |
| "Still looking for your story..." | A request has waited 8 seconds. It is not a failure yet. The app gives up after 30 seconds. |
| "Walk limit reached (20 new scenes)" | The run has used its 20 automatic requests. Turn walk mode off and on again to start a new count. |
| "Walk mode stopped because the app went to the background" | Walk mode works only while the app is open. Turn it on again. |
| "Location is turned off" or "Location permission is blocked" | Turn GPS on, or allow location for GeoStory in the phone's app settings, then turn walk mode on again. |
| "This build has no story server" | A release build made without an address, which makes no network calls. This is expected. |
| Every scene is "The Quiet Shore" | That is the fixed fallback. Look in the backend's log for `ai_call_failed`. `ai_http_401` means the AI key is expired or wrong. Replace it and restart the backend, because a running backend keeps its old key. |
| The same title keeps coming back | The AI repeats titles for similar squares. That is a prompt question for the backend, not a bug in the app. |
| No speech | Volume is down, the voice for the language is not installed, or the language was changed after the app started. |
| The test behaves like the old version | The install did not happen. Check the installed build as in section 5. |
| Unity says the project is already open | Close the editor before a batch build or test run. |
| Shapes are magenta | A material whose shader the build left out. The scenery takes its material from a reference held in the scene. Do not make materials from `Shader.Find`. |
| Sizes look wrong or the ground is missing | Do not use Unity's own `.fbx` primitive meshes. They differ from the old primitives. The scenery makes its own in `PrimitiveMeshes.cs`. |

## 10. Rules that always apply

- Positions are rounded to 3 decimals before anything sends them, and the backend rounds again. The network code accepts only a rounded position.
- Raw coordinates are never stored, logged, shown or sent.
- The app never calls the AI. Only the backend does, and the key is never in the app.
- Plain HTTP is for development builds only.
- Logs hold event names, status codes and timings only.
- A person reviews location and network code before it is merged.
