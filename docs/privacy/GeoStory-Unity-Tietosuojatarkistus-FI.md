# GeoStory: Unity-sovelluksen tietosuojatarkistus

**Tila:** tarkistettu 3.12.2026 vaiheen 3 kohdan 6 lopussa. Kattaa sovelluksen `apps/mobile_ar` haarassa `unity-3d-phase3` ja sen kanssa puhuvan kohtaus-API:n. Se on päivitettävä aina, kun sovelluksen sijainti-, verkko-, tallennus- tai lupakäytös muuttuu, ja tehtävä uudelleen ennen vaihetta 4 (kamera). Vaiheen 3 tulokset on kirjattu [vaiheen 3 havaintoihin](../Architecture/GeoStory-Unity-Vaihe3-Loydokset-FI.md), luku 3. Tarkistuksen taustalla olevat säännöt ovat AGENTS.md:n luvussa 2.

## 1. Mitä sovellus tekee tiedoille

| Tieto | Minne se menee | Kuinka kauan | Sääntö, jota se noudattaa |
|---|---|---|---|
| **Sijainti** puhelimen GPS:stä | Luetaan vain sovelluksen ollessa auki. Muutetaan siirtymäksi metreinä nykyisen ruudun sisällä, joka pysyy muistissa ja ohjaa näkymää. Lähetetään vain 3 desimaaliin (noin 100 m) pyöristettynä, ja vain kun painat Explore here, tai kävelytilassa kerran jokaista uutta ruutua kohden | Vain muistissa. Mitään ei tallenneta puhelimeen | Sääntö 1. Yksi pyöristysfunktio `GeoStory.Core`-kirjastossa, ja verkkokoodi ottaa vastaan vain pyöristetyn tyypin, joten raaka koordinaatti ei pääse sinne |
| **Käydyt ruudut ja niiden kohtaukset** (kävelytila) | Pidetään muistissa ajon ajan | Poistuvat, kun sovellus sulkeutuu. Ei koskaan tallenneta tai lähetetä | Vaiheen 3 suunnitelma, luku 6 |
| **Pyyntö kohtaus-API:lle** | 63 tavua: leveys- ja pituusaste 3 desimaalilla, `en` tai `fi` ja yksi neljästä vuorokaudenaikatunnisteesta. Unityn tavalliset otsikot (isäntä, käyttäjäagentti Unityn ja libcurlin versioineen, accept, sisällön tyyppi ja pituus, Unityn versio). Ei laitetunnusta, tiliä eikä evästeitä | Sovellus ei tallenna. Taustapalvelu pyöristää uudelleen, välimuistittaa pyöristetyn ruudun, kielen ja vuorokaudenajan mukaan eikä kirjaa sijaintia | Säännöt 1, 2 ja 7 |
| **Lokit** | Vain tapahtumien nimiä, tilakoodeja ja kielikoodeja (esimerkiksi `walk_new_square`, `scene_request status=200`). Taustapalvelu kirjaa tapahtuman, tason, tilan, lähteen, keston, portin ja syyn | Puhelimen lokipuskuri, taustapalvelun lokitiedostot | Sääntö 2 ja AGENTS.md:n luku 4 |
| **Taustapalvelun osoite** (vain kehitysversiot) | Säilytetään puhelimen sovellusasetuksissa, jotta kehitysversio selviää uudelleenkäynnistyksestä | Kunnes se korvataan tai tyhjennetään. Julkaisuversio ei lue eikä kirjoita sitä | Sääntö 6 |

## 2. Luvat ja käännöksen hallinta

- **Ilmoitettu:** `INTERNET`, `ACCESS_NETWORK_STATE`, `ACCESS_FINE_LOCATION`, `ACCESS_COARSE_LOCATION` ja Unityn oma sisäinen vastaanotinlupa. `ACCESS_NETWORK_STATE` on tavallinen lupa, josta ei kysytä. Sen avulla sovellus näkee, onko puhelin verkossa, jotta se voi sanoa "No internet connection" (lisätty 3.12.2026, omistajan hyväksymä). Android lisää `ACCESS_LOCAL_NETWORK`-luvan itse. Ei kameraa, mikrofonia, taustasijaintia, tallennustilaa eikä mainostunnusta.
- **Vain etualalla.** Sijaintipalvelu pysähtyy, kun sovellus menee taustalle, ja kävelytila pysähtyy sen mukana.
- **Ei salaamattoman liikenteen lippua eikä verkkoturvakonfiguraatiota.** Pelkkä HTTP on sallittu vain kehitysversioissa, Unityn asetuksella ja uudelleen sovelluksen osoitetarkistuksessa. Julkaisuversio käyttää vain `https://`-osoitetta, joka annetaan rakennettaessa (osoite, ei salaisuus), ja ilman osoitetta se ei tee verkkokutsuja.
- **Ei analytiikkaa, mainoksia, ostoja eikä kaatumisraportointia.** Kaikki on kytketty pois projektin asetuksista. `unityanalytics`-moduuli on yhä pakettiluettelossa, kuten omistaja hyväksyi kokeilussa. Sen koodi on osa moottoria, eikä sitä ole kytketty päälle.
- **Ei avaimia tai salaisuuksia** sovelluksessa. Sovellus ei koskaan kutsu tekoälyä. Vain taustapalvelu kutsuu.
- **Vain kehitysversion ohjaimet** (askelpainikkeet, asetusvalitsin, move 150 m north) ovat piilossa tai eivät tee mitään julkaisuversiossa.

## 3. Katselmointikirjaus

| Päivä | Laajuus | Kuka | Tulos |
|---|---|---|---|
| 3.12.2026 | Vaiheen 3 kävelytila: uusi koodi luettu, molempien APK:iden manifestit luettu `aapt2`-työkalulla, paketti- ja palveluasetukset verrattu vaiheen 2 yhdistämiseen, puhelimen ja taustapalvelun lokit käyty läpi, yksi pyyntö katsottu verkossa | Tekoälyagentti | Mitään ei tarvitse muuttaa. Kolme asiaa on auki (luku 4) |
| 3.12.2026 | Vaihe 3: julkaisuversion käynnistysloki (yksi avoin asia edellisestä rivistä) | Tekoälyagentti | Puhdas: ei verkko-osoitetta, ei player connection -riviä, ei koordinaattia. Jäljellä vain mallin ja Androidin version rivi (luku 4, kohta 1) |
| 3.12.2026 | Sijainti- ja verkkokoodi, omistajan lukema | Projektin omistaja | Mitään hälyttävää ei löytynyt. Yksityiskohtia ei kirjattu. Omistaja lisää mahdolliset havainnot tänne ja vaiheen 3 havaintoihin |
| 3.12.2026 | Julkaisuversioiden rakennusaikainen `https://`-osoite (lisätty 3.12.2026 omistajan pyynnöstä, jotta julkaisuasennus voi tavoittaa palvelimen): koodi, omistajan lukema | Projektin omistaja | Koodi on kunnossa. Edit Mode -testit menevät läpi (252). Tarkistettavana vielä: julkaisuasennus oikeaa palvelinta vasten (luku 4, kohta 5) |
| 3.12.2026 | `ACCESS_NETWORK_STATE` lisätty yhteyden puuttumisen tarkistusta varten, kehitys-APK:n manifesti luettu `aapt2`-työkalulla | Tekoälyagentti, omistajan hyväksymä | Tavallinen lupa, josta ei kysytä, näyttää vain onko puhelin verkossa. Ei vielä tarkistettu julkaisuversiossa |

## 4. Avoimet asiat

1. **Kehitysversiot kirjaavat laitteen tietoja käynnistyessään.** Moottori kirjoittaa puhelimen verkko-osoitteet ja mallin sekä ilmoittaa itsestään paikallisverkossa. **Tarkistettu julkaisuversiossa 3.12.: se ei tee näin.** Sen koko prosessin lokissa ei ole verkko-osoitetta, player connection -riviä eikä koordinaattia. Molemmat versiot kirjoittavat yhä yhden moottorin rivin, jossa on puhelimen malli ja Androidin versio. Mallin nimi ei ole laitetunniste, mutta AGENTS.md:n säännön 2 tulkinta kuuluu omistajalle, joten omistaja päättää, onko se sopiva. Omistaja hyväksyi sen toistaiseksi 3.12.2026, ja sen voi korjata myöhemmin.
2. **Pyyntö, joka on käynnissä sovelluksen keskeytyessä, valmistuu silti ja lukee kohtauksensa ääneen.** Havaittu lukemalla, ei testattu. Se ei lähetä mitään uutta.
3. **"Likimääräinen" sijainti luetaan todennäköisesti "lupa evätty" -tilaksi.** Ei testattu.
4. **Kävelyn jälkeinen lokien läpikäynti** on yhä tekemättä ulkokävelyn jälkeen.
5. **Julkaisuversio voi nyt tavoittaa taustapalvelun.** Ennen 3.12.2026 julkaisuversiolla ei ollut osoitetta, eikä se tehnyt kutsuja. Se käyttää nyt rakennettaessa annettua `https://`-osoitetta. Tämä on tietosuojan kannalta merkityksellinen muutos, jonka omistaja on hyväksynyt. Omistaja katselmoi sen koodin (`SceneApiUrl.ForRelease`, `ReleaseSceneApi`, `SceneApiConfig`, `LakesideBuild`) 3.12.2026 ja totesi sen kunnossa olevaksi, ja testit menevät läpi. Yhä auki: ensimmäinen julkaisuasennus oikeaa palvelinta vasten, julkaisu-APK:n manifesti (siinä odotetaan olevan `INTERNET`, `ACCESS_NETWORK_STATE`, tarkka ja likimääräinen sijainti), verkkopyyntö ja lokit molemmilla puolilla. Sovelluksen tietovirta ei muutu: yhä vain pyöristetty sijainti, kieli ja vuorokaudenaika.

## 5. Tarkistusten toistaminen

- **Manifesti:** `aapt2 dump permissions <apk>` ja `aapt2 dump xmltree --file AndroidManifest.xml <apk>` (työkalu on Android SDK:ssa, jonka Unity asentaa). Etsi uusia lupia, salaamattoman liikenteen lippua ja verkkoturvakonfiguraatiota.
- **Asetukset:** vertaa `Packages/manifest.json` ja `ProjectSettings/UnityConnectSettings.asset` edelliseen tarkistukseen.
- **Puhelimen loki:** `adb logcat -d -s Unity`, poista aikaleimat ja etsi lukuja, joissa on 3 tai useampia desimaaleja, sekä sanoja kuten latitude, longitude ja square. Moottorin laite- ja verkkorivit osuvat hakuun, ja ne tarkistetaan silmin.
- **Taustapalvelun loki:** lue lokiriveillä käytetyt avaimet ja hae niistä samoja lukuja.
- **Verkossa:** osoita kehitysversio tilapäiseen kuuntelijaan PC:llä (muutama rivi Nodea, joka tulostaa otsikoiden nimet ja rungon muodon, ei koskaan koordinaattien arvoja), paina Explore here ja vertaa. Pysäytä kuuntelija sen jälkeen.
