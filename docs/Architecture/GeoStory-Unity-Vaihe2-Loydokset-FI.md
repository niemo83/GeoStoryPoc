# GeoStory: Unityn vaiheen 2 havainnot

**Tila:** vaihe 2 on tehty (vaiheet 0–7 [vaiheen 2 suunnitelmasta](GeoStory-Unity-Vaihe2-Suunnitelma-FI.md), 2.12.2026). Tämä muistio on raportti (vaihe 7). Omistaja päättää [Unity-suunnitelman](GeoStory-Unity-Suunnitelma-FI.md) vaiheesta 3. Sovelluksen rakentaminen ja ajaminen on [rakennusoppaassa](../Developer/GeoStory-Unity-Rakennusopas-FI.md).

## 1. Tulos lyhyesti

**Vaihe 2 menee läpi, kahdella rajoituksella.** Unity-sovellus pyytää nyt oikealta kohtaus-API:lta kohtauksen pelaajan pyöristetylle sijainnille, näyttää otsikon ja tekstin, lukee tekstin ääneen englanniksi ja suomeksi sekä piirtää sopivan miljöön yksinkertaisista muodoista. Se pyöri 60 ruudulla sekunnissa jokaisella asetuksella, ei lähettänyt koordinaatteja minnekään niin, että ne löytyisivät puhelimen lokista, ja julkaisuversio ilmoittaa vain sijainnin ja internetin. Mikään pysäytyssääntö ei lauennut.

Kaksi rajoitusta:

1. **Kävelyt jäivät suunniteltua lyhyemmiksi.** Suunnitelma vaati yhden 30–60 minuutin ulkokävelyn. Kävelyjä oli kaksi, noin 13 ja noin 5–7 minuuttia, ja ensimmäisellä tekoälyn avain oli vanhentunut, joten se näytti vain varakohtauksia. Akku- ja lämpölukemat ovat siksi ohuita (luku 2).
2. **Julkaisuversio ei tavoita taustapalvelua, tarkoituksella.** Se ei saa osoitetta, joten se ei tee verkkokutsuja. Missä taustapalvelu sijaitsee ja miten julkaisuversio sen löytää, on yhä päättämättä (luku 7).

Mitä rakennettiin (haara `unity-3d-phase2`, kansio `apps/mobile_ar`):

- **Yhteiset säännöt yhdessä testatussa paikassa.** Pyöristys kolmeen desimaaliin, siirtymälaskenta, 30 metrin raja, vuorokaudenajan nimi, `setting`-tunnisteen luku, kohtauksen tarkistukset, puhesäännöt, kuusi asettelua ja taustapalvelun osoitteen säännöt ovat tavallisia luokkia ilman Unity-koodia (`GeoStory.Core`). 174 Edit Mode -testiä kattaa ne, ja ne ajetaan komentoriviltä.
- **Kohtausasiakas.** `POST /scene` pyöristetyllä sijainnilla, kielellä ja vuorokaudenajalla. 30 sekunnin aikaraja. Jokainen virhe muuttuu kiinteäksi viestiksi. Verkkokoodi hyväksyy vain sijainnin, joka on kulkenut pyöristyksen läpi, joten tarkka koordinaatti ei voi päätyä sinne.
- **Tutki-toiminto ja käyttöliittymä.** "Explore here" -painike, jossa on latausnäkymä ja yksi pyyntö kerrallaan, sekä kortti, jossa otsikko ja teksti. Se piirretään Unityn sisäisellä UI Toolkitilla. Kehitysversio näyttää lisäksi lukeman, neljä askelpainiketta, Middle-painikkeen, "Use GPS" -painikkeen ja asetusvalitsimen.
- **Puhe.** Androidin oma tekstistä puheeksi -toiminto Unityn Java-sillan kautta, ilman pakettia, englanniksi (`en-US`) ja suomeksi (`fi-FI`) kuten Flutter-sovellus. Se pysähtyy uuteen Exploreen ja kun sovellus menee taustalle.
- **Kuusi asetusta.** Järvenrantakylä, kuusimetsä, kivisatama, tuulimyllyniitty, näkötorni-kukkula ja kylän tori sekä yksinkertainen näkymä tuntemattomalle tunnisteelle. Ne on rakennettu yksinkertaisista muodoista samoilla esineillä, määrillä, suunnilla ja etäisyyksillä kuin Flutterin ympärilläsi-näkymässä. Järjestys arvotaan pyöristetystä ruudusta Flutter-sovelluksen ruutusiemenellä. Satunnaisluvut eivät ole Dartin, joten ruutu ei ole järjestetty täsmälleen kuten Flutterissa.
- **Muistettu taustapalvelun osoite** kehitysversioissa, jotta kävely poissa tietokoneen luota selviää sovelluksen sulkemisesta.

## 2. Tarkistukset

Testipuhelin, Android, Unity 6000.6.11f1. "Omistaja" tarkoittaa projektin omistajan omaa havaintoa puhelimella.

| Tarkistus | Läpäisysääntö | Tulos | Peruste |
|---|---|---|---|
| Kohtaus oikeasta taustapalvelusta | Otsikko ja teksti 10 sekunnin sisällä, ei kaatumista | **Läpi.** Taustapalvelu vastasi tuoreella tekoälykohtauksella 2,8, 3,3 ja 4,2 sekunnissa ja välimuistista alle millisekunnissa. Sovellus näytti ja luki kohtauksen joka kerta. Se toimi myös mobiilidatalla Tailscalen kautta, Wi-Fi pois päältä. | Mitattu (taustapalvelun loki); mobiilidata omistajan vahvistama |
| Virheiden käsittely | Kiinteä viesti, ei tyhjää ruutua, ei kaatumista | **Läpi.** Taustapalvelun ollessa pysäytetty sovellus näyttää "Could not reach the story server" 30 sekunnin aikarajan jälkeen. Tekoälyn avaimen ollessa vanhentunut taustapalvelu tarjosi kiinteän varakohtauksen 26 kertaa peräkkäin, ja sovellus näytti sen. Nopeusrajan ylittänyt pyyntö (HTTP 429) näyttää "The story server had a problem". Ei kaatumisia yhdessäkään ajossa. | Mitattu (sovelluksen ja taustapalvelun lokit) ja nähty puhelimella |
| Puhe | Luetaan ääneen englanniksi ja suomeksi | **Läpi.** Sekä englanti että suomi kuultiin. Uusi Explore katkaisee vanhan puheen, ja sovelluksen vieminen Home-näkymään pysäyttää sen. Kuulostamista arvioitiin korvakuulolta. | Omistaja (ääni); mitattu (äänivirta alkaa ja päättyy) |
| Kuusi asetusta | Jokainen tunnistettava, vähintään 30 ruutua sekunnissa | **Läpi.** Kaikki kuusi ja yksinkertainen näkymä näyttivät 60 ruutua sekunnissa, myös niitty 70 kukkineen. Omistaja piti kaikkia toistaiseksi "ihan okeina". Ei verrattu rinta rinnan Flutteriin jäsennellysti, eikä jokaista suuntaa tarkistettu. | Mitattu (sovelluksen lukema); omistaja |
| Pyöristys | Testit menevät läpi, eikä lokissa ole koordinaatteja | **Läpi.** 174 Edit Mode -testiä menee läpi. Kahden kävelyn aikana puhelimen lokissa oli sovelluksen rivejä 13 474 ja 4 065, eikä yhdessäkään ollut sijaintia. Taustapalvelun lokissa on vain tapahtumat, lähteet ja ajat. | Mitattu |
| Luvat | Vain sijainti ja internet | **Läpi.** Julkaisu- ja kehitys-APK ilmoittavat `INTERNET`, `ACCESS_FINE_LOCATION` ja `ACCESS_COARSE_LOCATION` sekä Unityn oman sisäisen vastaanotinluvan. Ei salaamattoman liikenteen lippua eikä verkkoturvakonfiguraatiota. Androidin pakettiluettelossa näkyy lisäksi `ACCESS_LOCAL_NETWORK`, jota ei ole manifestissa ja jonka Android lisää itse (suunnitelman päätös 1). | Mitattu (`aapt`) |
| Salaamaton HTTP | Julkaisuversio kieltäytyy `http://`-osoitteista | **Läpi.** Julkaisuversio ei saa osoitetta lainkaan. Kun se käynnistettiin `http://`-osoitteella ja kehitysversion tallentamalla osoitteella, se näytti "Could not reach the story server", eikä taustapalvelun lokiin tullut riviä. Kieltosääntö on myös yksikkötestattu. | Mitattu puhelimella |
| Lämpö ja akku | 30–60 minuutin ulkoilun jälkeen | **Ei täyttynyt suunnitellusti.** Kävely 1: noin 13 minuuttia ulkona, akku 50 % → 45 % yhteensä 33 minuutissa. Kävely 2: noin 5–7 minuuttia, 45 % → 43 % 7 minuutissa. Omistaja sanoi, ettei puhelin tuntunut tavallista lämpimämmältä. Kotona jälkeenpäin luetut lämpötilat (25,6 °C ja 21,7 °C) eivät ole kävelyn lopun lukemia. | Mitattu (akku); omistaja (lämpö) |
| Sovelluksen koko ja käännösaika | Kirjataan, verrataan kokeiluun | **Julkaisu-APK 21 521 136 tavua**, kokeilun 16 330 792:ta vastaan, eli 5,2 Mt enemmän. Siitä noin 4,4 Mt tuli Unityn käyttöliittymäkirjastosta vaiheessa 3, ja kaikki muu yhteensä (kohtausasiakas, puhe, kuusi asetusta) lisäsi alle 1 Mt. Kehitys-APK on 39 179 021 tavua. Julkaisukäännös kesti **88 sekuntia** komennosta valmiiseen tiedostoon, Unityn käynnistys mukaan lukien. Kokeilun toistokäännökset kestivät 46–55 sekuntia ja koko Flutterin julkaisukäännös 88. | Mitattu |
| Työmäärä | Muistiinpanot | Ks. luku 5. | |

## 3. Tietosuoja- ja tietoturvatarkistukset

| Sääntö | Tulos |
|---|---|
| Pyöristys yhdessä paikassa | Tehty. `PositionRounding` on ainoa tapa tehdä `RoundedPosition`, eikä verkkokoodi hyväksy mitään muuta. Taustapalvelu pyöristää uudelleen. Testit kattavat pyöristyksen ja virheellisten arvojen hylkäämisen. |
| Tarkat koordinaatit | Sovellus ei enää pidä tarkkaa ensimmäistä sijaintia lainkaan. Päätöksestä 8 lähtien se laskee, missä seisot, elävästä lukemasta ja pyöristetyn ruudun keskikohdasta ja säilyttää vain tuon siirtymän, muistissa. Sitä ei koskaan tallenneta, kirjata, näytetä eikä lähetetä. Järjestyksen siemen tulee vain pyöristetystä ruudusta. |
| Lokit | Vain tapahtumien nimet, tilakoodit ja puheen kieli. Sovellus ei koskaan kirjaa pyyntöä, vastausta eikä tekstiä. Tarkistettu puhelimen lokista molempien kävelyjen jälkeen sekä taustapalvelun lokista. |
| Internet-lupa | Käytössä vain kohtaus-API:lle. Julkaisuversio ei tee kutsuja. Kehitysversio kutsuu vain sille annettua osoitetta. |
| Salaamaton HTTP | Vain kehitysversioissa, Unityn `DevelopmentOnly`-asetuksella ja toisella tarkistuksella sovelluksen omassa koodissa. |
| Avaimet ja salaisuudet | Ei yhtään sovelluksessa. Tekoälyn avain on vain taustapalvelussa, tiedostossa `services/scene_api/.env`, jonka Git ohittaa eikä seuraa. Se vanheni työn aikana ja vaihdettiin. Sitä ei koskaan tulostettu tai näytetty, ja taustapalvelu käynnistettiin tiedostosta sitä kopioimatta. |
| Tekoälyn tuloste on epäluotettavaa | Taustapalvelu validoi sen, ja sovellus tarkistaa pituudet uudelleen ja palaa yksinkertaiseen näkymään, jos `setting`-tunniste on tuntematon. Puhe ottaa vain englannin tai suomen ja kieltäytyy tyhjästä tai liian pitkästä tekstistä. |
| Sijainti vain kun auki | Säilytetty kokeilusta. Sijaintipalvelu pysähtyy, kun sovellus menee taustalle. |
| Kamera, taustasijainti | Ei kumpaakaan. |
| Paketit | Ei lisätty yhtään. Pakettilista on ennallaan kokeilusta. Puhe, käyttöliittymä ja kohtausasiakas käyttävät vain Unityyn sisäänrakennettua. |
| Kolmannen osapuolen työkalut | Omistaja asensi Tailscalen tietokoneelle ja puhelimeen, jotta puhelin tavoittaa taustapalvelun Wi-Fin ulkopuolella. Se ei ole osa sovellusta. Se ylläpitää yhteyttä omistajan kahden oman laitteen välillä, eikä mitään julkaista internetiin. Tarkista sen nykyiset ehdot ennen laajempaa käyttöä. |
| Lisenssi | Ennallaan kokeilusta: Unityn ilmainen henkilökohtainen tilaus, ei kaupalliseen käyttöön. |
| Katselmointi | Muutos lukee sijainnin ja lähettää pyöristetyn sijainnin palvelimelle. Se on sijainnin käsittelyä ja verkkokoodia, joten **ihmisen on katselmoitava se ennen haaran yhdistämistä.** Sitä ei ole yhdistetty. |

## 4. Tehdyt päätökset

Vaiheen 2 suunnitelman luvun 7 kaikki kohdat on nyt päätetty tai kirjattu: internet-lupa, puhe, käyttöliittymä, asetusvalitsin, haara ja ruudun keskikohta päätettiin työn aikana. **Päätös 4:** yksinkertaiset muodot kaikille kuudelle asetukselle, hyväksytty 2.12.2026. Omistaja miettii parempia ympäristömalleja työn edetessä. **Päätös 6:** 5 session raja on auki. Työrupeamien määrää ei seurattu, joten omistajan on kerrottava, ylittyikö raja. Jos ylittyi, tämä raportti on myös suunnitelman pyytämä pysäytyssääntöraportti.

## 5. Työmäärähuomiot: mikä oli vaikeaa tai yllättävää

- **Langaton vianetsintä katkesi taas,** paljon useammin kuin mikään Unityssä. Käännöksiä ja asennuksia toistettiin useita kertoja, koska puhelin oli pudonnut niiden välillä, ja ainakin yksi testi, julkaisuversion, ajettiin vanhaa kehitysversiota vastaan ja se piti heittää pois ja tehdä uudelleen. Sen jälkeen jokainen testi tarkistaa ensin, että oikea versio on asennettuna (kehitysversiolla on Androidin pakettiluettelossa `DEBUGGABLE`-lippu).
- **Unityn sisäiset verkot ovat kaksi kertaa liian suuria.** Pallo- ja sylinteritiedostot ovat kaksinkertaisia vanhoihin primitiiveihin verrattuna, joten kaikki tuli liian isoksi, ja taso osoitti pois päin, joten maa puuttui. Miljöö tekee nyt oman kuutionsa, pallonsa, sylinterinsä ja maansa tunnetuilla kooilla. Tämä poisti myös `SphereCollider`-virheen, jonka jokainen pallo kirjasi.
- **Sovellus lukee puhelimen kielen vain käynnistyessään.** Puhelimen kielen vaihtamisen jälkeen sovellus on käynnistettävä uudelleen, tai se puhuu vanhaa kieltä.
- **Vanhentunut tekoälyn avain näytti siltä, että "tarinoita on vain kaksi".** Taustapalvelu vastasi `ai_http_401` 26 kertaa ja tarjosi kiinteän varakohtauksensa. Sovellus käsitteli sen turvallisesti, joten mikään ei näyttänyt rikkinäiseltä, ja juuri siksi taustapalvelun loki oli oikea paikka katsoa. Asetus vaihtelee sijainnin mukaan, ei tekoälyn, joten miljöö vaihtui vaikka teksti ei.
- **Taustapalvelu ei lue `.env`-tiedostoa itse.** Se käyttää vain ympäristöä. `node --env-file=.env src/server.js` käynnistää sen tiedostosta tulostamatta avainta. Nykyisen Android-POC-oppaan sanamuoto antaa ymmärtää, että tiedosto luetaan automaattisesti, mikä ei pidä paikkaansa.
- **Wi-Fin ulkopuolella kävely tarvitsi yksityisen yhteyden.** Tailscale antoi tietokoneelle yksityisen osoitteen, jonka puhelin tavoitti mobiilidatalla, ilman että reitittimestä avattiin yhtään porttia. Kehitysversio muistaa nyt osoitteen, joten sovelluksen sulkeminen ei hävitä sitä.
- **Explore-painikkeen nopea painelu osuu taustapalvelun nopeusrajaan** (4 minuutissa kävelyillä, oletuksena 10). Viesti siitä on oikea mutta ei ystävällinen.
- **Tekoäly toistaa itseään.** Se antoi "Lanterns on the Lake" -otsikon uudelleen eri ruuduille. Se on taustapalvelun kehotteen vaihtelun kysymys, tämän vaiheen ulkopuolella.
- **Yhteiset säännöt ja testit kannattivat.** Logiikan siirtäminen kohtausskripteistä ensin teki myöhemmistä vaiheista pieniä ja turvallisia. Testien määrä kasvoi 119, 135, 168, 174, ja testit löysivät useita virheitä ennen puhelinta.

## 6. Mitä tämä ei kerro

- **Oikea 30–60 minuutin kävely.** Lämpö ja akku tunnetaan vain lyhyiltä kävelyiltä, ja lämpölukema perustuu omistajan tuntumaan. Pidempi kävely, jossa GPS on kovilla, on yhä oikea testi.
- **Oikeat tekoälytarinat pitkällä kävelyllä.** Kävelyllä 2 oli oikea tekoäly, mutta se oli lyhyt, ja kymmenen sen neljästätoista kohtauksesta tuli välimuistista.
- **Suomea kokeiltiin yhdellä kohtauksella.** Suomalainen ääni ja teksti toimivat kerran. Sitä ei kokeiltu usealla ruudulla tai asetuksella.
- **Miljöö kaikista suunnista.** Jokainen asetus nähtiin niistä suunnista, joihin puhelin sattui osoittamaan, ja sitten omistajan toimesta. Majakkaa, näkötornia ja kellotornia ei tarkasteltu läheltä.
- **Samankaltaisuus Flutter-sovelluksen kanssa** etäisyyksissä ja koissa arvioitiin silmämääräisesti, ei mitattu. Ruudun järjestys ei ole sama kuin Flutterissa, koska satunnaisluvut eroavat.
- **Kävelytila.** Uuteen ruutuun astuminen ilman Explore-painikkeen painamista pitää vanhan miljöön, ja näkymä hyppää, koska sen keskikohta siirtyy uuteen ruutuun. Tämä on odotettua vaiheeseen 3 asti.
- **Palvelimella oleva taustapalvelu ja HTTPS.** Mikään tässä ei testaa julkaisuversiota, joka puhuu verkossa olevan taustapalvelun kanssa.
- **Yksi selittämätön virhe.** Yhden asennuksen jälkeinen ensimmäinen käynnistys näytti kahdesti "Could not reach the story server" ilman lokiriviä. Se ei toistunut myöhemmissä ajoissa, eikä syytä tiedetä.
- **Vain yksi puhelin,** ja yksi Android-versio.
- **Sessioiden määrä** 5:n rajaan nähden (päätös 6).

## 7. Suositus

Edetään **vaiheeseen 3** (kävelytila: uusi kohtaus uuteen ruutuun astuttaessa, 20 pyynnön raja ajoa kohti ja käytyjen ruutujen muisti) näillä ehdoilla:

1. **Tee pitkä kävely** (30–60 minuuttia) varhain vaiheessa 3, tekoäly toiminnassa, ja kirjaa akku ja lämpö. Kävelytila näyttää myös, miten se käyttäytyy, kun kohtaukset tulevat itsestään.
2. **Päätä, missä taustapalvelu sijaitsee,** ennen kuin mikään julkaisuversio on tarkoitus yhdistää siihen: palvelinympäristö ja alue, HTTPS ja miten julkaisuversio saa osoitteensa. AGENTS.md:n kohta 10 tekee tästä omistajan päätöksen.
3. **Pyydä ihmistä katselmoimaan** sijainti- ja verkkokoodi ennen haaran yhdistämistä. Kokeilu- ja vaihe 2 -haarojen yhdistäminen on erillinen päätös.
4. **Tee nopeusrajan viestistä ystävällisempi,** ja päätä, pitäisikö kävelytilan oman 20 pyynnön rajan korvata se, mitä taustapalvelun raja nyt tekee.
5. **Pyydä taustapalvelun omistajaa katsomaan kehotteen vaihtelua,** koska tekoäly toistaa otsikoita, ja sitä, pitäisikö varakohtauksen vaihdella hieman asetuksen mukaan.
6. **Pidä kehitysohjaimet vain kehitysversioissa** ja julkaisuversio vapaana kaikista taustapalvelun osoitteista.
7. **Mieti parempia ympäristömalleja** omistajan tahdissa [maailman generoinnin arvion](GeoStory-Unity-World-Generation-Review-FI.md) pohjalta, ja tarkista lisenssit ja hinnat uudelleen ennen mitään liiketoimintakäyttöä.
