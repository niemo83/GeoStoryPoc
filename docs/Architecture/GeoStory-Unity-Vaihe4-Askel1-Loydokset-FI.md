# GeoStory: Unityn vaihe 4, askeleen 1 löydökset (ensimmäinen AR-näkymä)

**Tila:** kirjoitettu 3.12.2026 omistajan puhelimella tehtyjen ensimmäisten tarkistusten jälkeen. AR-näkymä on olemassa **vain kehitysversioissa**. Julkaisuversiot eivät sisällä ARia lainkaan (luku 4). Kameran säännöt ovat [kameran tietosuojatarkistuksessa](../privacy/GeoStory-Unity-Kameran-Tietosuojatarkistus-FI.md) ja ARin säännöt AGENTS.md:n luvussa 11. Tämä askel ei ole vaiheen 4 läpäisy tai hylkäys. Se näyttää, toimiiko AR puhelimella ja mitä on vielä auki.

## 1. Tulos lyhyesti

**AR-näkymä toimii puhelimella.** Selkeän selityksen ja Androidin oman kameraikkunan jälkeen kamerakuva näkyy ruudulla, ARCore löytää pintoja, ruudun keskikohdan alla oleva pinta piirretään yhtenä sinisenä levynä ja napautus asettaa sille pienen kuution. **Takaisin** vie tarinanäkymään (lokissa on `ar_closed`, ja AR-näkymän sai avattua uudelleen). Sovelluksen oma koodi ei tallenna, lähetä tai kirjaa lokiin mitään kamerasta.

Mikä toimii ja mikä ei (omistajan puhelin, OnePlus, Android 17, Google Play Services for AR 1.58):
- **Lattiat ja pöydät:** levy pysyy vakaana, kun ARCore seuraa liikettä.
- **Seinät:** epäluotettavia. Tiiliseinää jäljittelevällä, täysin tasaisella tapetilla ARCore menetti useimmiten seurannan eikä löytänyt seinää (luku 6).
- **Seurannan nollautumiset:** ARCore menettää joskus seurannan kokonaan ja aloittaa uuden kartan. Ennen nollautumista asetetut esineet hyppäävät tai katoavat. Nollautumisia oli 7 kahdessa minuutissa, ja sen jälkeen kun AR-näkymä pysäytti tarinanäkymän anturit ja GPS:n, 3 neljässä minuutissa (luku 6).
- **Kuvataajuus:** vakio 30 kuvaa sekunnissa. Se on ARCoren kameran taajuus, johon AR Foundation sovittaa, eikä suorituskykyongelma.

**Edelleen auki** (luku 8): AR-näkymää ei ole vielä yhdistetty tarinakohtauksiin, tauko ja evätty kamera -tapauksia ei kokeiltu puhelimella, eikä katsottu, käynnistyvätkö tarinanäkymän kompassi ja GPS uudelleen ARista palattaessa, ARCoren omaa verkkoliikennettä ei mitattu ja julkaisupäätös on tekemättä.

## 2. Mitä rakennettiin

Haara `unity-3d-phase4-AR` (haarasta `unity-3d-phase3`), kansio `apps/mobile_ar`.

- **Oma AR-kohtaus** (`Ar`), jonka `LakesideBuild` rakentaa Lakeside-kohtauksen kanssa. Kamera, ARCore-istunto ja kaikki seurannan osat tallennetaan **pois päältä**. Ne kytketään päälle vasta, kun käyttäjä on lukenut selityksen ja sallinut kameran, ja kytketään taas pois, kun näkymä pysähtyy.
- **`ArViewSession`, `ArMessages`** `GeoStory.Core`-kirjastossa (puhdasta C#:a ilman pelimoottoriviittauksia, 12 Edit Mode -testiä): vaiheet (selitys, kameran kysyminen, käynnistys, etsintä, valmis, pysähtynyt), milloin kamera saa olla päällä, yksi esine kerrallaan ja kiinteät tekstit. Selitys on omistajan hyväksymä teksti 9.1.
- **`ArController`, `ArUi`:** kameraluvan pyyntö, XR-järjestelmän käynnistys ja pysäytys, pintojen etsintä, napautus asettamiseen ja käyttöliittymä. XR-järjestelmä käynnistetään tässä eikä sovelluksen käynnistyessä, joten kamera ei voi mennä päälle ennen kuin käyttäjä on sallinut sen.
- **`ArSetup` (editori):** tekee projektin AR-asetukset koodista: ARCore "Optional", XR ei käynnisty heti sovelluksen alussa, ARCore-lataaja päällä kehitysversioissa ja pois julkaisuversioissa.
- **"AR view" -painike** tarinanäkymän kehittäjäohjaimissa. ARin avaaminen pysäyttää ensin kävelytilan ja puheen. ARissa näkymä pysäyttää tarinanäkymän gyroskoopin, kompassin ja GPS:n, ja tarinanäkymä käynnistää ne uudelleen latautuessaan.
- Edit Mode -testit: **264 läpäisee** (aiemmin 252, uusia 12).

## 3. Paketit

Omistaja hyväksyi kaikki AGENTS.md:n luvussa 11 (kohta 5 AR-paketit, kohta 8 Unityn ratkaisemat apupaketit). Versiot ovat ne, jotka Unity ratkaisi 3.12.2026.

| Paketti | Versio | Laji |
|---|---|---|
| AR Foundation | 6.7.1 | hyväksytty (kohta 5) |
| ARCore XR Plug-in | 6.7.1 | hyväksytty (kohta 5) |
| XR Plug-in Management | 4.7.0 | apupaketti (kohta 8) |
| XR Core Utils | 2.6.0 | apupaketti (kohta 8) |
| Input System | 1.20.1 | apupaketti (kohta 8). Se on asennettu, mutta projektin syötteenkäsittely on edelleen vanha Input Manager, joten GPS, kompassi ja gyroskooppi eivät muutu |
| XR Legacy Input Helpers | 3.0.1 | apupaketti (kohta 8) |
| ugui 2.6.0, mathematics 1.4.0, editor coroutines 6.6.0 | sisäänrakennettu Unity 6:een | apupaketteja |

Google Play Services for AR ei ole paketti vaan puhelimen sovellus (testipuhelimessa versio 1.58), jota ARCore käyttää. AR Foundation tarjoaa sen asennusta tai päivitystä, jos se puuttuu. ARCore Extensions (Geospatial, Cloud Anchors) **ei** ole asennettu, kuten AGENTS.md:n kohta 5 vaatii.

## 4. Luvat ja julkaisuversio

| | Kehitys-APK | Julkaisu-APK |
|---|---|---|
| INTERNET, ACCESS_NETWORK_STATE, FINE- ja COARSE-sijainti | kyllä | kyllä |
| **CAMERA** | **kyllä** (ARCore-liitännäinen lisää) | **ei** |
| ARCore-merkinnät manifestissa (`com.google.ar.core`, arvo "optional") | kyllä | **ei** |
| ARCoren natiivikirjasto, AR-kohtaus, AR-painike | kyllä | **ei** |
| Koko | 39 Mt | 26 Mt |

- **ARCore on "Optional"**, joten sovellus asentuu puhelimiin, joissa ei ole ARCorea. Pakollista AR-ominaisuutta ei ole ilmoitettu.
- **`DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`** on molemmissa APK:issa. Manifestin yhdistämisraportti osoittaa sen tulevan Androidin tukikirjastosta `androidx.core 1.9.0`, jonka Unityn Android-aktiviteetti tuo mukanaan. Se on sovelluksen yksityinen (allekirjoitustaso), eikä käyttäjältä kysytä siitä. AR ei aiheuta sitä.
- Julkaisu-APK:ssa on edelleen 147 tavun `UnitySubsystemsManifest.json` ARCorea varten. Se on nimilista, jossa ei ole koodia eikä lupaa.
- **Julkaisu-APK:ssa ei ole kameraa eikä ARCoren tiedonkeruuta.** AR-koodi on silti käännetty mukaan, mutta siihen ei pääse: ei kohtausta, lataajaa, painiketta eikä lupaa, ja `OpenAr()` kieltäytyy toimimasta muussa kuin kehitysversiossa.
- Unity lisää ARCoren mukana `unityplayer.SkipPermissionsDialog`-merkinnän, joka estää Unityn oman käynnistysvaiheen lupaikkunan. Sovelluksen GPS pyytää lupansa edelleen itse kuten ennenkin.

## 5. Kameratarkistuksen kohdat (tarkistuksen luku 7)

| Tarkistus | Tulos |
|---|---|
| Manifesti: CAMERA ja jokainen ARCore-merkintä selitettynä, ei mikrofonia eikä tallennustilaa | Tehty (luku 4). Ei mikrofoni-, tallennustila- tai taustasijaintimerkintää |
| Ei tallennuskoodia | Tehty koodihaulla. Sovelluksen skripteissä ei ole kuvakaappausta, pikselinlukua, kuvan koodausta, tiedostoon kirjoitusta, player-prefsiä, kamerakuvan (CPU image) käsittelyä eikä tallennuskutsua. ARCoren tallennus ja toisto (Recording and Playback) ei ole käytössä. Kamerakuvan piirtää AR Foundationin kameran tausta, eikä sovellus koske siihen |
| Verkkoliikenne: scene API -pyyntö on ainoa pyyntö, jonka sovelluksen koodi tekee | Koodin perusteella: AR-skriptit eivät viittaa verkkokoodiin lainkaan, eikä AR-kohtauksessa ole kohtausasiakasta. **Liikennettä itseään ei mitattu** (ei langalta tehtävää tarkistusta eikä välityspalvelinta). ARCoren oma liikenne on Googlen eikä sitä ole mitattu |
| Vain etualalla | Koodin perusteella: näkymä pysähtyy, kun sovellus keskeytyy (`ar_paused`), ja osat kytketään pois. **Ei kokeiltu puhelimella** |
| Epäys toimii | Koodin ja 12 testin perusteella (evätty kamera pysäyttää näkymän ystävälliseen viestiin, ja tarinanäkymä toimii edelleen). **Ei kokeiltu puhelimella**, koska lupa annettiin ensimmäisellä kerralla |
| Lokit: vain tapahtumien nimet | Sovelluksen omat AR-lokirivit ovat vain tapahtumien nimiä: `ar_opening`, `ar_opened`, `ar_camera_granted`, `ar_object_placed`, `ar_cleared`, `ar_closed` sekä muissa tapauksissa `ar_paused`, `ar_unsupported`, `ar_start_failed`, `ar_camera_refused`. Viimeisestä puhelinajosta skannattiin 260 sovelluksen riviä (Unity- ja Unity-ARCore-tunnisteet) laiteosoitteet poistettuina. Niistä 26 pitkiä desimaalilukuja sisältävää riviä ovat moottorin anturien määritys- ja ajoitusrivejä. **Ei koordinaatteja eikä mitään kamerasta**. Moottorin anturinimirivit ovat samaa lajia kuin mallirivi, jonka omistaja jo hyväksyi kehitysversioille |
| ARCoren ominaisuudet | Vain seuranta, vaaka- ja pystypintojen tunnistus sekä säteenheitto. Cloud Anchors pois (oletus), Geospatial ei asennettu, tallennus ei käytössä. Pinnoista piirretään vain ruudun keskikohdan alla oleva |
| Ilmoitus testaajille | Selitys (teksti 9.1, hyväksytty 3.12.2026) näytetään sovelluksessa ennen Androidin kameraikkunaa. Testaajan muistio (teksti 9.2) **on vielä jakamatta** |
| Mitkä versiot | Vain kehitysversiot. Julkaisuversiot eivät sisällä ARia |

Omistaja on hyväksynyt ARCoren oman laite- ja käyttötietojen keruun (Google-tilin tai laitteen tunnisteet, diagnostiikka, API-käyttö) ARin kehitystä varten (AGENTS.md luku 11, kohta 2). Puhelimen lokissa näkyy ARCoren analytiikkakomponentin käynnistyminen (`ARCore.Analytics`) ja varoitus, ettei Google AR:n API-avainta löytynyt. Se on odotettua, koska Google Cloud -avainta ei käytetä.

## 6. Löydökset puhelimesta

1. **Ensimmäisen version sininen levy lensi näkyvistä.** Sovelluksen kamera ei seurannut puhelinta, joten maailmaan kiinnitetyt pinnat näyttivät heilahtavan pois. Loki osoitti, että ARCoren istunto toimi ja napautus asetti esineitä. Kameran asennonohjaimen vaihto AR Foundationin omaan `ARPoseDriver`-ohjaimeen korjasi suurimman osan. Se on AR Foundation 6.7:ssä merkitty vanhentuneeksi Input System -ohjaimen hyväksi, ja Unity tulostaa siitä vaarattoman varoituksen. Input System -ohjaimen käyttö vaatisi projektin syötteenkäsittelyn laajentamista uudella Input Systemillä. Se on omistajan päätettävä projektiasetus, eikä sitä tarvita nyt.
2. **Siniset levyt kasautuivat.** ARCore pitää useita päällekkäisiä tasoja, ja seurannan menetyksen jälkeen enemmän. Ne piirrettiin kaikki yhtä aikaa. Nyt piirretään vain ruudun keskikohdan alla oleva taso, ja omistaja vahvisti, että näkyy yksi levy.
3. **Tarinanäkymän anturit ja GPS pyörivät ARin aikana.** Kohtauksen vaihto ei sammuta niitä. Gyroskooppi päivittyi 120 kertaa sekunnissa ja GPS pyöri turhaan. ARCoren lokissa oli "IMU data too old" -rivejä ja se nollasi karttansa usein. AR-näkymä pysäyttää ne nyt. Nollautumiset vähenivät 7:stä kahdessa minuutissa 3:een neljässä minuutissa. Ajot eivät olleet identtiset, joten tämä on parannus eikä mitattu vaikutus.
4. **Seinät.** Pystypintojen tunnistus kytkettiin päälle omistajan kysyttyä, toimivatko seinät. Omistajan tasaisella, tiiltä jäljittelevällä tapetilla ARCore ei seurannut liikettä suurimman osan viimeisistä kahdesta minuutista, eikä se tee tasoja ilman seurantaa. Toistuva kuvio antaa sille epäselviä pisteitä, ja tasainen seinä ei anna syvyyttä liikkeestä. Tämä on tunnettu vaikea tapaus eikä koodivika. Rakenteellista, ei-toistuvaa seinää (kirjahylly, juliste) ei kokeiltu. Omistaja päätti katsoa seiniä myöhemmin, jos ne aiheuttavat haasteita.
5. **30 kuvaa sekunnissa** on ARCoren kameran taajuus. Se ei ole suorituskykyongelma.
6. **Ulkona** ei kokeiltu. ARCore tarvitsee maahan pintakuviota (ruoho, sora, katukivet, laituri) ja toimii huonosti vedellä, kiiltävillä tai hyvin tasaisilla pinnoilla ja häikäisyssä. Se ei tiedä, missä päin maailmaa se on, joten ARCore ei yksin osaa asettaa tarinaesinettä "laiturille". Tarinan pyöristetty GPS-sijainti pysyy tapana tietää paikka.

## 7. Tässä askelessa tehdyt päätökset (omistaja, 3.12.2026)

- Haara `unity-3d-phase4-AR`, rakennettu haarasta `unity-3d-phase3`.
- AR-näkymä on avattavissa vain kehitysversioissa.
- Teksti 9.1 (selitys ennen kameralupaa) on hyväksytty sellaisenaan.
- Vaihe 4 saa saman rajan kuin vaihe 3: 6 istuntoa.
- Piirretään vain se sininen levy, johon tähdätään.
- Pystypinnat tunnistetaan vaakapintojen lisäksi.
- AR-koodi pysyy projektissa, jotta AR voidaan ottaa käyttöön julkaisuversioissa, jos todistuskokeilu onnistuu (luku 9).

## 8. Auki olevat asiat ja mitä seuraavaksi

1. **Yhdistä AR ja tarina.** Ehdottamani seuraava askel: "Explore here" AR-näkymän sisällä kysyy scene API:lta kuten nykyään (sama pyöristetty sijainti, kieli ja vuorokaudenaika) ja näyttää tarinakohtauksen maiseman pienoismallina pinnalla, johon tähtäsit, ja tarinateksti luetaan kuten nyt. Mikään kamerasta ei lähde minnekään. Tämä on ensimmäinen testi siitä, kannattaako ARia jatkaa.
2. **Kokeile puhelimella:** tauko (kotipainike ARin aikana), evätty kamera (Asetukset, Sovellukset, GeoStory AR, Luvat) sekä kompassikatselu ja GPS tarinanäkymässä **Takaisin**-painikkeen jälkeen. Lue sitten loki.
3. **Mittaa ARCoren verkkoliikenne** AR-näkymän ollessa auki, ja listaa se.
4. **Seinät** ja **ulkona oleva maa**, kun niillä on merkitystä.
5. **Input System -asennonohjain** vanhentuneen tilalle, jos omistaja haluaa muuttaa projektin syötteenkäsittelyä.
6. **Seurannan nollautumiset:** saata asetetut esineet selviämään niistä tai kerro käyttäjälle, että seuranta katosi.
7. **Testaajan muistio (teksti 9.2)** jaettavaksi testiversion mukana.
8. **Tarkista uudelleen vaiheen 4 jälkeen**, kuten kameratarkistus vaatii, ja lue Googlen sivut silloin uudelleen.
9. **Taustajärjestelmän lokirivi nopeusrajoitetuille pyynnöille** ja muut vaiheen 3 jäännökset ovat ennallaan.

## 9. Miten AR kytketään päälle julkaisuversioissa myöhemmin

Tämä vaatii ensin omistajan päätöksen: julkaisuversiossa olisi kameralupa ja Googlen ARCore, ja sen voisivat asentaa vieraat, joiden joukossa voi olla alaikäisiä. AGENTS.md:n luku 11 rajaa Googlen poikkeuksen nimetyille sisäisille testaajille tarkoitettuihin versioihin, ja kameratarkistus vaatii tietosuojan vaikutustenarvioinnin (DPIA) ja suostumustekstin ennen vierasversioita.

Jos päätös on kyllä, koodimuutos on pieni:
1. `LakesideBuild.BuildApk`:ssa tee `withAr` todeksi jokaisessa versiossa, jolloin AR-kohtaus ja ARCore-lataaja ovat mukana myös julkaisuversiossa.
2. `GameUi`:ssa näytä "AR view" -painike myös julkaisuversioissa (se on `development`-lohkossa) ja poista `Debug.isDebugBuild`-tarkistus `ExploreController.OpenAr`-metodista.
3. Rakenna julkaisu-APK ja toista luvun 5 tarkistukset sekä luvun 4 julkaisumanifestin tarkistus. CAMERA-lupa ja ARCore-merkinnät ovat silloin julkaisumanifestissa, ja kameratarkistus sekä [Unityn tietosuojatarkistus](../privacy/GeoStory-Unity-Tietosuojatarkistus-FI.md) on päivitettävä uudella luvalla.
4. Varmista, että selitys (teksti 9.1) ja selkeä ilmoitus näytetään vieraille ja että sovellus toimii täysin ilman ARia puhelimilla, jotka eivät tue sitä, ja kun kamera evätään.
