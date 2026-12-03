# GeoStory: Android-POC (itsenäinen opas)

Itsenäinen opas ensimmäisen toimivan prototyypin (POC, proof of concept) rakentamiseen Androidille. Opasta voi käyttää millä tahansa tietokoneella ilman muita projektin tiedostoja. Se on osa laajempaa [GeoStory-arkkitehtuurisuunnitelmaa](../Architecture/GeoStory-Arkkitehtuuri-FI.md) (valinnaista luettavaa).

---

## 1. POC:n tavoite

Todista ydinidea alusta loppuun mahdollisimman pienellä työllä:

> Puhelin lukee GPS-sijaintinsa, tekoäly kirjoittaa lyhyen tarinakohtauksen kyseiselle paikalle, ja sovellus näyttää sen tekstinä ja lukee sen ääneen.

**Onnistumiskriteerit (valmis, kun kaikki toteutuvat):**
- [ ] Sovellus toimii oikeassa Android-puhelimessa ja pyytää sijaintilupaa ("vain sovellusta käytettäessä").
- [ ] Painikkeen painaminen hakee nykyisen sijainnin ja noutaa sille kohtauksen.
- [ ] Otsikko ja lyhyt kohtausteksti (2–4 lausetta) näkyvät näytöllä.
- [ ] Kohtaus luetaan ääneen Androidin puhesynteesillä (TTS).
- [ ] Kävely selvästi toiseen paikkaan (muutama sata metriä) tuottaa eri kohtauksen.
- [ ] Tekoälyn avain **ei** ole sovelluksessa, eikä tarkkoja koordinaatteja **koskaan** lähetetä palvelimelle.

**POC:n ulkopuolella:** kartta, kirjautuminen, tietokanta, tarinagraafi, AR, moninpeli, offline-paketit, pilvipalvelinympäristö.

---

## 2. Miten se toimii

```
[ ANDROID-PUHELIN (Flutter-sovellus) ]
    GPS -> pyöristys ~100 m:iin -> POST /scene
    näytä otsikko + teksti, lue ääneen (Android TTS)
          |
          |  HTTP (paikallinen verkko, vain kehitys)
          v
[ TAUSTAPALVELU (Node.js, omalla koneella) ]
    POST /scene
      1. validoi ja pyöristä syöte
      2. kiinteä kehotepohja (ei käyttäjätunnisteita)
      3. kutsu tekoälymallia (avain ympäristömuuttujasta)
      4. validoi JSON -> palauta {title, text, mood}
          |
          v
[ TEKOÄLYPALVELU (OpenAI / Azure OpenAI / Ollama) ]
```

**POC:n tietosuojasäännöt (noudata alusta asti):**
1. Tarkka GPS-sijainti pysyy puhelimessa. Palvelimelle lähetetään vain kolmeen desimaaliin (noin 100 m) pyöristetyt koordinaatit.
2. Kehote ei sisällä käyttäjätunnistetta, laitetunnusta eikä nimeä.
3. Tekoälyn avain on vain taustapalvelun ympäristössä, ei koskaan sovelluksessa eikä Gitissä.
4. Taustapalvelu ei kirjaa koordinaatteja lokiin.

---

## 3. Mitä tarvitset

### 3.1 Ohjelmistot tietokoneella (kertaasennus)

| Kohde | Huomiot |
|---|---|
| **Android Studio** (sisältää Android SDK:n ja JDK:n) | https://developer.android.com/studio. Windowsissa: `winget install Google.AndroidStudio` |
| **Flutter SDK** | Seuraa ohjeita https://docs.flutter.dev/get-started/install, aja sitten `flutter doctor` ja korjaa sen raportoimat puutteet |
| **Node.js 20+** | https://nodejs.org (taustapalvelua varten) |
| **Git** | https://git-scm.com |
| Koodieditori | VS Code ja Flutter-laajennus, tai Android Studio |

Android-sovelluksen voi rakentaa Windowsilla, macOS:llä ja Linuxilla. (iOS-versio vaatisi Macin, eikä kuulu tähän POC:hen.)

### 3.2 Laitteisto

| Kohde | Huomiot |
|---|---|
| **Android-puhelin** (Android 8+) ja USB-kaapeli | Vahvasti suositeltava: oikea GPS ja oikea puhesynteesi |
| Vaihtoehto: Android-emulaattori | Toimii, mutta sijainti pitää asettaa käsin emulaattorin kohdassa *Extended controls → Location*. Puhe riippuu järjestelmäkuvasta. |

Ota puhelimessa käyttöön **Kehittäjävaihtoehdot → USB-virheenkorjaus** (napauta *Koontiversio* 7 kertaa kohdassa *Tietoja puhelimesta*).

### 3.3 Tekoälyn käyttö (valitse yksi)

| Vaihtoehto | Mitä tarvitset | Huomiot |
|---|---|---|
| **OpenAI API** | API-avain osoitteesta https://platform.openai.com | Helpoin aloitus; pieni, edullinen malli riittää |
| **Azure OpenAI (EU Data Zone)** | Azure-tilaus, käyttöönotettu malli, päätepiste + avain | Vastaa pitkän aikavälin suunnitelmaa |
| **Ollama (paikallinen)** | Ollama asennettuna, malli ladattuna (esim. 8B instruct -malli) | Ilmainen ja täysin paikallinen, mutta hitaampi ja heikompi suomessa |

> Käytä henkilökohtaisella tietokoneella **omia henkilökohtaisia** tilejä ja avaimia. Älä käytä työnantajan tunnuksia, tilauksia tai vuokraajia (tenant).

### 3.4 Päätettävät asiat ennen aloitusta

| Päätös | Ehdotettu oletus |
|---|---|
| Tekoälypalvelu | OpenAI API nopeuden vuoksi; siirtyminen Azure OpenAI:hin myöhemmin |
| Kohtauksen kieli | Ensin englanti, sitten suomi (kielivalinta kehotteen parametrina) |
| Testilaite | Fyysinen puhelin |
| Tarinan teema | Kohtauksen miljöö valitaan kiinteästä kuuden miljöön listasta (ks. luku 5) pyöristetyn sijainnin perusteella |

---

## 4. Asennusvaiheet

1. **Asenna** Android Studio, avaa se kerran ja anna sen ladata Android SDK. Varmista kohdassa *Settings → Languages & Frameworks → Android SDK*, että SDK Platform ja *Command-line Tools* on asennettu.
2. **Asenna Flutter SDK (Windows):**
   1. Lataa Flutter SDK -zip-tiedosto osoitteesta https://docs.flutter.dev/install/manual.
   2. Pura se kansioon, jonka polussa ei ole välilyöntejä tai erikoismerkkejä, esimerkiksi `C:\src\flutter`. Älä käytä `C:\Program Files` -kansiota, koska Flutter tarvitsee kirjoitusoikeuden omaan kansioonsa.
   3. Lisää `bin`-kansio käyttäjäsi `PATH`-ympäristömuuttujaan:
      1. Paina **Win**-näppäintä, kirjoita `ympäristömuuttujat` ja avaa **Muokkaa oman tilin ympäristömuuttujia**.
      2. Valitse kohdasta *Käyttäjän muuttujat* **Path** ja valitse **Muokkaa → Uusi**.
      3. Kirjoita `C:\src\flutter\bin` (tai oma kansiopolkusi) ja vahvista kaikki ikkunat OK-painikkeella.
   4. Käynnistä VS Code ja kaikki avoimet terminaalit uudelleen, jotta ne lataavat uuden `PATH`-muuttujan.
   5. Tarkista asennus uudessa terminaalissa:
      ```
      flutter --version
      flutter doctor
      ```
   Kaikkien Android-kohtien pitäisi olla vihreitä. Jos `flutter` ei tunnistu, `PATH`-merkintä puuttuu tai terminaali avattiin ennen muutosta.

   macOS:lla tai Linuxilla seuraa manuaalista asennusohjetta ja lisää `bin`-kansio shell-profiiliisi, esimerkiksi `export PATH="$PATH:$HOME/development/flutter/bin"` tiedostoon `~/.zshrc` tai `~/.bashrc`.
3. **Kytke puhelin** USB:llä, hyväksy virheenkorjauskehote ja varmista:
   ```
   flutter devices
   ```
4. **Luo tekoälyavain** valitsemallasi palvelulla ja tallenna se ympäristömuuttujaan tai tiedostoon `services/scene_api/.env`, jonka projektin juuren `.gitignore` jättää versionhallinnan ulkopuolelle. Avainta ei saa koskaan laittaa sovellukseen, koodiin tai tiedostoon, jonka Git seuraa. Muuttujan nimi riippuu palveluntarjoajasta (esimerkissä käytetään OpenAI:ta).
   - **Väliaikaisesti** (vain nykyinen PowerShell-ikkuna): `$env:OPENAI_API_KEY = "<oma-avain>"`
   - **Pysyvästi** Windows-tilillesi: avaa *Muokkaa oman tilin ympäristömuuttujia*, valitse *Käyttäjän muuttujat* -kohdasta **Uusi**, anna nimeksi `OPENAI_API_KEY` ja liitä avain arvoksi. Käynnistä VS Code sen jälkeen uudelleen.
   - **`.env`-tiedostosta:** taustapalvelu ei lue `.env`-tiedostoa itse, ja `npm start` ohittaa sen. Käynnistä taustapalvelu kansiosta `services/scene_api` komennolla `node --env-file=.env src/server.js` komennon `npm start` sijaan. Terminaalissa jo asetettu avain voittaa tiedoston.
5. **Luo projektin runko:**
   ```
   mkdir geostory-poc
   cd geostory-poc
   flutter create apps/mobile_2d
   mkdir services\scene_api
   ```
6. **Lisää Flutter-paketit** (kansiossa `apps/mobile_2d`):
   ```
   flutter pub add geolocator flutter_tts http
   ```
7. **Android-luvat** tiedostossa `apps/mobile_2d/android/app/src/main/AndroidManifest.xml` (`<manifest>`-elementin sisällä):
   ```xml
   <uses-permission android:name="android.permission.INTERNET"/>
   <uses-permission android:name="android.permission.ACCESS_COARSE_LOCATION"/>
   <uses-permission android:name="android.permission.ACCESS_FINE_LOCATION"/>
   ```
   **Vain kehityksessä** salaamaton HTTP-liikenne omalle koneelle vaatii `android:usesCleartextTraffic="true"` -määrityksen tiedostoon `android/app/src/debug/AndroidManifest.xml` (ei pääasetustiedostoon, jottei julkaisuversio koskaan salli salaamatonta HTTP:tä). Poista se, kun taustapalvelu toimii HTTPS:llä.
8. **Taustapalvelu:** palvelu on kansiossa `services/scene_api`. Asenna paketit, aja testit ja käynnistä palvelu:
   ```
   cd services\scene_api
   npm install
   npm test
   npm start
   ```
   Aseta `OPENAI_API_KEY` (vaihe 4) samaan terminaaliin ennen `npm start`-komentoa tai, jos pidät avainta `.env`-tiedostossa, käynnistä taustapalvelu sen sijaan komennolla `node --env-file=.env src/server.js`. Valinnaiset asetukset: `OPENAI_MODEL` (oletus `gpt-6-luna`), `PORT` (oletus `3000`) ja `RATE_LIMIT_PER_MINUTE` (oletus `10`). Ilman avainta palvelu käynnistyy silti ja palauttaa varakohtauksia.

---

## 5. Taustapalvelun rajapinta

### `POST /scene`

Pyyntö:
```json
{ "lat": 61.123, "lon": 25.456, "lang": "en", "timeOfDay": "evening" }
```

Säännöt:
- Hylkää kaikki, mikä ei ole sallitulla alueella oleva luku, ja pyöristä `lat`/`lon` uudelleen kolmeen desimaaliin myös palvelimella.
- Älä kirjaa pyynnön sisältöä lokiin.
- Rajoita pyyntömäärää (esimerkiksi 10 pyyntöä minuutissa IP-osoitetta kohti) ja aseta pyynnön koon yläraja.

Vastaus (validoidaan tätä skeemaa vastaan ennen palautusta):
```json
{
  "title": "The Whispering Shore",
  "text": "Mist curls over the water as an old lantern flickers by the path...",
  "mood": "mysterious",
  "setting": "lakeside_village"
}
```

Kentät `title`, `text` ja `mood` tulevat tekoälyltä ja ne validoidaan. `setting` lisätään taustapalvelussa pyöristetystä sijainnista, ei tekoälyllä, joten se on mukana myös välimuistista haetuissa ja varakohtauksissa. Arvo on jokin seuraavista: `lakeside_village`, `pine_forest`, `stone_harbour`, `windmill_meadow`, `lookout_hill` tai `village_square`. Graafinen POC (luku 12) piirtää maiseman tämän perusteella.

### Kehotepohja (kiinteä, ei vapaata käyttäjätekstiä)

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

`{setting}` tulee kiinteästä listasta (kehotteen versio `scene-v2`), joten kehotteeseen ei päädy käyttäjän tekstiä. Lista on tarkoituksella englanniksi, koska se on osa kehotepohjaa:

1. a mysterious lakeside village
2. a quiet pine forest with winding trails
3. an old stone harbour with small fishing boats
4. a sunny meadow with a creaky windmill
5. a hilltop with an old lookout tower
6. a cosy village square with a clock tower

Miljöö valitaan pyöristetystä sijainnista. Sama ruutu saa aina saman miljöön, ja vierekkäiset ruudut (pohjoiseen tai itään) saavat aina eri miljöön, joten noin 100 metrin siirtyminen vaihtaa miljöön.

Samoilla pyöristetyillä koordinaateilla pitäisi syntyä samankaltainen kohtaus, joten yksinkertainen muistinvarainen välimuisti (avaimena pyöristetyt koordinaatit, kieli ja vuorokaudenaika) säästää kustannuksia ja nopeuttaa toistuvia pyyntöjä.

**Valinnainen parannus (toinen kierros):** hae alueen julkinen karttakonteksti (puisto, vesi, metsä, tie) OpenStreetMapista Overpass API:n kautta ja lisää se kehotteeseen ("Surroundings: water, forest"). Tällöin kohtaukset vastaavat paremmin oikeaa paikkaa.

### Toiminta virhetilanteessa
Jos tekoälykutsu epäonnistuu tai vastaus ei vastaa skeemaa, palauta kiinteä varakohtaus, jotta sovellus ei koskaan näytä tyhjää ruutua. Sama koskee tilannetta, jossa teksti rikkoo sisältösääntöjä: väkivalta tai pelottava sisältö, tuotemerkit tai oikeat osoitteet. Tarkistukset ovat tiedostossa `services/scene_api/src/guardrails.js` ja niitä testataan. Ne ovat perustason suojaverkko, eivät täysi sisällönvalvonta.

---

## 6. Sovelluksen toiminta (yksi näkymä)

1. Käynnistyksessä pyydä sijaintilupa (vain käytön aikana).
2. Painike **"Tutki tästä"** (Explore here):
   1. Hae nykyinen sijainti (`geolocator`).
   2. Pyöristä kolmeen desimaaliin.
   3. Lähetä `POST /scene` taustapalvelulle.
   4. Näytä otsikko ja teksti.
   5. Lue teksti ääneen `flutter_tts`:llä (aseta kieli vastaamaan sisältöä, esim. `fi-FI` tai `en-US`).
3. Painikkeet: **Pysäytä / Toista puhe uudelleen**.
4. Näytä selkeät viestit tilanteisiin: lupa evätty, GPS pois päältä, ei verkkoyhteyttä, palvelinvirhe.

**Taustapalvelun osoite kehityksen aikana:**

| Ympäristö | Osoite, jota sovelluksen tulee käyttää |
|---|---|
| Oikea puhelin, sama Wi-Fi kuin tietokoneella | `http://<TIETOKONEEN-LAN-IP>:3000` (salli portti 3000 tietokoneen palomuurissa) |
| Oikea puhelin USB:llä | aja `adb reverse tcp:3000 tcp:3000` ja käytä osoitetta `http://localhost:3000` |
| Android-emulaattori | `http://10.0.2.2:3000` |

---

## 7. Ehdotettu kansiorakenne

```
geostory-poc/
├─ apps/
│  └─ mobile_2d/          # Flutter-sovellus
├─ services/
│  └─ scene_api/          # Node.js-taustapalvelu
│     ├─ src/            # palvelin, validointi, AI-asiakas, välimuisti
│     ├─ .env             # services/scene_api/.env; EI versionhallintaan (tekoälyavain)
│     └─ package.json
├─ .gitignore             # sisällytä .env, node_modules, build-tulosteet
└─ README.md
```

---

## 8. Testilista

| Testi | Odotettu tulos |
|---|---|
| Ensimmäinen käynnistys | Lupakysely tulee näkyviin; "vain sovellusta käytettäessä" toimii |
| Paina "Tutki tästä" ulkona | Kohtaus ilmestyy muutamassa sekunnissa ja luetaan ääneen |
| Kävele yli 300 m ja paina uudelleen | Eri kohtaus |
| Estä lupa | Ystävällinen viesti, ei kaatumista |
| Sulje Wi-Fi/mobiilidata | Ystävällinen virheilmoitus |
| Pysäytä taustapalvelu | Varakohtaus tai virheilmoitus, ei kaatumista |
| Tarkista APK / Git-historia | API-avainta ei löydy mistään |
| Taustapalvelun lokit | Ei koordinaatteja |

---

## 9. Vianmääritys

| Ongelma | Todennäköinen syy ja korjaus |
|---|---|
| `flutter` ei tunnistu komentoriviltä | Flutterin `bin`-kansio puuttuu `PATH`-muuttujasta (vaihe 2). Lisää se ja käynnistä VS Code uudelleen |
| `flutter doctor` ilmoittaa Android-ongelmista | Noudata `flutter doctor`:n jokaiselle Android-kohdalle antamaa korjausohjetta ja aja komento uudelleen |
| Puhelin ei näy komennossa `flutter devices` | Käytä datakaapelia, ota USB-virheenkorjaus käyttöön, hyväksy RSA-kehote, aseta USB-tilaksi "Tiedostonsiirto" |
| Sovellus ei tavoita taustapalvelua | Tarkista osoite luvun 6 taulukosta, tarkista palomuuri ja varmista, että `usesCleartextTraffic` on asetettu kehitystä varten |
| Ei puhetta | Asenna/ota käyttöön TTS-moottori ja ääni valitulle kielelle Androidin kohdassa *Asetukset → Järjestelmä → Kielet → Tekstistä puheeksi* |
| Emulaattori antaa joka kerta saman sijainnin | Aseta sijainti emulaattorin kohdassa *Extended controls → Location* |
| Tekoälyn vastaus ei ole kelvollista JSONia | Käytä palveluntarjoajan JSON-/rakenteistettua tulostilaa ja säilytä skeematarkistus varakohtauksen kanssa |

---

## 10. Kun POC toimii: seuraavat askeleet

1. Lisää **kartta** (MapLibre) ja pelaajan sijainti.
2. Lisää **geoaidoilla varustetut tarinapisteet** ja yksinkertainen tarinagraafi (arkkitehtuurisuunnitelman yhteinen tarinapakettiformaatti).
3. Esituota kohtaukset määritellylle alueelle sen sijaan, että tekoälyä kutsutaan jokaisella pyynnöllä.
4. Siirrä taustapalvelu **HTTPS:n** taakse (Azure Container Apps tai oma palvelin) ja poista salaamaton liikenne.
5. Lisää **majoituspassi**-tunnistautuminen ja sen jälkeen laitteen attestointi (Play Integrity).
6. Lisää parempi äänenlaatu (pilvipohjainen TTS) ja suomenkielisen sisällön tarkistus.

---

## 11. Valmis kehote GitHub Copilotille toisella tietokoneella

> Create a minimal Android proof of concept in this repository. Part 1: a Flutter app in `apps/mobile_2d` with one screen: it requests "while using the app" location permission, and an "Explore here" button reads the GPS position, rounds latitude and longitude to 3 decimals, sends them with `lang` and `timeOfDay` to `POST /scene` on a configurable base URL, shows the returned title and text, and reads the text aloud with `flutter_tts`. Handle permission denied, GPS off, network and server errors. Part 2: a Node.js (Express) backend in `services/scene_api` with `POST /scene` that validates and rounds the input, calls an AI model using a key from an environment variable with the fixed prompt template in section 5 of `GeoStory-Android-POC.md`, validates the JSON output (`title`, `text`, `mood`), caches by rounded location, language and time of day, returns a fallback scene on failure, applies rate limiting, and never logs coordinates. Keep the API key out of the app and out of Git. Add a README with run instructions.

(Kehote on tarkoituksella englanniksi, koska se annetaan koodausavustajalle. Tekoälyn kehotepohja luvussa 5 on myös englanniksi, koska se on osa toteutusta. Pohjan `{lang}`-parametrilla voi pyytää kohtauksen suomeksi.)

---

## 12. Graafinen POC (haara `graphical-poc`)

Graafinen POC rakentuu edellä kuvatun painikepohjaisen POC:n päälle. Se lisää piirretyn maisemanäkymän ja kävelytilan, joka hakee kohtauksen automaattisesti, kun astut uuteen ruutuun. Sitä kehitetään `graphical-poc`-haarassa; `main` säilyttää painikepohjaisen version.

### 12.1 Mitä se tekee

| Ominaisuus | Toiminta |
|---|---|
| **Maisemanäkymä** | 5 x 5 -ruudukko ympärilläsi olevista pyöristetyistä ruuduista, piirretty sovelluksen sisällä. Pohjoinen on ylhäällä. Tutkimattomat ruudut ovat sumuisia ja pilvisiä. Käyty ruutu näyttää miljöönsä yksityiskohtaisen maiseman: järvenrantakylä mökkeineen ja laitureineen, mäntymetsä polkuineen, kivinen satama veneineen ja majakkoineen, tuulimyllyniitty kukkineen, näköalakukkula torneineen tai kylän tori suihkulähteineen ja kellotorneineen. Saman miljöön ruudut eroavat pienissä yksityiskohdissa, ja yksityiskohdat eivät muutu uudelleenpiirrossa. Oman ruutusi reuna on sininen ja siinä on merkki. |
| **Taaksepäin katsominen** | Vedä karttaa nähdäksesi käymäsi ruudut. Kartta pysyy siinä, mihin sen vedät, ja **Recenter**-painike palauttaa sen omaan ruutuusi. Karttaa ei voi vetää kauemmas kuin yhden ruudun tutkittujen ruutujen ulkopuolelle. Kartan vetäminen ei vieritä sivua. Käydyt ruudut muistetaan vain tämän sovelluksen ajon ajan. |
| **Katso ympärillesi** | Ensimmäisen persoonan näkymä nykyisestä ruudusta: taivas, kukkulat ja miljöön esineet. Se kääntyy puhelimen kompassin mukana tai vetämällä, ja esineet tulevat lähemmäs tai ohitse, kun kävelet ruudun sisällä (luku 12.7). |
| **Kävelytila** | Kytkin pääkuvassa. Kun se on päällä, sovellus seuraa sijaintiasi (päivitys noin 20 metrin liikkeen välein). Kun astut ruutuun, jolle ei ole vielä kohtausta, sovellus hakee sen automaattisesti, näyttää sen ja lukee sen ääneen. |
| **Tutki tästä (Explore here)** | Toimii edelleen kertapyyntönä nykyiselle paikallesi. |
| **Ruutuun palaaminen** | Näyttää kohtauksen muistista ja lukee sen ääneen. Uutta pyyntöä ei tehdä. |
| **Vain etualalla** | Kävelytila toimii vain, kun sovellus on auki. Se pysähtyy, kun sovellus siirtyy taustalle, ja palatessasi viesti kertoo siitä. Taustasijaintilupaa ei ole. |

Ruutu on 0,001 astetta, eli noin 110 m pohjois-eteläsuunnassa ja noin 50 m itä-länsisuunnassa Suomen leveyspiireillä. Näkymä piirtää ruudut yksinkertaisuuden vuoksi yhtä suurina neliöinä.

### 12.2 Kustannukset ja tietosuoja

- **Kustannusrajat:** enintään 20 automaattista pyyntöä kävelytilan ajoa kohti (laskuri nollautuu, kun kävelytila kytketään uudelleen päälle), yksi pyyntö kerrallaan, kohtaukset muistetaan ruuduittain sovelluksessa, taustapalvelun välimuisti pyöristettyä sijaintia kohti sekä taustapalvelun pyyntörajoitus.
- **Pyöristys ei muutu:** sijainti pyöristetään kolmeen desimaaliin puhelimessa ennen kuin mikään muu käyttää sitä, ja taustapalvelu pyöristää vielä uudelleen.
- **Kävelyreittiä ei tallenneta eikä lähetetä.** Käydyt ruudut ovat vain muistissa ja katoavat, kun sovellus suljetaan.
- **Ei karttalaattoja.** Maisema piirretään puhelimessa eikä se tarvitse verkkoyhteyttä, joten mikään kolmas osapuoli ei saa tietää, millä alueella olet.
- **Kompassi:** ympärilläsi-näkymä käyttää kompassin suuntaa, joka ei ole sijainti. Sitä ei koskaan tallenneta eikä lähetetä, ja sitä luetaan vain, kun sovellus on auki.
- **Sijainti ruudun sisällä:** jotta esineet liikkuvat kävellessäsi, ympärilläsi-näkymä lukee sijaintisi tiheämmin (noin 2 metrin välein) ja säilyttää vain sen, kuinka monta metriä olet ruudun keskeltä. Tämä tarkempi sijainti pysyy puhelimessa muistissa, ja sitä käytetään vain näkymän piirtämiseen. Sitä ei koskaan tallenneta, kirjata lokiin eikä lähetetä, sitä luetaan vain, kun näkymä on ruudulla ja sovellus on auki, eikä se tarvitse uutta lupaa.
- **Vain debug-versiossa:** painikkeet "Move 150 m north" toimivat myös kävelytilassa. Jokainen painallus siirtää uuteen ruutuun, joten voit testata sisätiloissa. Neljä muuta painiketta, **Step 10 m north / east / south / west**, siirtää sinua 10 m nykyisen ruudun sisällä, joten voit testata ympärilläsi-näkymän liikettä sisällä (GPS on sisällä usein vain noin 100 m tarkka eikä näytä lyhyttä kävelyä). Voit mennä enintään 30 m ruudun keskeltä. Ensimmäisen askeleen jälkeen todellinen sijainti ruudun sisällä sivuutetaan; **Reset** antaa ohjauksen takaisin sille. Ympärilläsi-näkymän alla oleva debug-rivi näyttää, missä sovellus luulee sinun olevan. Julkaisuversiossa mitään näistä ei ole.

### 12.3 Taustapalvelun muutos

Taustapalvelu palauttaa jokaisen kohtauksen mukana `setting`-tunnisteen (ks. luku 5). Se valitaan pyöristetystä sijainnista, joten sovelluksen ei tarvitse toistaa tätä logiikkaa. Tuntematon tunniste piirretään tavallisena laattana, joten uudempi taustapalvelu ei rikota sovellusta.

### 12.4 Miten se on toteutettu

Tiedostot kansiossa `apps/mobile_2d/lib`:

| Tiedosto | Tarkoitus |
|---|---|
| `explore_screen.dart` | Näkymä: Explore here, kävelytilan kytkin, maisemanäkymä ja kohtaus |
| `world_view.dart` | `WorldState`, `WorldViewBuilder`-tyyppi ja piirretty maisema |
| `squares.dart` | `SquareId` (pyöristetty ruutu) ja ympärilläsi oleva ruudukko |
| `walk_session.dart` | Käydyt ruudut ja pyyntöraja, vain muistissa |
| `location_service.dart` | Lisää pyöristettyjen sijaintipäivitysten virran, kun sovellus on auki |
| `scene.dart` | Kohtauksen jäsennys, mukaan lukien miljöötunniste |
| `scenery_painter.dart` | Piirtää maisemaruudut ja sumun, ruutukohtaisin pienin pysyvin vaihteluin |
| `world_camera.dart` | Minne näkymä katsoo: seuraa sinua tai pysyy siinä, mihin sen vedit |
| `compass_service.dart` | Laskee suunnan kiihtyvyys- ja magneettianturista ja tasoittaa sen |
| `panorama.dart` | Ympärilläsi olevat esineet miljöölle ja ruudulle sekä suuntalaskenta |
| `panorama_painter.dart` | Piirtää ensimmäisen persoonan näkymän taivaan, kukkulat, maan ja esineet |
| `look_around_view.dart` | Katso ympärillesi -komponentti: kompassi, kävely, vetäminen ja taustakäsittely |
| `square_motion.dart` | Missä seisot ruudun sisällä, metreinä keskeltä, sekä sen tasoitus |

### 12.5 Oikean kartan lisääminen myöhemmin

Näkymä piirtää maailmankuvansa `WorldViewBuilder`-funktion kautta, joka saa nykyisen ruudun ja tähän mennessä käydyt kohtaukset. Oikea kartta voidaan lisätä antamalla toinen builder; kävelylogiikka ei muutu. Ennen sitä:

1. **Karttalaattalähteen tietosuojatarkastus.** Karttalaattapyynnöt paljastavat alueen laattapalvelimelle. Suosi itse ylläpidettyjä tai offline-laattoja (esimerkiksi MapLibre, kuten luvussa 10), äläkä koskaan lähetä tarkkoja koordinaatteja.
2. **Uuden riippuvuuden hyväksyntä** sekä sen lisenssin, laattojen lisenssin ja lähdemerkintävaatimusten tarkistus.

### 12.6 Ajaminen ja testaaminen

1. Käynnistä taustapalvelu (luku 4, vaihe 8), kytke puhelin ja aja sovellus kuten aiemmin.
2. Ulkona kytke **Walk mode** päälle, salli sijainti "vain sovellusta käytettäessä" ja kävele.
3. Sisällä käytä debug-versiota, **Move 150 m north** -painiketta uusiin ruutuihin siirtymiseen ja **Step 10 m ...** -painikkeita liikkumiseen ruudun sisällä.

| Testi | Odotettu tulos |
|---|---|
| Kytke kävelytila päälle ulkona | Lupakysely tulee näkyviin ensimmäisellä käyttökerralla; kytkin pysyy päällä; merkkisi ilmestyy ensimmäisen sijainnin jälkeen |
| Kävele noin 150 m | Latausindikaattori, sitten uusi kohtaus, joka luetaan ääneen; jättämäsi ruutu näyttää maiseman |
| Kävele takaisin ensimmäiseen ruutuun | Sen aiempi kohtaus näytetään ilman uutta pyyntöä (taustapalvelun lokissa ei uutta `scene_served`-riviä) |
| Paina Koti-painiketta tai vaihda toiseen sovellukseen | Kävelytila pysähtyy; viesti kertoo siitä, kun palaat |
| Astu yli 20 uuteen ruutuun yhdellä ajolla | Viesti kertoo, että kävelyraja on täynnä |
| Pysäytä taustapalvelu ja kävele uuteen ruutuun | Ystävällinen virhe; seuraava päivitys yrittää uudelleen |
| Debug-versio: paina **Move 150 m north** kävelytilassa | Uusi ruutu ja uusi kohtaus |
| Vedä karttaa usean ruudun käymisen jälkeen | Kartta liikkuu sormen mukana eikä sivu vieritä; **Recenter** ilmestyy ja palauttaa näkymän omaan ruutuusi |
| Paina **Explore here** | Kartan alle ilmestyy **Look around** -näkymä, jossa on taivas, kukkulat ja ruudun miljöön esineet |
| Pidä puhelinta pystyssä ja käänny hitaasti ympäri | Näkymä kääntyy mukanasi; teksti näyttää suunnan, esimerkiksi "Facing NE (45°)" |
| Vedä Look around -näkymää sivusuunnassa | Näkymä kääntyy ja **Compass**-kytkin menee pois päältä; kytkimen kytkeminen päälle antaa ohjauksen takaisin kompassille |
| Paina Koti-painiketta ja palaa takaisin | Kompassi ja sijainnin luku pysähtyvät, kun sovellus on piilossa, ja käynnistyvät uudelleen, kun palaat |
| Käänny kohti jotakin näkymän esinettä ja kävele sitä kohti 20-30 m | Se kasvaa ja siirtyy alemmas ruudulla; ohi kävellessäsi se liukuu sivulle ja sitten pois näkyvistä |
| Seiso paikallasi | Näkymä rauhoittuu. Muutaman metrin GPS-hyppäykset liikuttavat esineitä vain vähän |
| Debug-versio: paina **Step 10 m north** kaksi tai kolme kertaa **Explore here** -painalluksen jälkeen | Edessä olevat esineet liukuvat lähemmäs ja kasvavat; näkymän alla oleva debug-rivi näyttää uuden sijainnin, esimerkiksi "20 m north and 0 m east" |
| Debug-versio: paina **Step 10 m east** ja sitten **Step 10 m west** kahdesti | Esineet liukuvat sivulle ja takaisin; sijainti ei mene yli 30 m ruudun keskeltä |
| Debug-versio: paina **Reset** | Askeleet nollataan ja todellista sijaintia käytetään taas |

### 12.7 Ympärilläsi-näkymä

Ympärilläsi-näkymä näyttää nykyisen ruudun sisältäpäin, ikään kuin seisoisit siinä, ja kääntyy, kun käännyt.

- **Mitä näet:** ensimmäisen persoonan näkymä, jossa on vuorokaudenajan mukainen taivas (aamu, iltapäivä, ilta tai yö tähtineen ja kuineen), kukkuloita horisontissa ja ruudun miljöön esineitä: mökkejä ja järvi; mäntyjä ja polku; satama veneineen ja majakkoineen; tuulimyllyjä ja kukkia; näkötorneja; kylän tori taloineen, kellotorneineen ja suihkulähteineen. Esineet sijoitetaan ympärillesi ilmansuunnan ja etäisyyden mukaan, joten lähempänä olevat ovat suurempia ja alempana ruudulla. Tämä on 2,5D-piirros, ei oikea 3D-maailma.
- **Kääntyminen:** näkymä seuraa puhelimen kompassia. Pidä puhelinta pystyssä kuin kameraa ja käänny ympäri. Jos kompassi on pois päältä tai ei ole käytettävissä, vedä näkymää sivusuunnassa. Vetäminen kytkee kompassin pois; **Compass**-kytkin kytkee sen takaisin.
- **Sama ruutu, sama näkymä:** esineiden asettelu määräytyy ruudusta, joten se on sama aina kun palaat, ja eri seuraavassa ruudussa.
- **Tietosuoja:** kompassin suunta ei ole sijainti. Sitä käytetään vain näkymän piirtämiseen, eikä sitä koskaan tallenneta eikä lähetetä. Kompassia luetaan vain, kun sovellus on auki, ja se pysähtyy, kun sovellus siirtyy taustalle. Uutta Android-lupaa ei tarvita.
- **Uusi paketti:** `sensors_plus` (BSD-3-Clause-lisenssi) lukee kiihtyvyys- ja magneettianturia. Suunta lasketaan sovelluksessa, tiedostossa `compass_service.dart`.
- **Kävely:** esineet ovat kiinteillä paikoilla ruudussa, enintään noin 50 m päässä sen keskeltä. Kun kävelet, sovellus laskee jokaisen esineen paikan siitä, missä seisot: edessä olevat esineet tulevat lähemmäs ja kasvavat, ja ohittamasi siirtyvät sivulle ja sitten taaksesi. Jokainen GPS-lukema siirtää sinua vain osan matkasta, mikä tasoittaa hyppäykset. Jos sijaintia ei saada, pysyt ruudun keskellä.
- **Rajoitukset:** suunta on epätarkempi metallin tai magneettien lähellä ja joissakin rakennuksissa, ja puhelimen GPS on tarkka vain noin 5-10 m, joten esineet voivat ajelehtia hieman. Esineet ovat edelleen piirroksia kiinteillä paikoilla; asettelu vaihtuu, kun astut uuteen ruutuun. Oikea 3D ja AR kameralla on käsitelty [Unity-suunnitelmassa](../Architecture/GeoStory-Unity-Suunnitelma-FI.md).
