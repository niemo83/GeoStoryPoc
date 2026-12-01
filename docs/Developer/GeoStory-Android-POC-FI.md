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
   Aseta `OPENAI_API_KEY` (vaihe 4) samaan terminaaliin ennen `npm start`-komentoa. Valinnaiset asetukset: `OPENAI_MODEL` (oletus `gpt-6-luna`), `PORT` (oletus `3000`) ja `RATE_LIMIT_PER_MINUTE` (oletus `10`). Ilman avainta palvelu käynnistyy silti ja palauttaa varakohtauksia.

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
  "mood": "mysterious"
}
```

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
