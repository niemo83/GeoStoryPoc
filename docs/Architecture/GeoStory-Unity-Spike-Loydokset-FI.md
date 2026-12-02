# GeoStory: Unity-kokeilun havainnot

**Tila:** kokeilu on tehty (vaiheet 0–7 [kokeilusuunnitelmasta](GeoStory-Unity-Spike-Suunnitelma-FI.md), 2.12.2026). Tämä muistio on raportti (vaihe 8). Omistaja päättää [Unity-suunnitelman](GeoStory-Unity-Suunnitelma-FI.md) vaiheesta 2.

## 1. Tulos lyhyesti

**Kokeilu menee läpi.** Unity näyttää yksinkertaisen 3D-järvenrantaruudun testipuhelimessa 60 ruudun sekuntivauhdilla. Näkymä kääntyy puhelimen mukana, liikkuu askelpainikkeilla ja oikealla GPS:llä, ja sovellus on suunnilleen yhtä suuri kuin Flutter-sovellus. Yksikään tarkistus ei epäonnistunut, eikä mikään pysäytyssääntö lauennut.

Mitä rakennettiin (haara `unity-3d-poc`, kansio `apps/mobile_ar`): järvenrantakohtaus Unityn valmiista muodoista (maa, järvi, viisi mökkiä, kuusi mäntyä, kukkulat), sijoitettuna ilmansuunnan ja etäisyyden mukaan horisontti 50 m päässä; kääntyminen gyroskoopilla ja kompassilla; neljä askelpainiketta (10 m, enintään 30 m keskeltä) liukuvalla liikkeellä; sekä oikea GPS, joka säilyttää vain siirtymän ruudun keskeltä, muistissa.

## 2. Tarkistukset

Testipuhelin, Android, Unity 6000.6.11f1. "Omistaja" tarkoittaa projektin omistajan omaa havaintoa puhelimella.

| Tarkistus | Läpäisysääntö | Tulos | Peruste |
|---|---|---|---|
| Rakentuu ja toimii | Ei kaatumista 5 minuutissa | **Läpi.** Kaatumisia ei kirjautunut yhdessäkään ajossa. Pisin yhtäjaksoinen ajo oli 10 minuuttia. | Mitattu (Androidin kaatumisloki) |
| Ruudunpäivitys | 30 tai parempi | **Läpi.** 60 ruutua sekunnissa käännettäessä ja askelloissa. Unityn oletus Androidilla on 30, joten sovellus pyytää näytön virkistystaajuutta. | Mitattu (sovelluksen näyttö) |
| Suunta | Suunnilleen sama kuin kompassisovelluksessa | **Läpi, suunnilleen.** Järveen päin katsottaessa lukema oli 20°, ja puhelimen oma kompassi näytti 15–20°. Myöhemmin ulkona omistaja totesi sovelluksen ja kompassisovelluksen olevan "suunnilleen samat". | Yksi mitattu pari, loput omistajan vaikutelma |
| Askelpainikkeet | Esineet kasvavat ja ohittuvat | **Läpi.** | Omistaja |
| Oikea GPS ulkona | Esineet liikkuvat kuten Flutterissa, ei rajuja hyppyjä | **Läpi, ei mitattu.** Omistaja käveli esineitä kohti, ja ne tulivat lähemmäs. GPS:n tarkkuus oli ulkona 4 m. 15–20 metrin kävelyä ei mitattu mittanauhalla. | Omistaja sekä sovelluksen tarkkuusnäyttö |
| Sovelluksen koko | Kirjataan | **16 330 792 tavua** (vain arm64). Samalle arkkitehtuurille käännetty Flutter-sovellus on **16 415 506 tavua**. Flutterin julkaisu-APK kolmella arkkitehtuurilla on 46 781 960 tavua. | Mitattu |
| Lämpö ja akku | Kirjataan 10 minuutin jälkeen | **10 minuuttia irrotettuna laturista, sisällä, näyttö päällä:** akku 42 % → 42 % (alle 1 %, koska taso on kokonaisina prosentteina), lämpötila 33,7 °C → 32,4 °C (laski). **3–4 minuuttia ulkona:** akku 21 % → 20 %, ei lämmin. | Mitattu; ulkoajo oli lyhyt ja kylmä (noin 5 °C) |
| Käännösaika | Kirjataan | Ensimmäinen käännös: useita minuutteja (ei ajastettu). Pienen skriptimuutoksen jälkeen: **46, 51 ja 55 sekuntia**. Vertailuksi koko Flutterin julkaisukäännös kesti 88 sekuntia. | Mitattu |
| Käynnistys | (lisä) | Sovelluksen ikkuna aukeaa noin 0,15 sekunnissa. Kohtaus ilmestyy hieman myöhemmin, eikä sitä ajastettu tarkasti. | Mitattu |
| Työmäärä | Muistiinpanot | Ks. luku 4. | |

## 3. Tietosuoja- ja tietoturvatarkistukset

| Sääntö | Tulos |
|---|---|
| Ei analytiikkaa, mainoksia tai seurantaa | Unity Analytics, Ads, Purchasing, Crash Reporting ja Engine Insights on kytketty pois päältä projektin asetuksissa. `unityanalytics`-moduuli on yhä projektissa, kuten omistaja hyväksyi. **Sen tyyppinimet ovat rakennetussa sovelluksessa** osana moottoria, mutta APK:n Java-osassa ei ole Unity Ads- tai Analytics-palvelujen koodia. |
| Luvat | Sovellus pyytää **vain tarkan ja likimääräisen sijainnin**. Siinä **ei ole internet-lupaa**, joten se ei voi lähettää mitään minnekään. Ei kameraa eikä taustasijaintia. |
| Sijainti vain kun auki | **Tehty.** Sijaintipalvelu pysähtyy, kun sovellus menee taustalle, ja käynnistyy uudelleen palatessa. Tarkistettu Androidin sijaintivedoksesta: kun sovellus on auki, sillä on aktiiviset GPS-, fused- ja verkkopyynnöt, ja Home-painikkeen jälkeen ei yhtään. (Ensimmäinen versio ei tehnyt tätä. Se huomattiin vaiheessa 7 ja korjattiin.) |
| Tarkat koordinaatit | Ensimmäinen GPS-lukema säilytetään muistissa siirtymän laskemiseksi, eikä missään muualla. Sitä ei koskaan tallenneta, kirjata, näytetä eikä lähetetä. Ainoa sijaintiin liittyvä arvo ruudulla on GPS:n tarkkuus metreinä. |
| Paketit | Vain Unityn sisäiset moduulit ja kaksi editoriliitäntää (Rider ja Visual Studio). Ei kolmannen osapuolen pakettia eikä ladattua resurssia. |
| Ei avaimia tai salaisuuksia | Ei yhtään projektissa. |
| Git | Unityn generoidut kansiot ja käännöstiedostot on ohitettu. |
| Lisenssi | Unityn ilmainen henkilökohtainen tilaus, demonstraatioon ja sitten yksittäisen henkilön harrasteprojektiin. **Ei kaupalliseen käyttöön**, joten majoitusliiketoiminta ei saa käyttää kokeilua tai sen tuloksia tämän lisenssin alla. Tarkista Unityn nykyiset ehdot ennen sellaista käyttöä. |
| Katselmointi | Sijainnin lukeminen on sijainnin käsittelyä, joten ihminen katselmoi haaran ennen yhdistämistä. |

## 4. Työmäärähuomiot: mikä oli vaikeaa tai yllättävää

- **Langaton vianetsintä katkeaa jatkuvasti.** Yhteys katkesi toistuvasti, ja joka kerta se piti kytkeä puhelimessa pois ja takaisin päälle. Tähän meni paljon enemmän aikaa kuin mihinkään Unity-ongelmaan. USB-kaapeli välttäisi sen päivittäisessä työssä.
- **Magenta kohtaus.** Sovelluksen ollessa käynnissä luotu muoto saa materiaalin, jonka sävyttimen käännös jättää pois, joten kaikki muuttui magentaksi puhelimessa mutta näytti hyvältä testeissä. Korjaus on kohtauksesta viitattu materiaaliresurssi.
- **Oletuksena 30 ruutua sekunnissa Androidilla.** Ensimmäinen sensoriversio näytti nykivältä siksi, ja koska kompassi laahaa gyroskoopin perässä. Näytön virkistystaajuuden pyytäminen ja kompassin sivuuttaminen nopeassa käännössä korjasi asian.
- **Suunta tarvitsee kaksi sensoria.** Gyroskooppi kääntää pehmeästi, mutta ei tiedä, missä pohjoinen on. Kompassi tietää pohjoisen, mutta on kohinainen ja hidas. Sovellus käyttää gyroskooppia käännökseen ja kompassia pohjoisen löytämiseen.
- **Komentoriviltä rakentaminen toimii hyvin.** Käännös komentoriviltä Unityn ollessa suljettuna teki käännösten toistamisesta ja mittaamisesta helppoa.
- **Yksinkertaisilla muodoilla pääsee pitkälle.** Kuutiot, sylinterit ja pallot riittivät tekemään ruudusta tunnistettavan. 45 astetta käännetty kuutio on katto.
- **Ruudun ohjaimet ovat pikaratkaisu.** Ne käyttävät Unityn yksinkertaisinta piirtojärjestelmää. Oikeassa sovelluksessa pitäisi käyttää kunnollista käyttöliittymää.

## 5. Mitä tämä ei kerro

- **GPS:n tarkkuus ja 15–20 metrin kävely** ovat omistajan arvioita, ei mitattuja.
- **Suuntatarkistuksessa** on yksi mitattu lukupari. Myöhempi ulkotarkistus arvioitiin silmämääräisesti.
- **Lämpö ja akku** mitattiin 10 minuuttia sisällä ja 3–4 minuuttia kylmässä. Ne kertovat vähän 30–60 minuutin kävelystä, jossa GPS on kovilla. Pidempi kävely on oikea testi.
- **Käytössä on magneettinen pohjoinen**, kuten Flutter-sovelluksessa. Paikallista deklinaatiota (muutama aste) ei korjata.
- **Vain yksi puhelin.** Muissa puhelimissa on muita sensoreita ja muita GPS-piirejä.
- **Oikea taide ja suuremmat kohtaukset** maksavat kokoa ja nopeutta enemmän kuin nämä yksinkertaiset muodot.
- **Käytettyjen kokeilusessioiden määrä** rajaan 4 nähden jää omistajan vahvistettavaksi. Vaiheet 0–7 tehtiin muutamassa pitkässä työrupeamassa.

## 6. Suositus

Edetään **vaiheeseen 2** (Unity-sovellus yhdistetään kohtaus-API:in) näillä ehdoilla:

1. Pidä Unity toistaiseksi **erillisenä sovelluksena**, kuten on päätetty. Upotusvalinta (vaihtoehto B) on myöhempi päätös.
2. Tee ennen vaiheen 2 loppua **yksi pidempi ulkokävely** (30–60 minuuttia) ja kirjaa akku ja lämpö.
3. Lisää **samat säännöt kuin Flutter-sovelluksessa** yhteen paikkaan: sijaintien pyöristys kolmeen desimaaliin ennen kuin mikään käyttää niitä, sekä 20 pyynnön raja.
4. Korvaa pikaratkaisuna tehdyt ruudun ohjaimet **kunnollisella käyttöliittymällä**.
5. Pidä luvun 3 tietosuojalinja: sijainti vain kun sovellus on auki, ei internet-lupaa ennen kuin vaihe 2 tarvitsee kohtaus-API:a, ja silloin lisää se tietoisesti ensimmäisenä verkkolupana, salaamaton HTTP vain kehitysversioissa.
6. Tarkista **lisenssit ja hinnat** uudelleen ennen mitään liiketoimintakäyttöä.
