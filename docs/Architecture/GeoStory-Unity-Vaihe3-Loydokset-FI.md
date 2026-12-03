# GeoStory: Unityn vaiheen 3 havainnot (kävelytila)

**Tila:** lopullinen raportti (vaihe 7), 3.12.2026. Vaiheet 0–4 ja 6 on tehty. Vaihe 5 (mittaus) on tehty sisätilojen osalta. 30–60 minuutin ulkokävelyn omistaja lykkäsi, joten sen rivit ovat "ei vielä mitattu". Omistaja päättää vaiheesta 4 tämän aukon valossa (luku 6). Suunnitelma on [vaiheen 3 suunnitelmassa](GeoStory-Unity-Vaihe3-Suunnitelma-FI.md). Pysyvä kuvaus siitä, mitä sovellus lähettää, tallentaa ja kirjaa lokiin, on [Unity-sovelluksen tietosuojatarkistuksessa](../privacy/GeoStory-Unity-Tietosuojatarkistus-FI.md).

## 1. Tulos lyhyesti

**Vaiheen 3 sisätarkistukset menevät läpi, eikä yhtään pysäytyssääntöä ole laukaistu. Ulkotarkistuksia ei ole mitattu, joten vaihe 3 ei ole hyväksytty kokonaisuudessaan.** Unity-sovellus pyytää kohtauksen itse, kun kävelytilassa astut uuteen ruutuun, samalla 20 automaattisen pyynnön rajalla ajoa kohden ja samalla käytyjen ruutujen muistilla kuin Flutter-sovellus. Uudelleenkäynti ei tee pyyntöä. Kaikissa tehdyissä tarkistuksissa puhelin ja taustapalvelu olivat samaa mieltä pyyntöjen määrästä, eikä yhdessäkään lokissa näkynyt koordinaattia.

**Yhä auki:** 30–60 minuutin ulkokävely (akku, lämpö, oikean GPS:n käytös, ulkona esiintyvät heikon GPS:n vaihtelut ja ruudunpäivitys), sen jälkeinen lokien läpikäynti, molemmat omistajan lykkäämiä, ja päätös heikosta GPS:stä (luku 4). Omistajan oma sijainti- ja verkkokoodin katselmointi on tehty, eikä se löytänyt mitään hälyttävää.

Mitä rakennettiin (haara `unity-3d-phase3`, kansio `apps/mobile_ar`):

- **Kävelysäännöt `GeoStory.Core`-kirjastossa** (commit 6b493df): ruudun tunniste pyöristetystä sijainnista, käytyjen ruutujen muisti, 20 pyynnön raja ja sääntö, että epäonnistunut ruutu yritetään uudelleen. Testattu, ja arvot on tarkistettu Flutterin säännöllä.
- **Kävelysilmukka ja muistetut kohtaukset** (a67204b): uusi ruutu saa yhden automaattisen pyynnön, käyty ruutu näyttää muistetun kohtauksensa ilman pyyntöä, vain yksi pyyntö kerrallaan, eikä GPS-siirtymää enää rajata 30 metriin.
- **Kävelykytkin ja viestit** (26aed9f): näkyy myös julkaisuversiossa. Viestit rajasta, sijainnin katoamisesta, evätystä luvasta, taustapysäytyksestä (näytetään paluussa) ja epäonnistuneesta pyynnöstä.
- **Vain kehitysversiossa oleva ylitysohjain** (8de74fb): "Move 150 m north" ja "Real position", jotta kävelytila voidaan testata sisällä. Se ei tee mitään julkaisuversiossa.
- **Edit Mode -testit:** 238 menee läpi komentoriviltä (vaiheen 2 lopussa 174).

## 2. Tarkistukset

Testipuhelin, Android, Unity 6000.6.11f1, kehitysversio Tailscalen tai kotiverkon yli. "Omistaja" tarkoittaa projektin omistajan omaa havaintoa.

| Tarkistus | Läpäisysääntö | Tulos | Peruste |
|---|---|---|---|
| Kävely uuteen ruutuun | Yksi pyyntö, yksi uusi kohtaus, luetaan ääneen, miljöö vaihtuu | **Läpi.** 3 uutta ruutua antoi 3 `walk_new_square`-riviä, 3 pyyntöä tilakoodilla 200 ja 3 taustapalvelun `scene_served`-riviä (tekoäly, 3,0–3,6 sekuntia). Lisäksi 3 ylitysohjaimen painallusta 8–10 sekunnin välein antoi 3 pyyntöä. | Mitattu (sovelluksen ja taustapalvelun lokit) |
| Paluu käytyyn ruutuun | Ei pyyntöä, vanha kohtaus palaa | **Läpi.** 3 uudelleenkäyntiä ei tehnyt pyyntöä ja toisti kohtauksen heti. Laskuri pysyi paikallaan. Muisti säilyy kävelytilan sammutuksen ja päällekytkennän yli, ja laskenta alkaa alusta. | Mitattu |
| Raja | 20 uuden ruudun jälkeen viesti, ei pyyntöä. Pois ja päälle aloittaa laskennan alusta | **Läpi.** 20 automaattista pyyntöä, sitten `walk_limit_reached` kerran ja ei pyyntöä 21. ruudulle. Pois ja päälle aloitti laskennan alusta arvoista 1 ja 2. Omistaja vahvisti viestin tekstin. Testi ajettiin taustapalvelua vasten ilman tekoälyn avainta (varakohtauksia, ei kustannusta). | Mitattu; omistaja (teksti) |
| Yksi pyyntö kerrallaan | Kaksi pyyntöä ei ole käynnissä yhtä aikaa | **Läpi.** 3 nopeaa painallusta 0,36 sekunnin sisällä antoi 2 pyyntöä: ensimmäisen ja sitten vain viimeisimmän. Keskimmäistä ruutua ei koskaan pyydetty. | Mitattu |
| Tausta | Kävelytila pysähtyy, viesti selittää sen paluussa | **Läpi.** `walk_stopped reason=background`, ja Flutterin sanamuoto näkyy paluussa. | Mitattu; nähty puhelimella |
| Sijainti katoaa tai lupa evätty | Ystävällinen viesti, ei kaatumista | **Läpi, kun GPS on pois napautuksen hetkellä ja kun lupa on evätty** (omistaja vahvisti). **Aukko:** GPS:n sammuminen kesken kävelyn ei tullut testattua tarkoitetulla tavalla, koska pika-asetusten vetäminen alas pysäyttää sovelluksen, jolloin pysäytys oli taustapysäytys. | Omistaja; aukko todettu |
| Taustapalvelu pysäytetty | Ystävällinen viesti, seuraava sijaintipäivitys yrittää uudelleen | **Läpi, mutta viesti tulee hitaasti.** Kortti näyttää "Could not reach the story server..." 30 sekunnin aikarajan jälkeen. Laskuri pysyy nollassa, ja uusinta tapahtuu seuraavalla sijaintipäivityksellä 10 sekunnin odotuksen jälkeen, kun taustapalvelu on taas käytössä. | Mitattu; nähty puhelimella |
| Ruudunpäivitys | 30 tai enemmän kävellessä miljöön kanssa | **Läpi sisällä:** 60 ruutua sekunnissa kävelytilassa miljöön kanssa, puhe soi, ruutujen ylityksen jälkeen. **Ulkona: ei vielä mitattu.** | Mitattu |
| GPS-siirtymä yli 30 m | Vanha raja on poissa GPS:n osalta | **Läpi.** Lukema näytti 35 m keskikohdasta pohjoiseen. | Mitattu |
| Julkaisuversio | Kävelytilan voi kytkeä päälle ja se näyttää ystävällisen viestin, taustapalvelun lokiin ei tule riviä | **Läpi.** Kytkin on, kehitysrivi puuttuu, kytkin näyttää "This build has no story server...", eikä taustapalvelun lokiin tullut riviä. | Mitattu; kuvakaappaus |
| 30–60 minuutin ulkokävely | Akun lasku, lämpö, pyyntöjen määrä ja ajoitus kirjataan | **Ei vielä mitattu.** Omistaja oli sairaana. Vertailuksi: vaiheessa 2 mitattiin 5 % 33 minuutissa ja 2 % 7 minuutissa. | |
| Pyyntöjen määrät | Puhelin ja taustapalvelu täsmäävät | **Läpi tähän asti.** Rajatestissä 22 pyyntöä puhelimella ja 22 taustapalvelussa. Ei 429-vastauksia, ei virheitä. | Mitattu |
| Sovelluksen koko | Kirjataan | Julkaisu-APK 21 539 732 tavua (vaiheen 2 lopussa 21 521 136). Kehitys-APK 39 179 021 tavua. | Mitattu |

## 3. Tietosuojatarkistus (vaihe 6)

Tehty 3.12.2026 lukemalla uusi koodi, tarkistamalla rakennetut sovellukset, käymällä lokit läpi ja katsomalla yhtä pyyntöä verkossa. Pysyvä kuvaus on [tietosuojatarkistuksessa](../privacy/GeoStory-Unity-Tietosuojatarkistus-FI.md). **Tulos: mitään ei tarvitse muuttaa.** Omistaja on lisäksi katselmoinut sijainti- ja verkkokoodin itse, kuten suunnitelma (luku 6) vaatii, 3.12.2026, eikä löytänyt mitään hälyttävää. Yksityiskohtia ei kirjattu. Omistaja lisää mahdolliset havainnot tähän muistioon.

| Tarkistus | Tulos |
|---|---|
| Puhelimen loki | **Läpi.** Jokainen skriptien lokikutsu kirjaa tapahtuman nimen, tilakoodin tai kielikoodin. Tämän päivän lokeissa (316 ja 235 riviä) ja aiemmissa (1 645 ja 1 507 riviä) ei ole koordinaattia eikä ruudun tunnistetta. |
| Taustapalvelun loki | **Läpi.** Lokirivit sisältävät vain tapahtuman, tason, tilan, lähteen, keston, portin ja syyn. Tallennetuissa 41 rivissä ei ole koordinaattia. Taustapalvelu on muuttumaton vaiheesta 2. |
| Luvat | **Läpi, ei uusia.** Julkaisu- ja kehitys-APK ilmoittavat `INTERNET`, tarkan sijainnin ja likimääräisen sijainnin sekä Unityn sisäisen vastaanotinluvan. Ei salaamattoman liikenteen lippua eikä verkkoturvakonfiguraatiota. Android lisää `ACCESS_LOCAL_NETWORK`-luvan itse. |
| Analytiikka ja paketit | **Läpi.** Pakettiluettelo sekä Unityn analytiikan, mainosten, ostojen, kaatumisraportoinnin ja insights-palvelun asetukset ovat samat kuin vaiheen 2 yhdistämisessä. |
| Mitä puhelimesta lähtee | **Läpi.** Yksi pyyntö on 63 tavua: leveys- ja pituusaste 3 desimaalilla, kieli ja vuorokaudenaika. Otsikot ovat Unityn tavallisia (isäntä, käyttäjäagentti Unityn ja libcurlin versioineen, accept, accept-encoding, sisällön tyyppi ja pituus sekä Unityn versio). Sekä Explore että kävelyn aloitus lähetti tämän eikä mitään muuta. |
| Koodikatselmointi (agentti) | **Läpi.** Sijainti poistuu sijaintiluokasta vain pyöristettynä. Kävelytila pysähtyy keskeytyksessä. Julkaisuversio kieltäytyy kävelytilasta ennen mitään pyyntöä. Kehitysohjaimet eivät tee mitään julkaisuversiossa. Käydyt ruudut ja sijainnit pidetään vain muistissa. Tämä ei korvaa omistajan omaa katselmointia, joka on kirjattu yllä. |

Havaitut asiat:

1. **Kehitysversion moottori kirjaa laitteen tietoja käynnistyessään.** Se kirjoittaa puhelimen verkko-osoitteet ja mallin sekä ilmoittaa itsestään paikallisverkossa (Unityn player connection). Näin käy vain kehitysversioissa. **Tarkistettu julkaisuversiossa 3.12.: julkaisuversio ei tee näin.** Sen koko prosessin lokissa (339 riviä, joista 28 Unityn) ei ole verkko-osoitetta, player connection -riviä eikä koordinaattia. Se kirjoittaa yhä yhden moottorin rivin, jossa on puhelimen malli ja Androidin versio, ja kehitysversio kirjoittaa saman. Mallin nimi on yhteinen kaikille samanlaisille puhelimille eikä ole laitetunniste, mutta AGENTS.md:n säännön 2 tulkinta kuuluu omistajalle, joten omistaja päättää, onko sekin sopiva. Omistaja hyväksyi sen toistaiseksi 3.12.2026, ja sen voi korjata myöhemmin.
2. **Pyyntö, joka on käynnissä sovelluksen keskeytyessä, valmistuu silti ja lukee kohtauksensa ääneen** (havaittu lukemalla, ei testattu). Se ei lähetä mitään uutta, koska kävelytila on jo pysähtynyt.
3. **"Likimääräisen" valinta Androidin sijaintivalintaikkunassa näyttää todennäköisesti "lupa evätty"** (ei testattu). Sovellus pyytää vain tarkkaa sijaintia.

## 4. Havainnot ja vaihtoehdot

1. **Heikko GPS ruudun reunalla tekee turhia ruutuja.** Sisällä 20–30 metrin tarkkuus aiheutti kolme ongelmaa: kaksi pyyntöä kävelyn alussa kylmän ensimmäisen paikannuksen jälkeen (kahdesti), käytyjen kohtausten toistuminen, kun lukemat vaihtelivat kahden ruudun välillä, ja yksi pyyntö kului etuajassa, jolloin raja tuli yhtä painallusta liian aikaisin. Flutter-sovelluksessakaan ei ole tarkkuussuodatinta. Vaihtoehdot, tuotepäätös omistajalle: sivuuta asetettua huonommat lukemat tai pidätä uutta ruutua hetki ennen kuin se lasketaan. Mittaa ulkona, missä tarkkuus on noin 4 m, ennen kuin ehdotat jompaakumpaa.
2. **Pysäytetty taustapalvelu tai puuttuva Tailscale näyttää "Finding your story..." koko 30 sekunnin ajan** ennen virheviestiä. Tämä on olemassa oleva Explore-aikaraja. Muutettu 3.12.2026: 8 sekunnin jälkeen kortti kertoo nyt palvelimen vastaavan hitaasti. Puhelin, jolla ei ole yhteyttä lainkaan, epäonnistuu jo murto-osassa sekuntia viestillä "Could not reach" (nähty puhelimen lokissa). Yhteyden puuttumisen tarkistus kokeiltiin ja poistettiin: se ei laukeanut puhelintestissä, mahdollisesti VPN:n takia, ja se tarvitsi ylimääräisen luvan. 30 sekunnin raja itse on ennallaan. Se voisi olla 20 sekuntia, koska taustapalvelu luovuttaa tekoälyn kanssa 15 sekunnin jälkeen, mutta se on omistajan päätettävä. Ei vielä tarkistettu puhelimella.
3. **429-nopeusrajaviesti on yleinen "story server had a problem".** Muutettu 3.12.2026: se kertoo nyt, että palvelin on kiireinen ja että kannattaa odottaa minuutti. Ei vielä tarkistettu puhelimella.
4. **Tailscale oli katkennut puhelimesta huomaamatta 3.12.** Tarkista se ennen kävelyä.
5. **Kävelytilan aloitus ilman GPS:ää kirjaa `walk_started` ja heti perään `walk_stopped reason=location` yhden ruudunpäivityksen sisällä.** Kosmeettinen.
6. **Explore here julkaisuversiossa sanoo "Could not reach the story server. Check your connection",** mikä johtaa harhaan versiossa, jolla ei ole palvelinta. Huomattu, ei muutettu.

## 5. Lykätyt ja avoimet asiat

- 30–60 minuutin ulkokävely (omistaja lykkäsi sitä 3.12.2026): akku, lämpö, automaattiset pyynnöt ja niiden ajoitus, heikon GPS:n vaihtelut ulkona, saavutetaanko 20 pyynnön raja, ruudunpäivitys ulkona.
- Kävelyn jälkeinen lokien läpikäynti puhelimella ja taustapalvelussa.
## 6. Päätökset ja avoimet asiat

**Omistajan päättämää (3.12.2026)**
1. Ulkokävely ja sen tulokset kirjataan myöhemmin, kun kävely on tehty.
2. Heikko GPS ruudun reunalla käsitellään kävelyn jälkeen ulkomittausten perusteella.
3. Ystävällisemmät viestit tehdään, ja jokainen virheviesti näytetään heti, kun virhe havaitaan, eikä 30 sekunnin odotuksen jälkeen. Myös 429-nopeusrajaviesti on mukana. Tämä on koodimuutos, joka tehdään vasta omistajan hyväksynnän jälkeen.
4. Moottorin malli- ja Android-version rivi julkaisuversion lokissa hyväksytään toistaiseksi. Sen voi korjata myöhemmin.

**Avoimet**
5. Julkaisuversion isäntäpalvelin. Julkaisuversio voi nyt ottaa `https://`-osoitteen rakennusvaiheessa (lisätty 3.12.2026, ks. [tietosuojatarkistus](../privacy/GeoStory-Unity-Tietosuojatarkistus-FI.md), avoin kohta 5). Mihin palvelimeen se osoittaa, on yhä päättämättä. Ehdotus: Azure Container Apps Sweden Centralissa, HTTPS-yhteydellä. Vaihtoehdot ovat omat tilat ja hybridi, joita verrataan [julkaisupalvelimen vaihtoehdoissa](../release/GeoStory-Release-Palvelinvaihtoehdot-FI.md). Tekoälyn palveluntarjoaja on erillinen päätös.
6. Mahdollinen myöhemmin: yhteyden puuttumisen tarkistus. Tarkistus "puhelimella ei ole yhteyttä" voisi antaa täsmällisemmän viestin kuin "Could not reach the story server". Ensimmäisessä kokeilussa käytettiin Androidin yhteystilaa Unityn kautta. Se ei laukennut puhelintestissä (mahdollisesti Tailscale-VPN:n takia), ja se sai Unityn lisäämään `ACCESS_NETWORK_STATE`-luvan, joten se poistettiin. Jos sitä halutaan myöhemmin: päätä ensin lupa (omistajan päätös), kokeile sitten uudelleen puhelimella VPN:n kanssa ja ilman sitä, ja harkitse signaaliksi heti epäonnistuvaa pyyntöä. Ei suunnitteilla nyt.

Ennen vaihetta 4 tarvitaan kameran tietosuojatarkistus (Unity-suunnitelma, luku 6), ja sovelluksen tietosuojatarkistus on tehtävä uudelleen.
