# GeoStory: Android POC (stand-alone guide)

A self-contained guide to building the first proof of concept (POC) on Android. It can be used on any computer without the rest of the project files. It is a slice of the larger [GeoStory architecture plan](../Architecture/GeoStory-Architecture.md) (optional reading).

---

## 1. Goal of the POC

Prove the core idea end to end with the least possible work:

> The phone reads its GPS position, an AI writes a short story scene for that place, and the app shows it as text and reads it aloud.

**Success criteria (done when all are true):**
- [ ] The app runs on a real Android phone and asks for location permission ("while using the app").
- [ ] Pressing a button gets the current position and fetches a scene for it.
- [ ] A title and a short scene text (2–4 sentences) appear on screen.
- [ ] The scene is read aloud via Android text-to-speech.
- [ ] Walking to a clearly different place (a few hundred metres) gives a different scene.
- [ ] The AI key is **not** inside the app, and the raw coordinates are **never** sent to the server.

**Out of scope for the POC:** map, login, database, story graph, AR, multiplayer, offline packs, cloud hosting.

---

## 2. How it works

```
[ ANDROID PHONE (Flutter app) ]
    GPS -> round to ~100 m -> POST /scene
    show title + text, speak text (Android TTS)
          |
          |  HTTP (local network, dev only)
          v
[ BACKEND (Node.js, runs on your PC) ]
    POST /scene
      1. validate + round input
      2. fixed prompt template (no user identifiers)
      3. call AI model (key from environment variable)
      4. validate JSON -> return {title, text, mood}
          |
          v
[ AI PROVIDER (OpenAI / Azure OpenAI / Ollama) ]
```

**Privacy rules for the POC (keep from day one):**
1. Raw GPS stays on the phone. Only coordinates rounded to 3 decimals (about 100 m) are sent.
2. The prompt contains no user identifier, device ID or name.
3. The AI key lives only in the backend environment, never in the app or in Git.
4. The backend does not log coordinates.

---

## 3. What you need

### 3.1 Software on your computer (one-time)

| Item | Notes |
|---|---|
| **Android Studio** (includes Android SDK and JDK) | https://developer.android.com/studio. On Windows: `winget install Google.AndroidStudio` |
| **Flutter SDK** | Follow https://docs.flutter.dev/get-started/install, then run `flutter doctor` and fix what it reports |
| **Node.js 20+** | https://nodejs.org (for the backend) |
| **Git** | https://git-scm.com |
| Code editor | VS Code with the Flutter extension, or Android Studio |

Windows, macOS and Linux all work for building the Android app. (iOS builds would need a Mac and are not part of this POC.)

### 3.2 Hardware

| Item | Notes |
|---|---|
| **Android phone** (Android 8+) with a USB cable | Strongly recommended: real GPS and real text-to-speech |
| Alternative: Android Emulator | Works, but you must set the location by hand in the emulator's *Extended controls → Location*. Speech depends on the system image. |

On the phone, enable **Developer options → USB debugging** (tap *Build number* 7 times in *About phone*).

### 3.3 AI access (choose one)

| Option | What you need | Notes |
|---|---|---|
| **OpenAI API** | API key from https://platform.openai.com | Easiest start; a small, cheap model is enough |
| **Azure OpenAI (EU Data Zone)** | Azure subscription, deployed model, endpoint + key | Matches the long-term plan |
| **Ollama (local)** | Ollama installed, a model pulled (e.g. an 8B instruct model) | Free and fully local, but slower and weaker in Finnish |

> Use **your own personal** accounts and keys on a personal computer. Don't reuse employer credentials, subscriptions or tenants.

### 3.4 Decisions to make before starting

| Decision | Suggested default |
|---|---|
| AI provider | OpenAI API for speed; move to Azure OpenAI later |
| Scene language | English first, then add Finnish (a language parameter in the prompt) |
| Test device | Physical phone |
| Theme of the story | The scene setting is picked from a fixed list of six settings (see section 5), based on the rounded position |

---

## 4. Setup steps

1. **Install** Android Studio, then open it once and let it download the Android SDK. In *Settings → Languages & Frameworks → Android SDK*, ensure an SDK Platform and *Command-line Tools* are installed.
2. **Install the Flutter SDK (Windows):**
   1. Download the Flutter SDK zip file from https://docs.flutter.dev/install/manual.
   2. Extract it to a folder whose path has no spaces or special characters, for example `C:\src\flutter`. Don't use `C:\Program Files`, because Flutter needs write access to its own folder.
   3. Add the `bin` folder to your user `PATH` environment variable:
      1. Press **Win**, type `environment variables`, and open **Edit environment variables for your account**.
      2. Under *User variables*, select **Path**, then click **Edit → New**.
      3. Enter `C:\src\flutter\bin` (or your own folder path), then click OK on all windows.
   4. Restart VS Code and any open terminals, so they load the new `PATH`.
   5. In a new terminal, check the installation:
      ```
      flutter --version
      flutter doctor
      ```
   All Android items should be green. If `flutter` is not recognized, the `PATH` entry is missing or the terminal was opened before you changed it.

   On macOS or Linux, follow the manual install guide and add the `bin` folder to your shell profile, for example `export PATH="$PATH:$HOME/development/flutter/bin"` in `~/.zshrc` or `~/.bashrc`.
3. **Connect the phone** via USB, accept the debugging prompt, and verify:
   ```
   flutter devices
   ```
4. **Create the AI key** with your chosen provider and store it in an environment variable or in `services/scene_api/.env`, which is excluded by the repository-root `.gitignore`. Never put the key in the app, in code, or in a file that Git tracks. The variable name depends on your provider (OpenAI is used as the example here).
   - **Temporary** (current PowerShell window only): `$env:OPENAI_API_KEY = "<your-api-key>"`
   - **Permanent** for your Windows account: open *Edit environment variables for your account*, click **New** under *User variables*, enter the name `OPENAI_API_KEY` and paste the key as the value. Restart VS Code afterwards.
   - **From the `.env` file:** the backend does not read `.env` by itself, and `npm start` ignores it. Start the backend from `services/scene_api` with `node --env-file=.env src/server.js` instead of `npm start`. A key already set in the terminal wins over the file.
5. **Create the project skeleton:**
   ```
   mkdir geostory-poc
   cd geostory-poc
   flutter create apps/mobile_2d
   mkdir services\scene_api
   ```
6. **Add Flutter packages** (in `apps/mobile_2d`):
   ```
   flutter pub add geolocator flutter_tts http
   ```
7. **Android permissions** in `apps/mobile_2d/android/app/src/main/AndroidManifest.xml` (inside `<manifest>`):
   ```xml
   <uses-permission android:name="android.permission.INTERNET"/>
   <uses-permission android:name="android.permission.ACCESS_COARSE_LOCATION"/>
   <uses-permission android:name="android.permission.ACCESS_FINE_LOCATION"/>
   ```
   For **development only**, plain-HTTP traffic to your PC needs `android:usesCleartextTraffic="true"` in `android/app/src/debug/AndroidManifest.xml`, not in the main manifest, so release builds never allow plain HTTP. Remove it once the backend runs over HTTPS.
8. **Backend:** the scene API is in `services/scene_api`. Install its packages, run the tests, then start it:
   ```
   cd services\scene_api
   npm install
   npm test
   npm start
   ```
   Set `OPENAI_API_KEY` (step 4) in the same terminal before `npm start`, or, if you keep the key in `.env`, start the backend with `node --env-file=.env src/server.js` instead. Optional settings: `OPENAI_MODEL` (default `gpt-6-luna`), `PORT` (default `3000`) and `RATE_LIMIT_PER_MINUTE` (default `10`). Without a key, the server still runs and returns fallback scenes.

---

## 5. Backend contract

### `POST /scene`

Request:
```json
{ "lat": 61.123, "lon": 25.456, "lang": "en", "timeOfDay": "evening" }
```

Rules:
- Reject anything that is not a number in range, and round `lat`/`lon` to 3 decimals again server-side.
- Don't log the body.
- Rate limit (for example 10 requests per minute per IP) and set a body size limit.

Response (validated against this schema before returning):
```json
{
  "title": "The Whispering Shore",
  "text": "Mist curls over the water as an old lantern flickers by the path...",
  "mood": "mysterious",
  "setting": "lakeside_village"
}
```

`title`, `text` and `mood` come from the AI and are validated. `setting` is added by the backend from the rounded position, not by the AI, so it is also present on cached and fallback scenes. It is one of `lakeside_village`, `pine_forest`, `stone_harbour`, `windmill_meadow`, `lookout_hill` or `village_square`. The graphical POC (section 12) uses it to draw the scenery.

### Prompt template (fixed, no free user text)

```
System:
You write short scenes for a family-friendly story game.
Output ONLY JSON: {"title": string, "text": string, "mood": string}.
"text" has 2-4 sentences, max 60 words, in language "{lang}".
Never mention real people, brands, or addresses. No violence or scary content.

User:
Theme: {setting}.
Time of day: {timeOfDay}.
Area code: {roundedLat},{roundedLon}.
Write the scene.
```

`{setting}` comes from a fixed list (prompt version `scene-v2`), so no user text enters the prompt:

1. a mysterious lakeside village
2. a quiet pine forest with winding trails
3. an old stone harbour with small fishing boats
4. a sunny meadow with a creaky windmill
5. a hilltop with an old lookout tower
6. a cosy village square with a clock tower

The setting is chosen from the rounded position. The same square always gets the same setting, and squares next to each other (north or east) always get different ones, so moving about 100 m changes the setting.

The same rounded coordinates should give the same kind of scene, so a simple in-memory cache keyed by the rounded coordinates, language and time of day saves cost and speeds up repeat requests.

**Optional improvement (second iteration):** look up public map context for the area (park, water, forest, road) from OpenStreetMap through the Overpass API, and put it in the prompt ("Surroundings: water, forest"). This makes scenes match the real place better.

### Failure behaviour
If the AI call fails or the output doesn't match the schema, return a fixed fallback scene so the app never shows an empty screen. The same applies when the text breaks the content rules: violence or scary content, brand names, or real addresses. These checks live in `services/scene_api/src/guardrails.js` and are covered by tests. They are a basic safety net, not a full moderation service.

---

## 6. App behaviour (one screen)

1. On start, request location permission (while in use).
2. Button **"Explore here"**:
   1. Get the current position (`geolocator`).
   2. Round to 3 decimals.
   3. `POST /scene` to the backend.
   4. Show the title and text.
   5. Speak the text with `flutter_tts` (set language to match, e.g. `fi-FI` or `en-US`).
3. Buttons: **Stop / Replay speech**.
4. Show clear messages for: permission denied, GPS off, no network, server error.

**Backend address while developing:**

| Setup | URL the app should use |
|---|---|
| Real phone, same Wi-Fi as PC | `http://<PC-LAN-IP>:3000` (allow port 3000 in the PC firewall) |
| Real phone over USB | run `adb reverse tcp:3000 tcp:3000`, then use `http://localhost:3000` |
| Android emulator | `http://10.0.2.2:3000` |

---

## 7. Suggested folder structure

```
geostory-poc/
├─ apps/
│  └─ mobile_2d/          # Flutter app
├─ services/
│  └─ scene_api/          # Node.js backend
│     ├─ src/            # server, validation, AI client, cache
│     ├─ .env             # services/scene_api/.env; NOT committed (AI key)
│     └─ package.json
├─ .gitignore             # include .env, node_modules, build outputs
└─ README.md
```

---

## 8. Test checklist

| Test | Expected |
|---|---|
| First launch | Permission dialog appears; "while using the app" works |
| Press "Explore here" outdoors | Scene appears in a few seconds and is spoken |
| Walk 300+ m and press again | A different scene |
| Deny permission | A friendly message, no crash |
| Turn off Wi-Fi/data | A friendly error message |
| Stop the backend | Fallback scene or error message, no crash |
| Inspect the APK / Git history | No API key anywhere |
| Backend logs | No coordinates |

---

## 9. Troubleshooting

| Problem | Likely cause and fix |
|---|---|
| `flutter` is not recognized in the terminal | The Flutter `bin` folder is missing from `PATH` (step 2). Add it, then restart VS Code |
| `flutter doctor` reports Android problems | Follow the fix that `flutter doctor` suggests for each Android item, then run it again |
| Phone not listed in `flutter devices` | Use a data-capable USB cable, enable USB debugging, accept the RSA prompt, set USB mode to "File transfer" |
| App can't reach the backend | Check the URL from the table in section 6, check the firewall, and confirm `usesCleartextTraffic` is set for development |
| No speech | Install/enable a TTS engine and voice for the chosen language in Android *Settings → System → Languages → Text-to-speech* |
| Emulator gives the same location every time | Set the location in the emulator's *Extended controls → Location* |
| AI output isn't valid JSON | Use the provider's structured/JSON output mode and keep the schema check with fallback |

---

## 10. After the POC works: the next steps

1. Add a **map** (MapLibre) with the player's position.
2. Add **geofenced story points** and a simple story graph (the shared story-pack format from the architecture plan).
3. Pre-generate scenes for a defined area instead of calling the AI on every request.
4. Move the backend to **HTTPS** (Azure Container Apps or a self-hosted server) and remove cleartext traffic.
5. Add the **stay-pass** identity, then device attestation (Play Integrity).
6. Add better voice quality (cloud TTS) and Finnish content review.

---

## 11. Handy prompt for GitHub Copilot on the other computer

> Create a minimal Android proof of concept in this repository. Part 1: a Flutter app in `apps/mobile_2d` with one screen: it requests "while using the app" location permission, and an "Explore here" button reads the GPS position, rounds latitude and longitude to 3 decimals, sends them with `lang` and `timeOfDay` to `POST /scene` on a configurable base URL, shows the returned title and text, and reads the text aloud with `flutter_tts`. Handle permission denied, GPS off, network and server errors. Part 2: a Node.js (Express) backend in `services/scene_api` with `POST /scene` that validates and rounds the input, calls an AI model using a key from an environment variable with the fixed prompt template in section 5 of `GeoStory-Android-POC.md`, validates the JSON output (`title`, `text`, `mood`), caches by rounded location, language and time of day, returns a fallback scene on failure, applies rate limiting, and never logs coordinates. Keep the API key out of the app and out of Git. Add a README with run instructions.

---

## 12. Graphical POC (branch `graphical-poc`)

The graphical POC builds on the button-only POC above. It adds a drawn scenery view and a walk mode that fetches a scene automatically when you enter a new square. It is developed on the `graphical-poc` branch; `main` keeps the button-only version.

### 12.1 What it does

| Feature | Behaviour |
|---|---|
| **Scenery view** | A 5 x 5 grid of the rounded squares around you, drawn inside the app. North is up. Unexplored squares are foggy with clouds. A visited square shows detailed scenery for its setting: a lakeside village with cottages and a dock, a pine forest with a trail, a stone harbour with boats and a lighthouse, a windmill meadow with flowers, a lookout hill with a tower, or a village square with a fountain and a clock tower. Tiles of the same setting differ in small details, and the details never change between redraws. Your square has a blue border and a marker. |
| **Looking back** | Drag the map to look at squares you have visited. The map stays where you drag it, and a **Recenter** button brings it back to your square. You cannot drag further than one square beyond the squares you have explored. Dragging the map does not scroll the page. Visited squares are remembered for this app run only. |
| **Look around** | A first-person view of the current square, with a sky, hills and objects for its setting. It turns with the phone's compass, or by dragging, and objects come closer or move past as you walk inside the square (section 12.7). |
| **Walk mode** | A switch on the main screen. When it is on, the app follows your position (an update every 20 m or so of movement). When you enter a square that has no scene yet, it fetches one automatically, shows it and reads it aloud. |
| **Explore here** | Still works as a one-off request for where you are now. |
| **Revisiting a square** | Shows the scene from memory and reads it aloud. No new request is made. |
| **Foreground only** | Walk mode works only while the app is open. It stops when the app goes to the background, and a message explains this when you return. There is no background location permission. |

A square is 0.001 degrees, which is about 110 m north-south and about 50 m east-west at Finnish latitudes. The view draws squares as equal squares to keep it simple.

### 12.2 Cost and privacy

- **Cost limits:** at most 20 automatic requests per walk-mode run (the counter restarts when you turn walk mode on again), one request at a time, scenes remembered per square in the app, the backend cache per rounded location, and the backend rate limit.
- **Rounding is unchanged:** positions are rounded to 3 decimals on the phone before anything else uses them, and the backend rounds again.
- **No walk history is stored or sent.** Visited squares are kept in memory only and are gone when the app closes.
- **No map tiles.** The scenery is drawn on the phone and needs no network, so no third party learns which area you are in.
- **Compass:** the look-around view uses the compass direction, which is not a location. It is never stored or sent, and it is read only while the app is open.
- **Position inside the square:** to move the objects as you walk, the look-around view reads your position more often (about every 2 m) and keeps only how many metres you are from the middle of the square. This finer position stays on the phone, in memory, and is only used to draw the view. It is never stored, logged or sent, it is read only while the view is on screen and the app is open, and it needs no new permission.
- **Debug builds only:** the "Move 150 m north" buttons also work in walk mode. Each press enters a new square, so you can test indoors. Four more buttons, **Step 10 m north / east / south / west**, move you 10 m inside the current square, so you can test the look-around movement indoors (GPS indoors is often only accurate to about 100 m and cannot show a short walk). You can go at most 30 m from the middle of the square. After the first step the real position inside the square is ignored; **Reset** gives control back to it. A debug line under the look-around view shows where the app thinks you are. Release builds do not include any of these.

### 12.3 Backend change

The backend returns a `setting` id with every scene (see section 5). It is chosen from the rounded position, so the app does not repeat that logic. An unknown id is drawn as a plain tile, so a newer backend cannot break the app.

### 12.4 How it is built

Files in `apps/mobile_2d/lib`:

| File | Purpose |
|---|---|
| `explore_screen.dart` | The screen: Explore here, the walk-mode switch, the scenery view and the scene |
| `world_view.dart` | `WorldState`, the `WorldViewBuilder` type and the drawn scenery |
| `squares.dart` | `SquareId` (a rounded square) and the grid of squares around you |
| `walk_session.dart` | Visited squares and the request limit, kept in memory only |
| `location_service.dart` | Adds a stream of rounded position updates, while the app is open |
| `scene.dart` | Scene parsing, including the setting id |
| `scenery_painter.dart` | Draws the scenery tiles and the fog, with small stable variations per square |
| `world_camera.dart` | Where the view is looking: follows you, or stays where you dragged it |
| `compass_service.dart` | Works out the heading from the accelerometer and magnetometer, and smooths it |
| `panorama.dart` | The objects around you for a setting and square, and the direction maths |
| `panorama_painter.dart` | Draws the sky, hills, ground and objects of the first-person view |
| `look_around_view.dart` | The look-around widget: compass, walking, dragging and background handling |
| `square_motion.dart` | Where you stand inside the square, in metres from its centre, and the smoothing of it |

### 12.5 Adding a real map later

The screen draws its world view through a `WorldViewBuilder` function, which receives the current square and the scenes visited so far. A real map can be added by supplying another builder; the walk logic does not change. Before doing that:

1. **Privacy review of the tile source.** Map tile requests reveal the area to the tile server. Prefer self-hosted or offline tiles (for example MapLibre, as in section 10), and never send raw coordinates.
2. **Approval of the new dependency** and a check of its licence, tile licence and attribution rules.

### 12.6 Running and testing

1. Start the backend (section 4, step 8), then connect the phone and run the app as before.
2. Outdoors, turn on **Walk mode**, allow location "while using the app", and walk.
3. Indoors, use a debug build, the **Move 150 m north** button to enter new squares, and the **Step 10 m ...** buttons to move inside a square.

| Test | Expected |
|---|---|
| Turn on walk mode outdoors | The permission dialog appears on first use; the switch stays on; your marker appears after the first position |
| Walk about 150 m | A loading indicator, then a new scene that is read aloud; the square you left shows scenery |
| Walk back to the first square | Its earlier scene is shown without a new request (the backend log shows no new `scene_served`) |
| Press the Home button or switch to another app | Walk mode stops; a message explains this when you return |
| Enter more than 20 new squares in one run | A message says the walk limit is reached |
| Stop the backend, then walk to a new square | A friendly error; the next update retries |
| Debug build: press **Move 150 m north** in walk mode | A new square and a new scene |
| Drag the map after visiting several squares | The map moves with your finger and the page does not scroll; **Recenter** appears and returns the view to your square |
| Press **Explore here** | A **Look around** view appears under the map, with a sky, hills and objects for the square's setting |
| Hold the phone upright and turn around slowly | The view turns with you; the label shows the direction, for example "Facing NE (45°)" |
| Drag the look-around view sideways | The view turns and the **Compass** switch goes off; switching it on gives control back to the compass |
| Press the Home button, then return | The compass and the position reading stop while the app is hidden and start again when you return |
| Face an object in the view and walk towards it for 20-30 m | It gets bigger and lower on the screen; walking past it makes it slide sideways and then out of view |
| Stand still | The view settles. Small GPS jumps of a few metres move objects only a little |
| Debug build: press **Step 10 m north** two or three times after **Explore here** | The objects ahead glide closer and get bigger; the debug line under the view shows the new position, for example "20 m north and 0 m east" |
| Debug build: press **Step 10 m east**, then **Step 10 m west** twice | Objects slide sideways and back; the position never goes beyond 30 m from the middle |
| Debug build: press **Reset** | The steps are cleared and the real position is used again |

### 12.7 Look-around view

The look-around view shows the current square from the inside, as if you were standing in it, and turns when you turn.

- **What you see:** a first-person view with a sky that follows the time of day (morning, afternoon, evening, or night with stars and a moon), hills on the horizon, and objects for the square's setting: cottages and a lake; pine trees and a trail; a harbour with boats and a lighthouse; windmills and flowers; lookout towers; a village square with houses, a clock tower and a fountain. Objects are placed around you by compass direction and distance, so nearer ones are bigger and lower on the screen. This is a 2.5D drawing, not a real 3D world.
- **Turning:** the view follows the phone's compass. Hold the phone upright, like a camera, and turn around. If the compass is off or not available, drag the view sideways. Dragging switches the compass off; the **Compass** switch turns it back on.
- **Same square, same view:** the arrangement of objects comes from the square, so it is the same each time you return, and different in the next square.
- **Privacy:** the compass direction is not a location. It is used only to draw the view, and it is never stored or sent. The compass is read only while the app is open and stops when the app goes to the background. No new Android permission is needed.
- **New package:** `sensors_plus` (BSD-3-Clause licence) reads the accelerometer and magnetometer. The heading is worked out in the app, in `compass_service.dart`.
- **Walking:** objects stand at fixed spots in the square, up to about 50 m from its centre. As you walk, the app works out where each object is from where you stand, so objects ahead get closer and bigger, and ones you pass move to the side and then behind you. Each GPS reading moves you only part of the way, which smooths out jumps. If the position is not available, you stay in the middle of the square.
- **Limits:** the heading is less accurate near metal or magnets and in some buildings, and phone GPS is only accurate to about 5-10 m, so objects may drift a little. The objects are still drawings at fixed spots; the arrangement changes when you enter a new square. Real 3D, and AR with the camera, are covered in the [Unity plan](../Architecture/GeoStory-Unity-Plan.md).
