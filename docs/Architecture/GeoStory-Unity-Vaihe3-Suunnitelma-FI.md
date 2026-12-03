# GeoStory: Unityn vaiheen 3 suunnitelma (kävelytila)

**Tila:** päätökset 1–8 on tehty (2.12.2026, luku 7), ja vaihe 0 on tehty. Mitään tämän suunnitelman sisällöstä ei ole vielä rakennettu, eikä suunnitelmaa ole vielä committoitu. Kirjattu 2.12.2026.

Tämä on [Unity-suunnitelman](GeoStory-Unity-Suunnitelma-FI.md) vaiheen 3 yksityiskohtainen suunnitelma. Se seuraa [vaiheen 2 havaintoja](GeoStory-Unity-Vaihe2-Loydokset-FI.md), jotka menivät läpi kahdella rajoituksella: ulkokävelyt olivat lyhyitä, ja julkaisuversiolla ei ole taustapalvelun osoitetta.

> **Kysymys:** voiko Unity-sovellus antaa uuden kohtauksen itse, kun kävelet uuteen ruutuun, samoilla rajoilla ja muistilla kuin Flutter-sovellus, ja lähettää vain sen, minkä omistaja on hyväksynyt?

---

## 1. Lähtötilanne

**Mitä vaihe 2 antoi.** Explore here, kohtausasiakas, puhe englanniksi ja suomeksi, kuusi asetusta muodoista, kehitysversion asetusvalitsin, yhteiset säännöt `GeoStory.Core`-luokassa ja 174 Edit Mode -testiä. Kohtauksia tulee vain, kun painat Exploreä.

**Mitä Flutter-sovellus tekee nyt** (tämän vaiheen vertailukohta):
- **Kävelytila** on kytkin päänäytössä. Kun se on päällä, sovellus ottaa sijaintipäivityksen noin 20 metrin liikkeen välein. Kun astut ruutuun, jolla ei ole kohtausta, se pyytää sellaisen itse, näyttää sen ja lukee sen ääneen.
- **Raja 20 automaattista pyyntöä kävelyajoa kohti.** Laskuri nollautuu, kun kävelytila kytketään uudelleen päälle. Explore here ei lasketa siihen.
- **Käydyt ruudut** pidetään muistissa ajon ajan. Takaisin samaan ruutuun mennessä näytetään sen kohtaus ilman pyyntöä.
- **Vain auki ollessa.** Kävelytila pysähtyy, kun sovellus menee taustalle, ja paluussa näytetään siitä kertova viesti.
- **Yksi pyyntö kerrallaan,** ja epäonnistunut ruutu yritetään uudelleen seuraavassa sijaintipäivityksessä.

**Mitä Unity-sovellus ei vielä tee:**
- Sillä ei ole ruudun tunnistetta eikä käsitettä siitä, että astuu uuteen ruutuun.
- Sen GPS-siirtymä on rajattu 30 metriin keskeltä. Raja tehtiin askelpainikkeille kokeilussa. GPS-siirtymä on jo omassa ruudussaan sen laskutavan takia, joten raja leikkaa näkymää kävellessä (ks. päätös 4).
- Se pitää muistissa vain viimeisimmän kohtauksen, ei yhtä kohtausta ruutua kohti.

## 2. Rajaus

| Vaiheessa 3 | Ei vaiheessa 3 |
|---|---|
| Kävelytilan kytkin: uusi kohtaus, kun astut uuteen ruutuun | Taustasijainti tai kävely, kun sovellus on suljettu |
| 20 automaattisen pyynnön raja ajoa kohti | Taustapalvelun isännöinti, HTTPS tai julkaisuversio, joka tavoittaa taustapalvelun (ks. päätös 7) |
| Käydyn ruudun muisti, vain ajon ajan | Kävelyn tallentaminen puhelimeen tai kävelyhistorian lähettäminen |
| Ruudun kohtaus ja miljöö muistissa, ei pyyntöä uudelleen käydessä | AR ja kamera (vaihe 4) |
| Viestit rajasta, sijainnin katoamisesta, taustapysäytyksistä ja virheistä | Muutokset taustapalveluun, kehotteeseen tai tekoälyyn |
| Kehitysversion tapa ylittää ruutuja ilman kävelyä | Paremmat ympäristömallit (omistajan tahdissa) |

## 3. Hyväksynnät ja tarkistukset ennen aloitusta

1. **Automaattiset pyynnöt ovat tietosuojamuutos.** Tähän asti puhelin lähetti pyöristetyn sijainnin vain, kun painoit Exploreä. Kävelytilassa se lähettää yhden pyöristetyn sijainnin jokaisesta uudesta ruudusta, johon astut, kun sovellus on auki. AGENTS.md:n kohdan 10 mukaan tähän tarvitaan omistajan hyväksyntä, jonka päätös 1 antaa. Koodin katselmoi silti ihminen ennen yhdistämistä.
2. **Ei uutta lupaa.** Kävelytila käyttää jo myönnettyä sijaintilupaa. Se toimii vain, kun sovellus on auki, kuten Flutterissa.
3. **Ei uusia paketteja.** Kaikki rakennetaan Unitysta ja `GeoStory.Core`-luokan tavallisista luokista.
4. **Haara.** Päätös 8: vaiheen 2 haara yhdistetään `unity-3d-poc`-haaraan, ja vaihe 3 jatkuu haarassa `unity-3d-phase3`, joka luodaan yhdistetystä `unity-3d-poc`-haarasta. Mitään ei yhdistetä `main`-haaraan.

## 4. Vaiheet

Koot ovat likimääräisiä. Yksi sessio tarkoittaa yhtä työrupeamaa. Raja on 6 sessiota (päätös 6).

| Vaihe | Mitä | Valmis, kun | Koko |
|---|---|---|---|
| **0. Päätä** | Omistaja vastaa lukuun 7 | Vastaukset on kirjattu | Lyhyt |
| **1. Yhteinen logiikka ja testit** | Tavalliset luokat `GeoStory.Core`-kirjastoon: ruudun tunniste pyöristetystä sijainnista (sama sääntö kuin Flutterin `SquareId`), kävelysessio (pyyntölaskuri, 20 rajan, käydyn ruudun muisti, epäonnistuneen ruudun uusintasääntö) ja sääntö "astuttiin uuteen ruutuun". Edit Mode -testit, mukaan lukien arvot, jotka on tarkistettu Flutterin säännöllä | Testit menevät läpi komentoriviltä | 1 sessio |
| **2. Kävelysilmukka ja muisti** | Kävelytilan ollessa päällä jokainen sijaintipäivitys verrataan nykyiseen ruutuun. Uusi ruutu ilman kohtausta saa yhden automaattisen pyynnön, samalla yksi kerrallaan -säännöllä kuin Explore here. Käydyn ruudun tallennettu kohtaus ja miljöö näytetään ilman pyyntöä. GPS-siirtymää ei enää rajata 30 metriin (päätös 4) | Uuteen ruutuun astuminen antaa yhden pyynnön ja yhden uuden kohtauksen, takaisin meneminen ei yhtään | 1 sessio |
| **3. Kävelytila käyttöliittymässä** | Kävelytilan kytkin, joka näkyy myös julkaisuversiossa. Viestit rajasta, sijainnin katoamisesta, taustapysäytyksestä (näytetään paluussa), evätystä luvasta ja epäonnistuneesta pyynnöstä. Kävelytila pysähtyy, kun sovellus menee taustalle | Jokainen viesti tulee näkyviin omassa tapauksessaan, eikä sovellus koskaan mene tyhjäksi | 1 sessio |
| **4. Ruutujen ylitys ilman kävelyä** | Vain kehitysversiossa oleva "siirry ruudun yli" -ohjain, joka siirtää siirtymän ruudun reunan yli, kuten Flutterin kehitysohjain. Sillä kävelysilmukka voidaan testata sisällä | Kolmen tai useamman ruudun ylitys sisällä antaa kolme tai useampia uutta kohtausta, ja raja voidaan saavuttaa tarkoituksella | Lyhyt |
| **5. Mittaa** | Aja luvun 5 testitaulukko puhelimella, mukaan lukien yksi ulkokävely 30–60 minuuttia kävelytilan ollessa päällä | Jokaisella rivillä on luku tai kyllä/ei | 1 sessio |
| **6. Tietosuojatarkistus** | Lokin tarkistus, taustapalvelun lokin tarkistus, luvan tarkistus ja ihmisen katselmointi uudesta koodista | Katselmointi on kirjattu, ja havainnot kertovat, pitääkö jotain muuttaa | Lyhyt |
| **7. Raportti ja opas** | Kirjoita vaiheen 3 havainnot ja päivitä rakennusopas suomeksi ja englanniksi sekä päivitä Unity-suunnitelma | Omistaja voi päättää vaiheesta 4 | Lyhyt |

## 5. Miten tiedämme, onnistuiko

| Tarkistus | Läpäisy | Mitä se kertoo |
|---|---|---|
| Astu uuteen ruutuun | Yksi automaattinen pyyntö, yksi uusi kohtaus, luetaan ääneen, miljöö vaihtuu | Kävelytila toimii |
| Palaa käytyyn ruutuun | Ei pyyntöä (taustapalvelun lokiin ei tule uutta `scene_served`-riviä), vanha kohtaus ja miljöö palaavat | Muisti toimii |
| Raja | 20 uuden ruudun jälkeen viesti kertoo rajan täyttyneen, eikä pyyntöjä lähde enää. Kävelytilan kytkeminen pois ja päälle aloittaa laskennan alusta | Kustannusraja toimii |
| Tausta | Kävelytila pysähtyy, ja paluussa viesti kertoo siitä | Sijaintia käytetään vain auki ollessa |
| Sijainti kadonnut tai lupa evätty | Ystävällinen viesti, ei kaatumista | Virheet ovat turvallisia |
| Taustapalvelu pysäytetty | Ystävällinen viesti, ja seuraava sijaintipäivitys yrittää ruutua uudelleen | Uusintayritys toimii |
| Yksi pyyntö kerrallaan | Uusi ruutu, johon astutaan pyynnön ollessa käynnissä, odottaa vuoroaan, eikä kaksi pyyntöä kulje yhtä aikaa | Sääntö pitää |
| Ruudunpäivitys | 30 tai parempi kävellessä, kun miljöö on näkyvissä | Kävely ei hidasta näkymää |
| Ulkokävely 30–60 minuuttia | Akun kulutus, lämpö, automaattisten pyyntöjen määrä ja ajoitus kirjataan | Onko kävelytila kunnossa oikealla kävelyllä |
| Puhelimen loki | Ei koordinaatteja eikä ruudun tunnisteita | Tietosuoja pitää |
| Taustapalvelun loki | Vain tapahtumat, lähteet ja ajat | Tietosuoja pitää myös palvelimella |
| Julkaisuversio | Kävelytilan voi kytkeä päälle ja se näyttää ystävällisen viestin, eikä taustapalvelun lokiin tule riviä | Julkaisuversio ei vieläkään tee kutsuja |

## 6. Tietosuoja- ja tietoturvatarkistukset

- **Automaattiset pyynnöt lähettävät yhden pyöristetyn sijainnin jokaisesta uudesta ruudusta.** Kävelyllä se on sarja ruutuja, ei yksittäinen painallus. Omistaja hyväksyy tämän päätöksessä 1, ja se kirjataan.
- **Vain auki ollessa.** Kävelytila pysähtyy taustalla, sijaintipalvelu pysähtyy sen mukana, eikä sovellus pidä sijaintia suljettuna.
- **Käydyt ruudut ovat vain muistissa** ajon ajan. Niitä ei tallenneta puhelimeen eikä lähetetä minnekään, ja ne katoavat sovelluksen sulkeutuessa.
- **Lokeissa on vain tapahtumien nimiä, lukuja ja aikoja.** Ei ruudun tunnisteita, ei sijainteja. Kävelytapahtuma kirjataan esimerkiksi nimellä `walk_new_square` tai `walk_limit_reached`, ei koskaan ruudun kanssa.
- **Näkymä lukee sijaintia tiheästi, mutta pitää vain siirtymän,** muistissa, kuten vaiheessa 2.
- **Kustannusrajat:** 20 automaattista pyyntöä ajoa kohti, yksi pyyntö kerrallaan, taustapalvelun nopeusraja ja sen välimuisti.
- **Ei avaimia tai salaisuuksia** sovelluksessa. Sovellus ei silti koskaan kutsu tekoälyä.
- **Ei kameraa eikä taustasijaintia,** kuten ennenkin.
- **Katselmointi.** Kävelytila lukee sijainnin ja lähettää sen palvelimelle, joten ihminen katselmoi koodin ennen yhdistämistä.

**Pysäytyssäännöt.** Pysähdy ja raportoi, jos:
- vaihe vaatii enemmän sessioita kuin omistaja asettaa;
- ruudunpäivitys jää alle 30:n kävellessä;
- pyyntö voidaan lähettää, kun sovellus on taustalla;
- kävelytila vaatii luvan, jota ei ole hyväksytty, tai taustasijainnin;
- lokitarkistus löytää koordinaatin tai ruudun tunnisteen.

## 7. Päätökset omistajalle

1. **Automaattiset pyynnöt kävellessä.** Päätetty (2.12.2026): kyllä, kuten Flutterissa. Vain kun sovellus on auki, yksi pyyntö uutta ruutua kohti ja alla oleva raja. Tämä on osion 3 tietosuojamuutos.
2. **Automaattisten kohtausten lukeminen ääneen.** Päätetty (2.12.2026): kyllä, kuten Flutter tekee.
3. **Raja.** Päätetty (2.12.2026): 20 automaattista pyyntöä ajoa kohti, kuten Flutterissa. Kävelytilan kytkeminen pois ja päälle aloittaa laskennan alusta.
4. **Näkymän 30 metrin raja.** Päätetty (2.12.2026): poistetaan GPS-siirtymältä, koska se on jo omassa ruudussaan. Askelpainikkeilla raja pysyy 30 metrinä.
5. **Kehitysversion ruutujen ylitys.** Päätetty (2.12.2026): kyllä, kuten Flutterin "Move 150 m north", jotta kävelytilaa voi testata sisällä, missä GPS on liian epätarkka.
6. **Sessioraja.** Päätetty (2.12.2026): 4 sessiota tälle vaiheelle. Omistaja nosti rajan 6:een samana päivänä myöhemmin. Vaiheen 2 sessioraja (sen päätös 6) on yhä auki.
7. **Julkaisuversiot.** Päätetty (2.12.2026): vaihe 3 testataan vain kehitysversioilla Tailscalen kautta. Julkaisuversio, joka tavoittaa taustapalvelun, tarvitsee isännöintipäätöksen (alue, HTTPS ja se, miten julkaisuversio saa osoitteensa). AGENTS.md:n kohta 10 jättää sen omistajalle, eikä se kuulu vaiheeseen 3.
8. **Haara.** Päätetty (2.12.2026): vaiheen 2 haara yhdistetään `unity-3d-poc`-haaraan, ja vaihe 3 jatkuu haarassa `unity-3d-phase3`, joka luodaan yhdistetystä `unity-3d-poc`-haarasta. Vaiheen 2 haaraa ei yhdistetä `main`-haaraan.

Kaikki kahdeksan päätöstä on tehty, joten vaiheen 3 vaihe 2 (kävelysilmukka) voi alkaa.

## 8. Riskit

| Riski | Mitä tehdä |
|---|---|
| Automaattiset pyynnöt lähettävät enemmän sijainteja kuin ihmiset odottavat | Päätös 1, vaiheen 6 katselmointi ja lokitarkistus |
| Nopea kävely ylittää useita ruutuja kerralla, ja pyynnöt kasautuvat | Yksi pyyntö kerrallaan, 20 rajan ja taustapalvelun nopeusraja. Viesti selittää odotuksen |
| Kävelytila tyhjentää akun pitkällä kävelyllä | Mittaa vaiheessa 5 ja raportoi rehellisesti. Vähennä päivitystiheyttä vain, jos luvut sitä vaativat |
| 30 metrin rajan poisto saa näkymän hyppäämään ruudun reunalla | Testaa ulkona ja sisällä ruudun ylitys -ohjaimella (vaihe 4) |
| Puhelimen lokipuskuri täyttyy pitkällä kävelyllä | Suurenna se ennen kävelyä, kuten vaiheessa 2 |
| Taustapalvelu tavoitetaan vain Tailscalen kautta | Sopii tähän vaiheeseen. Isännöinti on erillinen päätös (päätös 7) |
| Kävelytila saa tekoälyn toistamaan itseään useammin | Kirjataan havaintoihin. Kehotteen vaihtelu on taustapalvelun kysymys |

## 9. Mitä tulee jälkeen

Jos vaihe 3 menee läpi, vaihe 4 lisää AR:n kameralla. Sen tietosuojatarkastus tehdään ensin, kuten Unity-suunnitelma vaatii, ja kameraa käytetään vain elävään näkymään, ei koskaan tallenneta, säilytetä tai lähetetä.
