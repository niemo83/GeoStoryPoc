# GeoStory: kameran tietosuojatarkistus ennen Unityn vaihetta 4 (AR)

**Tila:** luonnos omistajan päätettäväksi, kirjattu 3.12.2026 ja päivitetty samana päivänä omistajan linjaukseen (luku 5). Ensimmäinen AR-näkymä rakennettiin samana päivänä vain kehitysversioihin: luvun 7 tarkistusten tulokset ovat luvussa 10 ja [vaiheen 4 askeleen 1 löydöksissä](../Architecture/GeoStory-Unity-Vaihe4-Askel1-Loydokset-FI.md). [Unity-suunnitelman](../Architecture/GeoStory-Unity-Suunnitelma-FI.md) luku 6 vaatii tämän tarkistuksen ennen vaihetta 4, ja AGENTS.md:n luku 10 vaatii omistajan hyväksynnän uudelle luvalle, SDK:lle tai riippuvuudelle. Sovelluksen nykyinen tarkistus on [Unity-sovelluksen tietosuojatarkistuksessa](GeoStory-Unity-Tietosuojatarkistus-FI.md). Tämä on tehtävä uudelleen, kun vaihe 4 on rakennettu, luvun 7 tarkistuksilla.

## 1. Kysymys

Voiko Unity-sovellus näyttää kameran suoran kuvan, jossa on tarinan esineitä, käyttäen Googlen AR-kirjastoja siellä, missä toiminnallisuus niitä tarvitsee, niin ettei kamerasta tule tietosuojaongelmaa vieraille, joiden joukossa voi olla alaikäisiä?

## 2. Mitä sovelluksen oma kamerakoodi ei saa koskaan tehdä (kaikissa vaihtoehdoissa)

Nämä tulevat Unity-suunnitelman luvusta 6 ja AGENTS.md:n luvusta 2. Ne koskevat sitä, mitä **sovelluksen oma koodi** tekee kuvalle, ja ne pätevät jokaiseen alla olevaan vaihtoehtoon.

- **Vain näyttö.** Sovellus näyttää kameran kuvan puhelimen ruudulla eikä missään muualla. Se ei koskaan tallenna, kuvaa, ruutukaappaa, lähetä eikä kirjaa sitä lokiin.
- **Vain kun AR-näkymä on auki ja sovellus etualalla.** Kamera pysähtyy, kun sovellus menee taustalle.
- **Pyydetään käyttöhetkellä** selkeän selityksen jälkeen, ei koskaan käynnistyksessä. Jos lupa evätään, näkymä ilman kameraa toimii yhä. AR pysyy valinnaisena, ja näkymän ilman AR:ää on toimittava kaikilla puhelimilla.
- **Ei mikrofonia, ei tallennustilaa, ei taustasijaintia.**
- **Ei kasvojen, ihmisten tai paikkojen tunnistusta** sovelluksessa, eikä sovelluksen koodi välitä kamerakuvia eteenpäin.
- **Pyyntö GeoStoryn kohtaus-API:lle pysyy sellaisena kuin se on:** noin 100 metriin pyöristetty sijainti, kieli ja vuorokaudenaika.

Se, mitä AR-kirjastot itse lähettävät Googlelle, on erillinen kysymys, jota käsitellään luvussa 4 ja josta päätetään luvussa 5.

## 3. Vaihtoehdot

| | **A. Kameranäkymä, esineet paikallaan puhelimen kompassin ja gyroskoopin avulla** | **B. AR Foundation ja ARCore-liitännäinen** (liikkeen seuranta, kuvamerkit) | **C. ARCore Geospatial API tai Cloud Anchors** |
|---|---|---|---|
| Mitä se on | Kameran kuva taustana, ja 3D-esineet pysyvät paikallaan sovelluksen jo käyttämillä antureilla | Googlen AR-seuranta puhelimen kameralla ja liikeantureilla | Googlen visuaalinen paikannus: Google käsittelee kamerakuvaa ja tarkkaa sijaintia |
| Uudet paketit tai palvelut | Ei odoteta: Unityn oma kamerakuva (varmistettava rakennettaessa) | AR Foundation, ARCore-liitännäinen ja Google Play Services for AR puhelimessa | Kuten B, lisäksi Googlen pilvipalvelut ja mahdollisesti Google Cloud -avain |
| Kameratietoa poistuu puhelimesta | Ei | Googlen sivut eivät kerro, käsitelläänkö seuranta puhelimessa | Kyllä. Video ja tarkka sijainti menevät Googlelle |
| Google kerää tietoja sovelluksen käyttäjistä | Ei | **Kyllä, ominaisuuksista riippumatta:** ks. luku 4 | Kyllä, enemmän |
| Sopivuus AGENTS.md:hen nyt | Sopii | Tarvitsee omistajan hyväksynnän (sääntö 9, luku 10) | **Rikkoo säännön 1** (tarkka GPS ei koskaan poistu laitteesta) ja vaatii säännön 3 tarkistuksen (ei salaisuuksia sovelluksessa) |
| Mitä se osaa | Esineet näyttävät roikkuvan näkymässä. Ne ajelehtivat, eivätkä kiinnity pintoihin | Vakaa sijoitus, pinnat ja kuvamerkit (kyltti laiturilla) | Alle metrin sijoitus ulkona |
| Puhelimet | Mikä tahansa puhelin, jossa on kamera ja sovelluksen jo tarvitsemat anturit | Vain ARCorea tukevat puhelimet | Vain ARCorea tukevat puhelimet |

## 4. Mitä Google sanoo ARCoresta (vaihtoehdot B ja C)

Luettu Googlen omilta sivuilta 3.12.2026 ([käyttäjien yksityisyysvaatimukset](https://developers.google.com/ar/develop/privacy-requirements), [Data safety -lomake](https://developers.google.com/ar/develop/play-safety-label), [visuaalisen tiedon käyttö](https://developers.google.com/ar/data-privacy), [mitä Google Play Services for AR kerää](https://support.google.com/ar?p=how-google-play-services-for-ar-handles-your-data)). Sivut kertovat kuvaavansa ARCoren uusinta versiota eivätkä anna päivämäärää, joten ne on luettava uudelleen vaiheen 4 alussa.

- **Aina kerätään, ARCore-ominaisuuksista riippumatta:** Google-tilin tunnisteet, jos käyttäjä on kirjautunut (laitetunnisteet, jos ei), suorituskyky- ja diagnostiikkatiedot sekä tieto siitä, mitä ARCore-toimintoja sovellus kutsuu. Google kutsuu keräystä "pakolliseksi" ja sanoo tallentavansa tiedot "analytiikan tuottamiseksi". Se sanoo, ettei tietoja jaeta kolmansille osapuolille ja että ne salataan siirrossa. **Sivut eivät kuvaa mitään tapaa, jolla sovellus tai käyttäjä voisi kytkeä keräyksen pois.** ARCoren oman keräyksen osalta ei siis ole mitään kytkettävää päälle tai pois.
- **Kerätään vain joillakin ominaisuuksilla:** video ja tarkka sijainti Geospatial API:lla sekä video Cloud Anchorsilla.
- **Näillä sivuilla ei kerrota:** käsitelläänkö pelkkä liikkeen seuranta ja kameranäkymä kokonaan puhelimessa, ja mihin aina kerättävät tiedot liitetään.
- **Mitä sovelluksen on tehtävä:** kertoa Google Play Services for AR:n käytöstä ja siitä, miten se kerää tietoa, selvästi sovelluksessa, ja Cloud Anchorsia tai Geospatialia käytettäessä näyttää ilmoitus siitä, että Google käsittelee kameran ja sijainnin anturitietoja. Google Playssa julkaistun sovelluksen on lisäksi vastattava rehellisesti Data safety -lomakkeeseen. Puhelimessa on oltava myös Google Play Services for AR, jonka asennuksen sovellus tarkistaa ajon aikana.

## 5. Omistajan linjaus (3.12.2026)

1. **AR on mukana vaiheen 4 varhaisessa kehityksessä,** ei jätetä myöhemmäksi.
2. **Googlen AR-kirjastot sekä Geospatial API ja Cloud Anchors ovat mahdollisia, jos toiminnallisuus niitä tarvitsee.** Tämä tarkoittaa, että sääntö "tarkka GPS ei koskaan poistu laitteesta" on tarkistettava tätä tapausta varten.
3. **Analytiikan saa kytkeä päälle AR:lle, jos se auttaa AR-kehitystä.** Tämä on tarkennettava: ks. kysymys 1 luvussa 8.
4. **iOS tulee myöhemmin,** koska iPhonea ei ole testattavaksi.

**Mitä tämä tarkoittaa ja mitä ehdotan.** Nämä ovat omistajan päätettäviä, ja AGENTS.md:n luvun 2 sääntöjä voi muuttaa vain omistaja. Muutos, joka avaa oven kameralle, tarkalle sijainnille ja tunnisteille, on suurin siellä, missä yleisössä voi olla alaikäisiä, joten ehdotan sen avaamista vaiheittain:

- **Rakenna B ensin,** kuvamerkkeineen ja pintoineen, kehitysversioihin nimetyille sisäisille testaajille. Tämä hyväksyy Googlen pakollisen keräyksen näissä versioissa.
- **Käytä C:tä vasta, kun jokin konkreettinen ominaisuus sitä tarvitsee,** ja silloinkin vain samoissa sisäisissä versioissa, kunnes tietosuojan vaikutustenarviointi (DPIA) on tehty, kuten arkkitehtuurisuunnitelman luku 3.2 jo sanoo sen olevan tehtävä. Versiot, jotka vieraat, joiden joukossa voi olla alaikäisiä, voivat asentaa, eivät käytä C:tä ennen sitä.
- **Pidä A varavaihtoehtona** puhelimille, joissa ei ole ARCorea, ja vieraiden versioille sillä aikaa. Se on myös tapa pitää näkymä ilman AR:ää toimivana kaikkialla.

**Omistajan vastaukset (3.12.2026, myöhemmin):**
- **Analytiikka:** ARCoren oma keräys hyväksytään.
- **Geospatial ja Cloud Anchors:** omistaja kysyi, tarvitaanko ne pelin rakentamiseen. Niitä ei tarvita (alla), joten ne jäävät myöhemmäksi vaihtoehdoksi.
- **Sijainnin lähettäminen Googlelle:** omistaja noudattaa linjaa, jonka ihmiset hyväksyvät navigointisovelluksissa, ja pyytää tarkistamaan asian, jos se osoittautuu vaikuttavan yksilöiden turvallisuuteen.
- **Testaajille kerrotaan** kameraluvasta ja ARCoresta. Luonnostekstit ovat luvussa 9.
- **Riippuvuudet hyväksytty** siellä, missä AR niitä tarvitsee: AR Foundation, ARCore-liitännäinen, Google Play Services for AR ja XR Interaction Toolkit. Kolme ensimmäistä tarvitaan vaihtoehtoon B, ei vaihtoehtoon A.

**Tarvitaanko Geospatial ja Cloud Anchors pelin rakentamiseen?** Ei. ARCore-seuranta (vaihtoehto B) antaa kameranäkymän, liikkeen seurannan, pinnat ja kuvamerkit, mitä ensimmäinen AR-kohtaus tarvitsee. Geospatial API on tarkoitettu esineen sijoittamiseen täsmälliseen ulkopaikkaan alle metrin tarkkuudella niin, että se näyttää samalta kaikille ja pysyy paikallaan, esimerkiksi laituriin kiinnitetty tarinan esine. Cloud Anchors on tarkoitettu sijoitetun esineen jakamiseen laitteiden tai käyntikertojen välillä. GeoStoryn kohtaukset ovat ruututasolla (noin 100 m), ja arkkitehtuurisuunnitelma suosittelee jo GPS:ää kohtaan "olet lähellä" sekä kuvamerkkejä tarkkaan AR:ään. Ne tulevat kysymykseen vain, jos tarina tarvitsee täsmällistä sijoitusta todelliseen maailmaan tai jaettua AR:ää.

**Sijainnin lähettäminen kuten navigointisovellus tekee.** Vertaus pätee osittain: kummassakin käyttäjän sijainti menee Googlelle, jotta ominaisuus toimii. Ero: navigoinnissa käyttäjä käynnistää ominaisuuden ja tietää sen olevan Googlen, mutta tässä Google saa myös kameran videota, vieras voi olla alaikäinen ja paikka on kiinteistö, jossa hän yöpyy. Siksi ilmoituksen on oltava selkeä, ja vieraille se pitäisi kysyä suostumuksena. Sisäisille testaajille selkeä ilmoitus riittää. Siksi poikkeus koskee vain AR-näkymää, alkaa testaajista ja tarkistetaan ennen vieraiden versiota.

## 6. Ehdotettu sanamuoto AGENTS.md:n lukuun 11 (omistajan lisättäväksi)

En muokkaa AGENTS.md:tä itse (sen luku 9). Tämä on sanamuoto, jonka voit muokata ja lisätä, jos olet samaa mieltä. Se noudattaa luvun 11 sääntöä, jonka mukaan omistajan lisäykset ovat ensisijaisia yllä oleviin oletuksiin nähden.

> **AR-kehitys (vaihe 4), omistajan lisäämä <päivämäärä>.**
> 1. **Säännön 1 poikkeus Google ARCorelle.** AR-näkymän ollessa auki Googlen ARCore (Geospatial API tai Cloud Anchors, kun jokin ominaisuus niitä tarvitsee) saa käsitellä tarkkaa sijaintia ja kameratietoa. Tämä koskee vain nimettyjen sisäisten testaajien versioita. Se ei koskaan päädy GeoStoryn taustapalveluun, kehotteisiin, lokeihin, analytiikkaan eikä testeihin, ja taustapalvelu pyöristää sijainnit edelleen. Versiot, jotka vieraat voivat asentaa, eivät käytä näitä rajapintoja ennen kuin DPIA on tehty ja omistaja on hyväksynyt sen kirjallisesti. Poikkeus tarkistetaan uudelleen, jos se osoittautuu vaikuttavan yksilöiden turvallisuuteen.
> 2. **Säännön 9 poikkeus AR:lle.** Googlen sisäänrakennettu ARCore-tiedonkeruu hyväksytään AR-kehitykseen. Mitään muuta analytiikka-, mainos- tai seuranta-SDK:ta ei lisätä, ellei omistaja nimeä sitä.
> 3. **Sääntö 3 pätee edelleen.** Mitään Google Cloud -avainta tai muuta salaisuutta ei viedä sovellukseen. Geospatialin valtuutustapa valitaan ja hyväksytään ennen käyttöä.
> 4. **Kamera.** Sovelluksen oma koodi ei koskaan tallenna, säilytä, lähetä eikä kirjaa kamerakuvia. Kamera on käynnissä vain AR-näkymän ollessa auki ja sovelluksen ollessa etualalla.
> 5. **Hyväksytyt riippuvuudet:** AR Foundation, ARCore XR -liitännäinen, Google Play Services for AR ja XR Interaction Toolkit (kolme ensimmäistä tarvitaan vaihtoehtoon B, ei A:han).
> 6. **Toistaiseksi vain Android.** iOS (ARKit) tarvitsee oman tarkistuksensa ja tehdään myöhemmin.

## 7. Mitä tarkistetaan, kun vaihe 4 on rakennettu

- **Manifesti:** `CAMERA` ja jokainen ARCore-merkintä, jonka Unity lisää, kukin selitettynä. Ei mikrofonia, ei tallennustilaa.
- **Ei tallennuskoodia:** hae koodista ruutukaappaukset, pikselien luvut, kuvan koodaus, tiedostoon kirjoitus ja lähetykset, jotka koskevat kameran kuvaa, eikä löydy yhtään. Tarkista, että ARCoren Recording and Playback on pois.
- **Verkkoliikenne:** AR-näkymän ollessa auki kohtaus-API:n pyyntö on yhä ainoa pyyntö, jonka sovelluksen koodi tekee. Kaikki muu on ARCoren, ja se luetellaan ja selitetään.
- **Vain etualalla:** kamera pysähtyy keskeytyksessä, ja loki näyttää sen.
- **Epääminen toimii:** kun kameralupa evätään, sovellus näyttää yhä näkymän ilman AR:ää ja ystävällisen viestin.
- **Lokit:** vain tapahtumien nimiä, ei mitään kamerasta eikä tarkkaa sijaintia.
- **ARCore-ominaisuudet:** mitkä ovat päällä, testaajille näytettävä ilmoitus sanatarkasti sekä uusi lukukerta Googlen sivuista.
- **Mitkä versiot saavat käyttää mitäkin ominaisuutta,** kuten luku 6 määrittää.

## 8. Omistajan vastaukset ja mitä on vielä auki

| Kysymys | Vastaus (3.12.2026) |
|---|---|
| Mikä analytiikka | ARCoren oma keräys hyväksytään. Muuta analytiikkatyökalua ei ole nimetty |
| Ketkä saavat Geospatial- ja Cloud Anchors -versiot | Ei tarvita nyt (luku 5). Kun jokin ominaisuus niitä tarvitsee: sisäiset testaajat ensin, kunnes DPIA on tehty |
| Säännön 1 poikkeus | Vain Google ARCorelle AR-näkymän ollessa auki, kuten luvussa 6 on luonnosteltu, ja tarkistetaan, jos se vaikuttaa yksilöiden turvallisuuteen |
| Ilmoitus ja selitys | Testaajille kerrotaan kameraluvasta. Sanamuoto luonnosteltu luvussa 9 |
| Riippuvuudet | Hyväksytty siellä, missä AR niitä tarvitsee: AR Foundation, ARCore-liitännäinen, Google Play Services for AR ja XR Interaction Toolkit |

**Yhä auki:** tarkistus, kun vaihe 4 on rakennettu (luku 10 on vasta ensimmäinen AR-askel), sekä teksti 9.2 testaajille. iOS tulee myöhemmin. Omistaja on lisännyt luvun 6 sanamuodon AGENTS.md:hen (luku 11) ja hyväksynyt tekstin 9.1 3.12.2026.

## 9. Luonnostekstit omistajan hyväksyttäviksi

**9.1 Ennen kameralupaa** (näytetään sovelluksessa ennen Androidin omaa ikkunaa):

> GeoStory käyttää kameraasi näyttääkseen tarinan ympärilläsi olevassa maailmassa. Kuva pysyy puhelimessasi: sovellus ei tallenna, säilytä eikä lähetä sitä. AR-näkymä käyttää Google Play Services for AR:ää (ARCore), jonka tarjoaa Google ja jota koskee Googlen tietosuojakäytäntö. ARCore kerää joitakin laite- ja käyttötietoja Googlen kuvaamalla tavalla. Katso, minne kävelet, erityisesti veden ja liikenteen lähellä.
> [Jatka] [Ei nyt]

**9.2 Tiedote testaajille** (annetaan testiversion mukana, sovelluksen ulkopuolella):

> Tässä testiversiossa on AR-näkymä. Kun avaat sen, sovellus pyytää lupaa käyttää kameraa. Kameran kuva näytetään vain ruudulla, eikä sovellus tallenna, säilytä eikä lähetä sitä. AR-näkymä toimii Google Play Services for AR:n (ARCore) varassa, joka kerää joitakin laite- ja käyttötietoja Googlen kuvaamalla tavalla. Voit välttää sen olemalla avaamatta AR-näkymää. Jos versio käyttää myös Googlen sijaintiominaisuuksia, sovellus näyttää tämän tekstin niiden alkaessa: "To power this session, Google will process sensor data (e.g., camera and location)." sekä "learn more" -linkin.

## 10. Ensimmäinen AR-versio (3.12.2026)

Ensimmäinen AR-näkymä rakennettiin vaiheen 4 askeleessa 1 **vain kehitysversioihin**. Tiedot paketteineen ja versioineen ovat [vaiheen 4 askeleen 1 löydöksissä](../Architecture/GeoStory-Unity-Vaihe4-Askel1-Loydokset-FI.md). Lyhyesti luvun 7 tarkistuksia vasten:

| Tarkistus | Tila |
|---|---|
| Manifesti | Kehitys-APK: CAMERA ja ARCore-merkintä arvolla "optional", ei mikrofonia eikä tallennustilaa. **Julkaisu-APK: ei kameralupaa eikä ARCore-merkintöjä.** Yksityinen lupa `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` tulee kirjastosta `androidx.core`, eikä AR aiheuta sitä |
| Ei tallennuskoodia | Tehty koodihaulla: ei löydy. ARCoren tallennus ja toisto ei ole käytössä |
| Verkkoliikenne | Koodin perusteella AR-kohtauksessa ei ole verkkokoodia. **Ei mitattu.** ARCoren oma liikenne on vielä listaamatta |
| Vain etualalla | Koodin perusteella. **Ei kokeiltu puhelimella** |
| Epäys toimii | Koodin ja testien perusteella. **Ei kokeiltu puhelimella** |
| Lokit | Vain tapahtumien nimiä. Viimeisen ajon puhelinloki skannattiin: ei koordinaatteja, ei mitään kamerasta |
| ARCoren ominaisuudet | Seuranta, tasojen tunnistus ja säteenheitto. Cloud Anchors pois, Geospatial ei asennettu |
| Ilmoitus testaajille | Teksti 9.1 (hyväksytty) näytetään sovelluksessa. Teksti 9.2 on vielä jakamatta |
| Mitkä versiot | Vain kehitysversiot. ARin kytkeminen päälle julkaisuversioissa vaatii ensin omistajan päätöksen, ks. löydösten luku 9 |

Tarkistus on silti tehtävä uudelleen, kun vaihe 4 on rakennettu, ja yllä olevat avoimet kohdat mukana.
