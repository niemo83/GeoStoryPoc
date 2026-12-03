# GeoStory: Unity-sovelluksen rakennus- ja ajo-opas

Miten kansion `apps/mobile_ar` Unity-sovellus (haara `unity-3d-phase3`, joka sisältää vaiheen 2) rakennetaan, testataan ja ajetaan, ja miten se osoitetaan kohtaus-API:in. Mitä se tekee ja mitä tarkistukset näyttivät, kerrotaan [vaiheen 2 havainnoissa](../Architecture/GeoStory-Unity-Vaihe2-Loydokset-FI.md) ja kävelytilasta [vaiheen 3 havainnoissa](../Architecture/GeoStory-Unity-Vaihe3-Loydokset-FI.md). Tietosuojatarkistus on kansiossa [docs/privacy](../privacy/GeoStory-Unity-Tietosuojatarkistus-FI.md). Taustapalvelusta itsestään ja tekoälyn avaimesta kerrotaan [Android-POC-oppaassa](GeoStory-Android-POC-FI.md).

Komennot ovat PowerShellia ja ne ajetaan repositorion juuresta, ellei toisin sanota. Polut käyttävät Unityn oletusasennuspaikkaa ja tavallista Android SDK -kansiota. Muuta ne, jos omasi ovat toisenlaiset.

## 1. Mitä tarvitset (kerran)

| Mitä | Huomioita |
|---|---|
| **Unity 6000.6.11f1** ja **Android Build Support** | Asennetaan Unity Hubilla. Editori on osoitteessa `C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe`. Unityn ilmainen henkilökohtainen tilaus on vain ei-kaupalliseen käyttöön. Tarkista sen nykyiset ehdot. |
| **Android SDK platform-tools** (`adb`) ja **build-tools** (`aapt`) | Yleensä kansiossa `%LOCALAPPDATA%\Android\Sdk`. |
| **Node.js 20 tai uudempi** | Taustapalvelua varten. |
| **Android-puhelin**, jossa kehittäjävalinnat ja joko USB-vianetsintä tai langaton vianetsintä | Langaton vianetsintä katkeaa usein. USB-kaapeli välttää sen. |
| **Tailscale** (valinnainen) | Vain kävelyyn oman Wi-Fin ulkopuolella, ks. luku 6. |

Unityn omien moduulien lisäksi ei käytetä yhtään Unity-pakettia, joten mitään muuta ei ladata.

## 2. Projekti

| Kansio | Mitä siinä on |
|---|---|
| `Assets/Scripts/Core/` | Tavallista C#:a ilman Unity-koodia (`GeoStory.Core`): pyöristys, 30 metrin raja ja siirtymälaskenta, kuuden asetuksen asettelut sekä puheen ja taustapalvelun osoitteen säännöt. |
| `Assets/Scripts/Net/` | Kohtausasiakas ja Explore-sessio (`GeoStory.Net`). |
| `Assets/Scripts/Scenery/` | Rakentaa miljöön yksinkertaisista muodoista. |
| `Assets/Scripts/` | Kamerassa olevat skriptit: sensorit, GPS, askeleet, puhe, Explore ja käyttöliittymä. |
| `Assets/Tests/EditMode/` | Edit Mode -testit. |
| `Assets/Editor/LakesideBuild.cs` | Rakennusskripti. Nimi on jäänne kokeilusta. Se rakentaa koko kohtauksen. |
| `Builds/Android/` | Rakennetut APK:t. Git ohittaa tämän kansion. |

## 3. Aja testit

Sulje ensin Unity-editori, koska projektin voi avata vain kerran. Sitten:

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe"
$p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList "-batchmode","-nographics","-projectPath","$PWD\apps\mobile_ar","-runTests","-testPlatform","EditMode","-testResults","$env:TEMP\tests.xml","-logFile","$env:TEMP\tests.log"
$p.ExitCode
```

Paluukoodi 0 tarkoittaa, että kaikki testit menivät läpi. Tulokset ovat tiedostossa `tests.xml` ja käännösvirheet tiedostossa `tests.log` (hae `error CS`). Testejä on 252.

## 4. Rakenna

Kaksi käännöstä, kumpikin noin 90 sekuntia, komentoriviltä editorin ollessa suljettuna:

| Käännös | Komento (`-executeMethod`) | Tiedosto |
|---|---|---|
| **Julkaisu** | `LakesideBuild.Build` | `apps/mobile_ar/Builds/Android/GeoStoryAR.apk` |
| **Kehitys** | `LakesideBuild.BuildDevelopment` | `apps/mobile_ar/Builds/Android/GeoStoryAR-dev.apk` |

```powershell
$p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList "-batchmode","-nographics","-quit","-projectPath","$PWD\apps\mobile_ar","-executeMethod","LakesideBuild.BuildDevelopment","-logFile","$env:TEMP\build.log"
Select-String "$env:TEMP\build.log" -Pattern "LakesideBuild: ","error CS"
```

`LakesideBuild: succeeded` lokissa tarkoittaa, että se onnistui. Jokainen käännös tuottaa tiedoston `Assets/Scenes/Lakeside.unity` uudelleen uusilla sisäisillä tunnisteilla, joten se näkyy Gitissä muuttuneena. Se on kohinaa, ei oikea muutos.

**Julkaisu- ja kehitysversio eroavat tarkoituksella:**

| | Julkaisu | Kehitys |
|---|---|---|
| Taustapalvelun osoite | Ei yhtään, ellei rakennettaessa annettu `https://`-osoitetta (muuttuja `GEOSTORY_RELEASE_SCENE_API_URL`, ks. [julkaisuversion testaus omassa Azuressa](../release/GeoStory-Release-Testaus-Azuressa-FI.md)). Ilman osoitetta se tekee **ei yhtään verkkokutsua**. | Annetaan käynnistyksessä ja muistetaan. Salaamaton `http://` sallitaan. |
| Lisät ruudulla | Vain kävelytilan kytkin ja sen viestit | Lukema, askelpainikkeet, Middle, Use GPS, Move 150 m north, Real position, asetusvalitsin |
| Koko | noin 21,5 Mt | noin 39 Mt |

## 5. Asenna ja aja puhelimella

```powershell
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
& $adb devices                      # puhelimen pitää näkyä tilassa "device"
& $adb install -r .\apps\mobile_ar\Builds\Android\GeoStoryAR-dev.apk
& $adb shell am start -n com.geostory.mobilear/com.unity3d.player.UnityPlayerGameActivity --es sceneApiUrl http://<osoite>:3000
```

- **Osoitteen säännöt (kehitysversiot):** käynnistyksessä annettu osoite korvaa muistetun ja tallentuu. Tyhjä (`--es sceneApiUrl ""`) unohtaa sen. Jos mitään ei anneta, käytetään muistettua. Virheellinen osoite ei anna osoitetta ja jättää muistetun rauhaan. Julkaisuversio ohittaa kaiken tämän.
- **Tarkista aina, mikä on asennettuna, ennen kuin testaat.** Jos puhelin putosi, asennus on voinut jäädä tekemättä, ja vanha versio vastaa. Kehitysversiolla näkyy tässä `DEBUGGABLE`, julkaisuversiolla ei: `& $adb shell dumpsys package com.geostory.mobilear | Select-String pkgFlags`.
- **Kieli** (englanti tai suomi) luetaan puhelimesta kerran, kun sovellus käynnistyy. Käynnistä sovellus uudelleen, kun olet vaihtanut puhelimen kielen.
- **Puhe** käyttää puhelimen omaa ääntä. Nosta äänenvoimakkuus. Suomi tarvitsee puhelimeen asennetun suomalaisen äänen.

## 6. Taustapalvelu ja kävely Wi-Fin ulkopuolella

**Käynnistä taustapalvelu** kansiosta `services/scene_api`. Se lukee asetuksensa vain ympäristöstä. `npm start` (eli `node src/server.js`) **ei** lue `.env`-tiedostoa. Näin se käynnistetään `.env`-tiedostosta niin, ettei avainta tulosteta:

```powershell
cd services\scene_api
npm install
npm test
Remove-Item Env:OPENAI_API_KEY -ErrorAction SilentlyContinue   # jo asetettu muuttuja voittaisi tiedoston
$env:RATE_LIMIT_PER_MINUTE = "4"                                # valinnainen kustannusraja, oletus on 10
node --env-file=.env src\server.js
```

Ilman avainta se toimii silti ja vastaa kiinteillä varakohtauksilla. Loki näyttää `scene_served`-rivillä `source`-arvon `ai`, `cache` tai `fallback` sekä `ai_call_failed`-rivin syyn kanssa. `ai_http_401` tarkoittaa, että tekoälypalvelu hylkäsi avaimen, esimerkiksi koska se vanheni. Älä koskaan liitä avainta keskusteluun, commitiin tai dokumenttiin.

**Omassa Wi-Fissäsi:** selvitä tietokoneen osoite komennolla `ipconfig` ja käynnistä sovellus osoitteella `http://<se osoite>:3000`. Puhelimen ja tietokoneen pitää olla samassa verkossa, ja Windowsin palomuurin pitää sallia Node yksityisissä verkoissa.

**Wi-Fin ulkopuolella Tailscalella:** yksityinen yhteys omien laitteidesi välillä, jossa mitään ei julkaista internetiin eikä reitittimestä avata porttia.

1. Asenna Tailscale tietokoneelle ja puhelimeen ja kirjaudu molemmissa samalle tilille.
2. `tailscale ip -4` tietokoneella antaa sen `100.x.y.z`-osoitteen.
3. Käynnistä taustapalvelu ja käynnistä kehitysversio kerran valitsimella `--es sceneApiUrl http://100.x.y.z:3000`. Se muistaa osoitteen.
4. Kokeile ensin Wi-Fillä. Kytke sitten puhelimen Wi-Fi pois ja paina Exploreä, mikä todistaa, että se toimii mobiilidatalla.
5. Pidä tietokone hereillä ja verkossa koko kävelyn ajan. Salaamaton HTTP Tailscalen yli on kehitysversiolle hyväksyttävä, koska itse yhteys on salattu.

**Kävelytila** on pääruudun kytkin. Se tarvitsee taustapalvelun osoitteen, joten se toimii kehitysversiossa ja julkaisuversiossa vain, jos se rakennettiin osoitteella (luku 4). Julkaisuversio ilman osoitetta näyttää "This build has no story server" eikä tee kutsuja. Päällä ollessaan sovellus pyytää kohtauksen kerran jokaiseen uuteen ruutuun, johon astut, enintään 20 kertaa ajoa kohden. Käytyyn ruutuun palaaminen näyttää sen muistetun kohtauksen ilman pyyntöä. Kävelytila toimii vain sovelluksen ollessa auki: se pysähtyy, kun sovellus menee taustalle, ja kertoo siitä paluussa. Kytkimen sammuttaminen ja uudelleen päälle kytkeminen aloittaa laskennan alusta. Tarkista ennen lähtöä, että Tailscale on yhdistetty puhelimessa, koska se voi katketa ilman ilmoitusta.

Langaton vianetsintä toimii vain Wi-Fissäsi, joten et voi lukea lokeja ulkona ollessasi. Suurenna ennen lähtöä puhelimen lokipuskuria ja tyhjennä se, jolloin asetus nollautuu uudelleenkäynnistyksessä. Lue se, kun olet takaisin.

```powershell
& $adb logcat -G 16M
& $adb logcat -c
```

## 7. Kehitysohjaimet

| Ohjain | Mitä se tekee |
|---|---|
| Explore here | Pyytää taustapalvelulta kohtauksen ruudulle, jossa seisot. Odota noin 15 sekuntia painallusten välillä, jos nopeusraja on 4 minuutissa. |
| Lukema (vasen yläkulma) | Suunta, puhelimen kompassi, ruudunpäivitys. |
| Paikkalaatikko | Metrit ruudun keskikohdasta itään ja pohjoiseen, GPS:n tarkkuus ja puheen tila. |
| North, East, South, West 10 m | Siirtää 10 m, enintään 30 m keskeltä. Tämä ottaa vallan GPS:ltä. |
| Middle | Asettaa sinut ruudun keskelle, josta Flutter-näkymä piirretään. |
| Use GPS | Palauttaa ohjauksen GPS:lle. |
| Setting (oikea yläkulma) | Selaa kuuden asetuksen ja yksinkertaisen näkymän läpi ilman kävelyä. |
| Kävelytila (kytkin) | Kytkee kävelytilan päälle tai pois. Ks. luku 6. Kaikissa versioissa. |
| Move 150 m north | Siirtää näkymän 150 m pohjoiseen ruudun reunan yli, jotta kävelytilaa voi testata sisällä. Ei tee mitään julkaisuversiossa. |
| Real position | Palauttaa todellisen GPS-sijainnin Move 150 m north -painikkeen jälkeen. Ei tee mitään julkaisuversiossa. |

Ruutu on Suomen leveysasteilla noin 110 m pohjoisesta etelään ja 50–55 m idästä länteen. Kohtaus vaihtuu, kun painat Exploreä, tai kävelytilassa, kun astut uuteen ruutuun. Ilman kävelytilaa uuteen ruutuun astuminen ei anna uutta kohtausta, joten vanha miljöö jää paikalleen.

## 8. Tietosuojan tarkistaminen

- **Rakennetun sovelluksen luvat:** `& "$env:LOCALAPPDATA\Android\Sdk\build-tools\<versio>\aapt.exe" dump permissions <apk>`. Odotettavissa ovat `INTERNET`, `ACCESS_NETWORK_STATE`, `ACCESS_FINE_LOCATION`, `ACCESS_COARSE_LOCATION` ja Unityn oma sisäinen vastaanotinlupa, eikä mitään muuta.
- **Koordinaatit lokissa.** Aja jälkeen `adb logcat -d > run.log` ja hae sovelluksen omilta riveiltä lukuja, jotka näyttävät sijainneilta. Puhelimen loki on hyvin kohinainen, joten katso rivejä, joilla on `Unity`-tunniste tai paketin nimi, ja lue osumat ennen kuin päätät mitään. Sensorien näytteenottotaajuudet ja virrankulutustiedot näyttävät yksinkertaiselle haulle koordinaateilta, mutta eivät ole. Älä liitä oikeaa sijaintia dokumenttiin tai keskusteluun.
- **Taustapalvelun loki** sisältää vain tapahtumat, lähteet ja ajat. Siinä ei saa koskaan olla sijaintia.
- **Julkaisuversio, joka on rakennettu ilman osoitetta, ei saa tehdä kutsuja:** käynnistä se `http://`-osoitteella, paina Exploreä ja tarkista, ettei taustapalvelun lokiin tule riviä. Osoitteella rakennettu julkaisuversio kutsuu vain sitä `https://`-osoitetta.
- **Kehitysversio kirjaa verkko-osoitteensa käynnistyessään** ja ilmoittaa itsestään paikallisverkossa. Julkaisuversio ei tee näin (tarkistettu 3.12.2026). Molemmat kirjoittavat yhden moottorin rivin, jossa on puhelimen malli ja Androidin versio. Kävelytila kirjaa vain tapahtumien nimet, ei ruutua eikä sijaintia.

## 9. Vianetsintä

| Ongelma | Todennäköinen syy ja korjaus |
|---|---|
| `adb devices` ei listaa puhelinta | Langaton vianetsintä katkesi. Kytke se puhelimessa pois ja takaisin päälle tai käytä USB-kaapelia. |
| "Could not reach the story server" | Osoitetta ei annettu (julkaisuversio tai uusi kehitysversio), taustapalvelu on pysäytetty tai tietokone nukkuu, osoite on väärä, tai puhelin ei ole samassa verkossa tai Tailscale-verkossa. Sovellus odottaa 30 sekuntia ennen luovuttamista. |
| "The story server had a problem" | Taustapalvelu vastasi virheellä. |
| "The story server is busy right now" | Nopea painelu osui nopeusrajaan (HTTP 429). Odota minuutti. |
| "No internet connection" | Puhelin ilmoittaa, ettei yhteyttä ole lainkaan. Se näytetään heti, eikä mitään lähetetä. Kytke Wi-Fi tai mobiilidata päälle. Puhelin, jossa VPN on päällä (kuten Tailscale), voi silti ilmoittaa yhteyden, ja silloin tulee "Could not reach the story server". |
| "Still looking for your story..." | Pyyntö on odottanut 8 sekuntia. Se ei ole vielä virhe. Sovellus luovuttaa 30 sekunnin jälkeen. |
| "Walk limit reached (20 new scenes)" | Ajo on käyttänyt 20 automaattista pyyntöään. Kytke kävelytila pois ja takaisin päälle, jolloin laskenta alkaa alusta. |
| "Walk mode stopped because the app went to the background" | Kävelytila toimii vain sovelluksen ollessa auki. Kytke se uudelleen päälle. |
| "Location is turned off" tai "Location permission is blocked" | Kytke GPS päälle tai salli sijainti GeoStorylle puhelimen sovellusasetuksissa, ja kytke sitten kävelytila uudelleen päälle. |
| "This build has no story server" | Julkaisuversio, joka on rakennettu ilman osoitetta ja joka ei tee verkkokutsuja. Tämä on odotettua. |
| Jokainen kohtaus on "The Quiet Shore" | Se on kiinteä varakohtaus. Katso taustapalvelun lokista `ai_call_failed`. `ai_http_401` tarkoittaa, että tekoälyn avain on vanhentunut tai väärä. Vaihda se ja käynnistä taustapalvelu uudelleen, koska käynnissä oleva taustapalvelu pitää vanhan avaimensa. |
| Sama otsikko palaa | Tekoäly toistaa otsikoita samankaltaisille ruuduille. Se on taustapalvelun kehotteen kysymys, ei sovelluksen vika. |
| Ei puhetta | Äänenvoimakkuus on alhaalla, kielen ääntä ei ole asennettu, tai kieltä vaihdettiin sovelluksen käynnistyksen jälkeen. |
| Testi käyttäytyy kuin vanha versio | Asennus ei onnistunut. Tarkista asennettu versio kuten luvussa 5. |
| Unity sanoo projektin olevan jo auki | Sulje editori ennen komentoriviltä tehtävää käännöstä tai testiajoa. |
| Muodot ovat magentaa | Materiaali, jonka sävyttimen käännös jätti pois. Miljöö ottaa materiaalinsa kohtauksessa pidettävästä viittauksesta. Älä tee materiaaleja `Shader.Find`-kutsulla. |
| Koot näyttävät väärältä tai maa puuttuu | Älä käytä Unityn omia `.fbx`-primitiiviverkkoja. Ne eroavat vanhoista primitiiveistä. Miljöö tekee omansa tiedostossa `PrimitiveMeshes.cs`. |

## 10. Säännöt, jotka pätevät aina

- Sijainnit pyöristetään kolmeen desimaaliin ennen kuin mikään lähettää niitä, ja taustapalvelu pyöristää uudelleen. Verkkokoodi hyväksyy vain pyöristetyn sijainnin.
- Tarkkoja koordinaatteja ei koskaan tallenneta, kirjata, näytetä eikä lähetetä.
- Sovellus ei koskaan kutsu tekoälyä. Sen tekee vain taustapalvelu, eikä avain ole koskaan sovelluksessa.
- Salaamaton HTTP on vain kehitysversioille.
- Lokeissa on vain tapahtumien nimet, tilakoodit ja ajat.
- Ihminen katselmoi sijainti- ja verkkokoodin ennen kuin se yhdistetään.
