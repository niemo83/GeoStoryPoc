# GeoStory: julkaisuversion testaus omassa Azuressa

**Tila:** luonnos ohjeiksi, kirjattu 3.12.2026. Ohjeita ei ole vielä ajettu Azuressa. Tämä on testikokoonpano, ei tuotantosuunnitelma. Todellisen julkaisupalvelimen vaihtoehdot, omat tilat mukaan lukien, ovat [julkaisupalvelimen vaihtoehdoissa](GeoStory-Release-Palvelinvaihtoehdot-FI.md). Unity-sovelluksen rakentaminen ja ajaminen on [rakennusoppaassa](../Developer/GeoStory-Unity-Rakennusopas-FI.md).

**Mitä tämä antaa:** kohtaus-API:n internetissä HTTPS-yhteydellä EU-alueella ja julkaisu-APK:n, joka käyttää sitä, jotta voit kokeilla julkaisuasennusta samalla tavalla kuin asiakkaan puhelin.

## 1. Ennen aloitusta

- **Oma Azure-tilaus,** johon saat käyttää rahaa. Aseta ensin budjettihälytys Azure-portaalissa.
- **Tekoälyn palveluntarjoaja on erillinen päätös** (AGENTS.md:n luku 10). Taustapalvelu lukee nyt OpenAI-tyylistä avainta. Ensimmäisissä testeissä aja ilman avainta: silloin taustapalvelu vastaa kiinteällä, ilmaisella varakohtauksella. Jokainen uusi tekoälykohtaus maksaa, joten kun lisäät avaimen myöhemmin, käytä avainta, jolla on kulukatto.
- **Vain testidataa.** Käytä keksittyjä koordinaatteja tai omaa ruutuasi. Ei oikeaa vierasdataa, ei oikeita huone- tai varausnumeroita.
- **Julkaisuversio tarvitsee rakennusaikaisen osoitteen.** Julkaisuversiolla ei ole omaa osoitetta. Se käyttää https-osoitetta, joka annetaan muuttujassa `GEOSTORY_RELEASE_SCENE_API_URL` rakennettaessa (luku 5). Ilman osoitetta se ei tee verkkokutsuja.

## 2. Azuren valmistelu (kerran)

Komennot ovat PowerShellia. Korvaa `<SUBSCRIPTION_ID>` omallasi.

```powershell
winget install -e --id Microsoft.AzureCLI
az login
az account set --subscription "<SUBSCRIPTION_ID>"
az extension add --name containerapp --upgrade
az provider register --namespace Microsoft.App
az provider register --namespace Microsoft.OperationalInsights
az group create --name rg-geostory-test --location swedencentral
```

Sweden Central pitää tiedot EU:ssa. Ryhmä sisältää kaiken, joten sen poistaminen myöhemmin poistaa kaiken.

## 3. Kohtaus-API:n julkaisu

Lähdekoodin julkaisu lataa koko kansion, ja kansiossa `services\scene_api` on `.env`-tiedostosi avaimineen. **Julkaise puhtaasta kopiosta:** kopioi `services\scene_api` tyhjään kansioon ja jätä pois `.env` ja `node_modules`. Aja sitten siitä kansiosta:

```powershell
az containerapp up --name geostory-scene-test --resource-group rg-geostory-test --location swedencentral --environment geostory-test-env --source . --ingress external --target-port 3000 --min-replicas 0 --max-replicas 1 --env-vars PORT=3000 RATE_LIMIT_PER_MINUTE=4
```

- `--max-replicas 1` rajaa kustannuksia. `--min-replicas 0` antaa sovelluksen skaalautua nollaan, kun kukaan ei käytä sitä, joten tauon jälkeinen ensimmäinen pyyntö on hidas.
- Azure rakentaa Node-sovelluksen puolestasi, joten Dockerfilea ei tarvita. (Dockerfile olisi erillinen muutos, jonka sinä hyväksyt.)
- Hae julkinen osoite:

```powershell
az containerapp show --name geostory-scene-test --resource-group rg-geostory-test --query properties.configuration.ingress.fqdn -o tsv
```

Osoite on `https://` ja sen perässä tuo nimi. Azure tarjoaa varmenteen.

## 4. Savutesti

```powershell
$body = '{"lat":61.123,"lon":25.457,"lang":"en","timeOfDay":"night"}'
Invoke-RestMethod -Uri "https://<FQDN>/scene" -Method Post -ContentType "application/json" -Body $body
```

Ilman avainta saat kiinteän varakohtauksen. Seuraa taustapalvelun lokia testatessasi:

```powershell
az containerapp logs show --name geostory-scene-test --resource-group rg-geostory-test --type console --follow
```

Tarkista, että riveillä on vain tapahtumia ja tilakoodeja (`scene_served`, `source`, `status`, `durationMs`) ja **ei koordinaatteja**. Tämä on sama tarkistus kuin [Unity-sovelluksen tietosuojatarkistuksessa](../privacy/GeoStory-Unity-Tietosuojatarkistus-FI.md).

**Tekoälyn avaimen lisääminen myöhemmin:** syötä se Azure-portaalissa konttisovelluksen salaisuuksiin, ei komentoriville, jotta se ei jää komentohistoriaan. Aseta sitten `OPENAI_API_KEY` viittaamaan siihen salaisuuteen. Älä koskaan laita avainta keskusteluun, committiin tai dokumenttiin.

## 5. Julkaisu-APK:n rakentaminen ja asennus

Sulje ensin Unity-editori. Samassa PowerShell-ikkunassa:

```powershell
$env:GEOSTORY_RELEASE_SCENE_API_URL = "https://<FQDN>"
$p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList "-batchmode","-nographics","-quit","-projectPath","$PWD\apps\mobile_ar","-executeMethod","LakesideBuild.Build","-logFile","$env:TEMP\build.log"
Select-String "$env:TEMP\build.log" -Pattern "LakesideBuild: ","error CS"
```

- Osoitteen on oltava `https://`. Mikä tahansa muu pysäyttää rakennuksen virheeseen, joten kirjoitusvirhe ei voi huomaamatta tuottaa versiota, jolla ei ole palvelinta.
- Vain julkaisuversio saa osoitteen. Kehitysversio ottaa osoitteensa yhä käynnistyskomennosta. Osoite kirjoitetaan kohtaukseen rakennusta varten ja tyhjennetään sen jälkeen, joten se ei päädy Gitiin.
- Asenna ja tarkista, että kyseessä on julkaisuversio (`DEBUGGABLE`-merkin ei pidä näkyä):

```powershell
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
& $adb install -r .\apps\mobile_ar\Builds\Android\GeoStoryAR.apk
& $adb shell dumpsys package com.geostory.mobilear | Select-String pkgFlags
& $adb shell am start -n com.geostory.mobilear/com.unity3d.player.UnityPlayerGameActivity
```

## 6. Mitä julkaisuasennuksesta tarkistetaan

| Tarkistus | Odotettu |
|---|---|
| Explore here | Kohtaus tulee ja luetaan ääneen. Taustapalvelun lokissa on `scene_served` |
| Puhelin mobiilidatalla, Wi-Fi pois, Tailscale pois | Toimii yhä. Tämä todistaa julkisen HTTPS-reitin eikä kotiverkkoasi |
| Kävelytila | Kytkin menee päälle (se ei enää sano "no story server"). Uudet ruudut antavat kohtauksia, enintään 20 ajoa kohden |
| Versio, joka on rakennettu **ilman** muuttujaa | Näyttää "This build has no story server", eikä taustapalvelun lokiin tule riviä |
| Taustapalvelun loki | Vain tapahtumia ja tilakoodeja, ei koordinaatteja |
| Puhelimen loki (`adb logcat -d -s Unity`, aikaleimat poistettuina) | Vain tapahtumien nimiä, ei koordinaatteja |

## 7. Kustannukset ja siivous

Tyhjäkäynnillä kokoonpano maksaa vähän, mutta ei ole ilmainen: lokityötila sekä liikenne ja tekoälykutsut laskutetaan. Pidä budjettihälytys päällä. Kun testi on ohi, poista ryhmä, jolloin kaikki sen sisältö poistuu (tätä ei voi perua, joten aja se vasta, kun olet varma):

```powershell
az group delete --name rg-geostory-test --yes
```
