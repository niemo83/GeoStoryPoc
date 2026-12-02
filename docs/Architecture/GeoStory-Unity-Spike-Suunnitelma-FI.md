# GeoStory: Unity-kokeilun suunnitelma

**Tila:** kokeilu on tehty (vaiheet 0–7, 2.12.2026) ja se menee läpi. Tulos, mittaukset ja suositus ovat [havainnoissa](GeoStory-Unity-Spike-Loydokset-FI.md). Omistajan päätökset on kirjattu lukuun 8, ja Unity-projekti on kansiossa `apps/mobile_ar`.

Tämä on [Unity-suunnitelman](GeoStory-Unity-Suunnitelma-FI.md) vaiheen 1 yksityiskohtainen suunnitelma. Kokeilu (englanniksi spike) on pieni, aikarajattu koe. Sen tehtävä on vastata yhteen kysymykseen edullisesti, ei rakentaa tuotetta.

> **Kysymys:** voiko Unity näyttää yksinkertaisen 3D-version GeoStory-ruudusta testipuhelimessamme, kääntää sen puhelimen suunnan mukaan ja antaa meidän kävellä sen läpi sujuvasti, hyväksyttävällä työmäärällä, sovelluskoolla ja akunkulutuksella?

---

## 1. Oletukset

Omistaja on vahvistanut nämä (luku 8).

| Oletus | Syy |
|---|---|
| Unity on **erillinen sovellus** (vaihtoehto A Unity-suunnitelmassa), ei upotettu Flutter-sovellukseen | Yksinkertaisin, eikä Flutter-sovellusta vaaranneta |
| **Vain Android**, testataan samalla puhelimella kuin Flutter-sovellus | Sama langaton vianetsintä |
| Kokeilu käyttää **Unityn valmiita muotoja** (kuutiot, sylinterit, kartiot) yksinkertaisin värein, ei ladattuja 3D-resursseja. Oikeat mallit tulevat myöhemmin | Ei resurssilisenssejä tarkistettavaksi, ja kokeilu näyttää moottorin, ei taidetta |
| Kokeilu on **kovakoodattu**: ei taustapalvelua eikä puhetta | Pitää sen pienenä. Ne tulevat myöhemmissä vaiheissa |

## 2. Mitä kokeilu rakentaa

Yksi kohtaus, joka vastaa Flutterin ympärilläsi-näkymän järvenrantamiljöötä:
- taivas, maa, kukkuloita horisontissa, järvi sekä muutama mökki ja mänty yksinkertaisista muodoista;
- esineet sijoitetaan ilmansuunnan ja etäisyyden mukaan ruudun keskeltä, horisontti 50 m päässä. Nämä ovat samat luvut kuin Flutter-näkymässä, joten sovelluksia voi verrata rinnakkain;
- näkymä kääntyy puhelimen suunnan mukaan;
- **oikea GPS:** kun kävelet ulkona, näkymä liikkuu mukanasi ruudun sisällä kuten Flutter-sovelluksessa. Käytetään vain siirtymää ruudun keskeltä, ja se pysyy muistissa;
- neljä ruudulla olevaa painiketta, **Step 10 m north / east / south / west**, sisätiloissa testaamiseen, missä GPS on liian epätarkka. Ne toimivat kuten Flutter-sovelluksen debug-painikkeet: ne siirtävät sinua 10 m, enintään 30 m keskeltä, ja näkymä liukuu uuteen paikkaan. Ensimmäisen askeleen jälkeen todellinen sijainti sivuutetaan, ja **Use GPS** -painike antaa ohjauksen takaisin sille.

**Ei kokeilussa:** taustapalvelu, kohtauksen teksti, puhe, kävelytila (uusi kohtaus uuteen ruutuun astuttaessa), AR ja kamera, iOS ja oikea taide.

## 3. Ennen aloitusta: hyväksynnät ja tarkistukset

Kaikki nämä sovittiin ennen kokeilun alkua.

1. **Unity Hub ja Unity Editor** Android-tuella, nykyisellä pitkäaikaisen tuen (LTS) versiolla. Omistaja asentaa ne itse ja kertoo polut tarvittaessa. Lataus on suuri (useita Gt), joten tarkista vapaa levytila.
2. **Unityn lisenssiehdot.** Omistaja on päättänyt: projekti käyttää Unityn ilmaista henkilökohtaista tilausta, ensin demonstraatioon ja sitten yksittäisen henkilön harrasteprojektina, ei kaupalliseen käyttöön. Omistajan on tarkistettava nykyiset ehdot ennen kaupallista tai liiketoiminnallista käyttöä, koska Unityn tilaukset ja rajat muuttuvat. Majoitusliiketoiminta ei saa käyttää kokeilua tai sen tuloksia tämän lisenssin alla.
3. **Haara ja kansio.** Päätetty: haara on `unity-3d-poc`, luotu haarasta `graphical-poc`, ja Unity-projekti tulee kansioon `apps/mobile_ar`. Tämä vastaa Flutter-sovelluksen kansiota `mobile_2d`. Arkkitehtuurisuunnitelmassa on nyt sama kansion nimi, `apps/mobile_ar`.
4. **Android-työkalut.** Unity voi käyttää jo asennettuja Android-työkaluja tai tuoda omansa. Osoittaisin sen mahdollisuuksien mukaan olemassa oleviin, jotta ei tule kahta kopiota.

## 4. Vaiheet

Koot ovat likimääräisiä. Yksi sessio tarkoittaa yhtä työrupeamaa, kuten tähänkin asti. Raja on 4 sessiota (luku 7).

| Vaihe | Mitä | Valmis, kun | Koko |
|---|---|---|---|
| **0. Päätä** | Omistaja vastaa lukuun 8 ja tarkistaa lisenssin | Tehty: vastaukset ja lisenssi on kirjattu | Lyhyt |
| **1. Hello world** | Asenna Unity, luo projekti, rakenna tyhjä kohtaus ja aja se puhelimessa langattomalla vianetsinnällä | Värillinen kohtaus toimii puhelimessa | 1 sessio |
| **2. Tietosuoja-asetukset** | Lisää Unityyn sopiva `.gitignore`, poista projektipohjan analytiikka- ja mainospaketit ja tarkista rakennetun sovelluksen luvat | Luvun 6 tarkistukset menevät läpi tyhjälle projektille | Lyhyt |
| **3. Järvenrantaruutu** | Rakenna kohtaus yksinkertaisista muodoista, esineet suunnan ja etäisyyden mukaan | Kohtaus näyttää oikealta, kun käännät näkymää editorin työkaluilla | 1 sessio |
| **4. Käänny puhelimen mukana** | Lue puhelimen suuntasensorit ja käännä kameraa | Näkymä seuraa, kun käännyt ympäri | 1 sessio |
| **5. Askelpainikkeet ja liuku** | Lisää neljä painiketta, 30 m raja ja liukuva liike | Edessä olevat esineet kasvavat ja siirtyvät alemmas ruudulla, kun astut niitä kohti | Lyhyt |
| **6. Oikea GPS** | Lue sijaintia, kun sovellus on auki, säilytä vain siirtymä ruudun sisällä ja liikuta näkymää sillä | Ulkona kävely liikuttaa esineitä kuten Flutter-sovelluksessa | Lyhyt tai 1 sessio |
| **7. Mittaa** | Täytä luvun 5 taulukko puhelimella | Jokaisella rivillä on luku tai kyllä/ei | Lyhyt |
| **8. Raportoi** | Kirjoita lyhyt havaintomuistio ja päivitä Unity-suunnitelman vaihe 1 | Voit päättää vaiheesta 2 | Lyhyt |

**Tehty:** vaiheet 0–7 on tehty, ja vaihe 8 on [havaintomuistio](GeoStory-Unity-Spike-Loydokset-FI.md).

Yhteensä noin 4 sessiota, mikä on raja, joten pelivaraa on vähän. Suurin osa tuntemattomasta riskistä on vaiheissa 1 ja 4. Jos aika loppuu kesken, oikea GPS (vaihe 6) jätetään ensimmäisenä pois, ja raportti kertoo sen.

## 5. Mistä tiedämme, onnistuiko

Kaikki tarkistetaan puhelimella, joten näet jokaisen tuloksen itse.

| Tarkistus | Läpi | Mitä se kertoo |
|---|---|---|
| Rakentuu ja toimii puhelimessa | Ei kaatumisia 5 minuutin käytössä | Työkaluketju toimii meillä |
| Ruudunpäivitys käännettäessä ja askellettaessa | Tasaisesti vähintään 30 ruutua sekunnissa | 3D on käytännöllinen tällä puhelimella |
| Suunta | Tunnettuun suuntaan (esimerkiksi pohjoiseen kompassisovelluksen mukaan) katsominen antaa suunnilleen saman näkymän kuin Flutter-sovelluksessa | Anturin lukemaan voi luottaa |
| Kävely askelpainikkeilla | Esinettä kohti astuminen kasvattaa sen ja siirtää sen alemmas ruudulla, ja ohittaminen siirtää sen sivulle | Liikeidea siirtyy |
| Kävely ulkona oikealla GPS:llä | 15–20 m kävely esinettä kohti liikuttaa sitä kuten Flutter-sovelluksessa, ilman suuria hyppäyksiä | Oikea GPS toimii Unityssa |
| Sovelluksen koko | Kirjataan. Verrataan sitten Flutter-sovellukseen | Unityn lisäämisen hinta |
| Lämpö ja akku | 10 minuutin käytön jälkeen akun lasku ja puhelimen lämpö kirjataan | Sopiiko se 30–60 minuutin kävelyyn |
| Käännösaika | Ensimmäisen käännöksen ja pienen muutoksen aika kirjataan | Kuinka hidasta päivittäinen työ on |
| Työmäärä | Muistiinpanot siitä, mikä oli vaikeaa tai yllättävää | Kuinka realistisia myöhemmät vaiheet ovat |

## 6. Tietosuoja- ja tietoturvatarkistukset

Nämä toistavat Unity-suunnitelman tarkistuslistan kokeilua varten.

- **Ei analytiikkaa, mainontaa eikä seurantaa.** Tarkista projektin pakettilista ja Unityn palveluasetukset, ja poista tai kytke pois kaikki sellainen, mitä projektipohja lisää.
  - **Kaatumisraportointi ja engine insights pysyvät pois päältä.** Ne lähettävät tietoja Unityn palvelimille. Kumman tahansa kytkeminen päälle vaatii ensin omistajan hyväksynnän. Lokit pysyvät paikallisina (Unityn konsoli ja Androidin `logcat`) eivätkä koskaan sisällä sijaintia, vaan vain tapahtumien nimiä, tilakoodeja ja ajoituksia.
  - **Tunnettu jäämä, omistajan hyväksymä:** projektipohja sisältää `unityanalytics`-moduulin. Unity Analytics, Ads, Purchasing, Crash Reporting ja Engine Insights ovat kaikki pois päältä tiedostossa `UnityConnectSettings.asset`. Moduuli voi jäädä projektiin ja käännökseen. Ennen kuin ensimmäinen käännös jaetaan, tarkista, onko sen koodi APK:ssa, ja kirjaa tulos havaintomuistioon.
- **Ei kameraa.** Kokeilu ei käytä sitä.
- **Sijainti:** pyydä vain lupa "vain sovellusta käytettäessä", älä koskaan taustasijaintia. Lue sijaintia vain, kun sovellus on auki, ja peruuta se, kun sovellus siirtyy taustalle. Säilytä muistissa vain ruudun sisäinen siirtymä. Tarkkoja koordinaatteja ei koskaan tallenneta, kirjata lokiin eikä lähetetä, eikä kokeilu lähetä mitään minnekään.
- **Luvat:** rakennuksen jälkeen lue yhdistetty Android-manifesti. Siinä saa olla vain sijaintilupa eikä mitään muuta, mitä kokeilu ei tarvitse. Julkaisuversio ei tarvitse internet-lupaa, koska kokeilu ei tee verkkokutsuja.
- **Ei avaimia tai salaisuuksia** projektissa.
- **Git:** älä koskaan tallenna Unityn generoimia kansioita (`Library`, `Temp`, `Obj`, `Logs`, `UserSettings`) tai käännöstuloksia. Ne ovat suuria ja konekohtaisia.
- **Lisenssit:** pidä listaa jokaisesta käytetystä paketista ja resurssista. Kokeilussa siinä pitäisi olla vain Unity itse ja sen vakiopaketit.
- **Katselmointi:** sijainnin lukeminen on sijaintitietojen käsittelyä, joten ihminen katselmoi sen ennen yhdistämistä.

## 7. Pysäytyssäännöt

Kokeilu päättyy **4 session** jälkeen tuloksesta riippumatta. Pysähdy ja raportoi aiemmin, jos:
- vaihe 1 (hello world puhelimessa) ei toimi 2 session jälkeen;
- ruudunpäivitys pysyy alle 30:n näin yksinkertaisella kohtauksella;
- lisenssi ei salli käyttöämme;
- kokeilu tarvitsee maksullisen resurssin, seurantapaketin tai luvan, jota ei ole hyväksytty.

Pysähtyminen on kelvollinen tulos. Se kertoisi, ettei Unity sovi meille nyt, ja juuri sitä varten kokeilu tehdään.

## 8. Päätökset (omistaja, 2.12.2026)

1. **Erillinen sovellus, vain Android, toistaiseksi.**
2. **Ensin yksinkertaiset muodot, mallit myöhemmin.**
3. **Pysähdytään 4 session jälkeen.**
4. **Oikea GPS kuuluu vaiheeseen 1**, ei lisätavoite, luvun 6 tietosuojasäännöillä.
5. **Haara** `unity-3d-poc`, luotu haarasta `graphical-poc`. **Kansio** `apps/mobile_ar`.
6. **Asennus:** omistaja asentaa Unity Hubin ja Editorin itse ja kertoo polut tarvittaessa.

**Lisenssi:** Unityn ilmainen henkilökohtainen tilaus, ensin demonstraatioon ja sitten yksittäisen henkilön harrasteprojektina, ei kaupalliseen käyttöön (luku 3, kohta 2).

## 9. Mitä seuraa

Jos kokeilu menee läpi, Unity-suunnitelman vaihe 2 yhdistää sovelluksen kohtaus-API:in samoilla tietosuojasäännöillä kuin Flutter-sovelluksessa. Jos se epäonnistuu, Flutter-sovelluksen 2,5D-näkymä pysyy ennallaan, eikä mitään ole menetetty paitsi kokeilun aika.
