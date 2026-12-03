# GeoStory: testing a release build against your own Azure

**Status:** draft directions, written 3 December 2026. They have not been run in Azure yet. This is a test setup, not a production design. The options for a real release host, including on-premises, are in the [release host options](GeoStory-Release-Host-Options.md). Where the Unity app is built and run is in the [build guide](../Developer/GeoStory-Unity-Build-Guide.md).

**What this gives you:** the scene API running on the internet over HTTPS in an EU region, and a release APK that uses it, so you can try a release install the way a customer's phone would.

## 1. Before you start

- **An Azure subscription of your own** that you may spend money in. Set a budget alert in the Azure portal first.
- **The AI provider is a separate decision** (AGENTS.md section 10). The backend currently reads an OpenAI-style key. For the first tests, run without a key: the backend then answers with its fixed, free fallback scene. Every new AI scene costs money, so when you add a key later, use one with a spending cap.
- **Test data only.** Use made-up coordinates, or your own square. No real guest data, no real room or booking numbers.
- **The release build needs the build-time address.** A release build has no address of its own. It uses the https address given in the `GEOSTORY_RELEASE_SCENE_API_URL` variable when it is built (section 5). With no address it makes no network calls.

## 2. Set up Azure (once)

Commands are PowerShell. Replace `<SUBSCRIPTION_ID>` with your own.

```powershell
winget install -e --id Microsoft.AzureCLI
az login
az account set --subscription "<SUBSCRIPTION_ID>"
az extension add --name containerapp --upgrade
az provider register --namespace Microsoft.App
az provider register --namespace Microsoft.OperationalInsights
az group create --name rg-geostory-test --location swedencentral
```

Sweden Central keeps the data in the EU. The group holds everything, so deleting it later removes everything.

## 3. Deploy the scene API

A source deploy uploads the whole folder, and `services\scene_api` holds your `.env` file with the key. **Deploy from a clean copy:** copy `services\scene_api` to an empty folder and leave out `.env` and `node_modules`. Then, from that folder:

```powershell
az containerapp up --name geostory-scene-test --resource-group rg-geostory-test --location swedencentral --environment geostory-test-env --source . --ingress external --target-port 3000 --min-replicas 0 --max-replicas 1 --env-vars PORT=3000 RATE_LIMIT_PER_MINUTE=4
```

- `--max-replicas 1` caps the cost. `--min-replicas 0` lets the app scale to zero when nobody uses it, so the first request after a pause is slow.
- Azure builds the Node app for you, so no Dockerfile is needed. (A Dockerfile would be a separate change for you to approve.)
- Get the public address:

```powershell
az containerapp show --name geostory-scene-test --resource-group rg-geostory-test --query properties.configuration.ingress.fqdn -o tsv
```

The address is `https://` followed by that name. Azure provides the certificate.

## 4. Smoke test

```powershell
$body = '{"lat":61.123,"lon":25.457,"lang":"en","timeOfDay":"night"}'
Invoke-RestMethod -Uri "https://<FQDN>/scene" -Method Post -ContentType "application/json" -Body $body
```

Without a key you get the fixed fallback scene. Watch the backend's log while you test:

```powershell
az containerapp logs show --name geostory-scene-test --resource-group rg-geostory-test --type console --follow
```

Check that the lines hold events and status codes only (`scene_served`, `source`, `status`, `durationMs`) and **no coordinates**. This is the same check as in the [Unity privacy review](../privacy/GeoStory-Unity-Privacy-Review.md).

**Adding the AI key later:** enter it in the Azure portal, under the container app's secrets, not on the command line, so it stays out of your shell history. Then set `OPENAI_API_KEY` to refer to that secret. Never put a key in a chat, a commit or a document.

## 5. Build and install the release APK

Close the Unity editor first. In the same PowerShell window:

```powershell
$env:GEOSTORY_RELEASE_SCENE_API_URL = "https://<FQDN>"
$p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList "-batchmode","-nographics","-quit","-projectPath","$PWD\apps\mobile_ar","-executeMethod","LakesideBuild.Build","-logFile","$env:TEMP\build.log"
Select-String "$env:TEMP\build.log" -Pattern "LakesideBuild: ","error CS"
```

- The address must be `https://`. Anything else stops the build with an error, so a typo cannot quietly give a build with no server.
- Only the release build gets the address. The development build still takes its address from the launch command. The address is written into the scene for the build and cleared again afterwards, so it does not end up in Git.
- Install and check it is the release build (`DEBUGGABLE` must be absent):

```powershell
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
& $adb install -r .\apps\mobile_ar\Builds\Android\GeoStoryAR.apk
& $adb shell dumpsys package com.geostory.mobilear | Select-String pkgFlags
& $adb shell am start -n com.geostory.mobilear/com.unity3d.player.UnityPlayerGameActivity
```

## 6. What to check on the release install

| Check | Expected |
|---|---|
| Explore here | A scene arrives and is read aloud. The backend log shows `scene_served` |
| Phone on mobile data, Wi-Fi off, Tailscale off | Still works. This proves the public HTTPS path and not your home network |
| Walk mode | The switch turns on (it no longer says "no story server"). New squares give scenes, up to 20 per run |
| A build made **without** the variable | Shows "This build has no story server", and the backend log gains no line |
| Backend log | Events and status codes only, no coordinates |
| Phone log (`adb logcat -d -s Unity`, time stamps removed) | Event names only, no coordinates |

## 7. Costs and cleanup

Idle, the setup costs little, but it is not free: the log workspace and any traffic or AI calls are billed. Keep the budget alert on. When the test is over, delete the group, which removes everything in it (this cannot be undone, so run it only when you are sure):

```powershell
az group delete --name rg-geostory-test --yes
```
