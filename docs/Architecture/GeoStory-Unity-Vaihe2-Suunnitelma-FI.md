# GeoStory: Unityn vaiheen 2 suunnitelma (kohtaus-API)

**Tila:** vaihe 2 on tehty, ja se menee läpi kahdella rajoituksella. Ks. [havainnot](GeoStory-Unity-Vaihe2-Loydokset-FI.md) ja [rakennusopas](../Developer/GeoStory-Unity-Rakennusopas-FI.md). Luvun 7 päätökset 1–5, 7 ja 8 on tehty. Päätös 6, sessioraja, on auki omistajalle. Alla oleva suunnitelma on säilytetty sellaisena kuin se kirjoitettiin 2.12.2026.

Tämä on [Unity-suunnitelman](GeoStory-Unity-Suunnitelma-FI.md) vaiheen 2 yksityiskohtainen suunnitelma. Se jatkaa [kokeilusta](GeoStory-Unity-Spike-Loydokset-FI.md), joka meni läpi.

> **Kysymys:** voiko Unity-sovellus hakea kohtauksen oikeasta kohtaus-API:sta pelaajan pyöristetylle sijainnille, näyttää ja lukea sen ääneen sekä piirtää sopivan miljöön yksinkertaisista muodoista, samoilla tietosuojasäännöillä kuin Flutter-sovellus?

---

## 1. Lähtötilanne

**Mitä kokeilu antoi.** Unity-sovellus kansiossa `apps/mobile_ar`, joka näyttää järvenrantaruudun, kääntyy puhelimen sensoreilla, liikkuu askelpainikkeilla ja oikealla GPS:llä ja pyörii 60 ruudulla sekunnissa. Sillä ei ole verkkoyhteyttä eikä internet-lupaa.

**Mitä taustapalvelu jo tarjoaa** (se ei muutu tässä vaiheessa):
- `POST /scene`, jossa `lat`, `lon`, `lang` (`en` tai `fi`) ja `timeOfDay` (`morning`, `afternoon`, `evening` tai `night`). Taustapalvelu pyöristää sijainnin kolmeen desimaaliin uudelleen.
- Vastaus, jossa `title`, `text`, `mood` ja `setting`. `setting` on yksi arvoista `lakeside_village`, `pine_forest`, `stone_harbour`, `windmill_meadow`, `lookout_hill` tai `village_square`.
- Kiinteä varakohtaus, kun tekoäly epäonnistuu, nopeusraja (oletuksena 10 pyyntöä minuutissa osoitetta kohden) ja 1 kt:n pyyntöraja.

**Mitä Flutter-sovellus jo tekee.** "Explore here" -painike, kertaluonteinen kohtaus nykyiseen paikkaan, puhe puhelimen tekstistä puheeksi -toiminnolla ja miljöö jokaiselle asetukselle. Unityn pitää vastata sitä, jotta sovelluksia voi verrata.

## 2. Rajaus

| Vaiheessa 2 | Ei vaiheessa 2 |
|---|---|
| "Explore here" -painike: pyöristä sijainti, kutsu kohtaus-API:a, näytä otsikko ja teksti | Kävelytila: uusi kohtaus uuteen ruutuun astuttaessa, 20 pyynnön raja ja käytyjen ruutujen muisti (vaihe 3) |
| Tekstin lukeminen ääneen englanniksi ja suomeksi | AR ja kamera (vaihe 4) |
| Miljöö kaikille kuudelle asetukselle yksinkertaisista muodoista, sijoiteltuna kuten Flutterin ympärilläsi-näkymässä | Oikea taide, karttadata ja generoidut mallit (ks. [arvio](GeoStory-Unity-World-Generation-Review-FI.md)) |
| Yksi yhteinen paikka säännöille (pyöristys, rajat) testeineen | iOS |
| Kunnollinen käyttöliittymä kokeilun pikaohjainten tilalle | Upotuspäätös (vaihe 5) |
| Opas Unity-sovelluksen rakentamiseen ja ajamiseen suomeksi ja englanniksi | Taustapalvelun muutokset |

## 3. Hyväksynnät ja tarkistukset ennen aloitusta

1. **Internet-lupa.** Kokeilussa sitä ei ollut. Sen lisääminen on tietosuojan kannalta merkityksellinen muutos, joten se vaati ensin omistajan hyväksynnän (AGENTS.md kohta 10). Päätetty: hyväksytty, ks. luku 7. Sitä käytetään vain kohtaus-API:lle.
2. **Salaamaton HTTP.** Vain kehitysversioissa, paikallisverkon tietokoneelle, kuten Flutter-sovelluksessa. Julkaisuversion on kieltäydyttävä salaamattomasta HTTP:stä. Unityssa on tähän pelaajan asetus, joka varmistetaan vaiheessa 2.
3. **Puhe.** Androidin oma tekstistä puheeksi -toiminto Unityn Java-sillan kautta. Tämä ei lisää pakettia. Flutter-sovellus käyttää samaa Android-toimintoa paketin kautta.
4. **Uusia riippuvuuksia ei ole suunniteltu.** Verkkopyyntömoduuli, Java-silta ja Unity Test Framework ovat jo projektissa. Jos jokin muu osoittautuu tarpeelliseksi, se nimetään ja hyväksytetään ensin.
5. **Haara.** Päätetty: `unity-3d-phase2`, ks. luku 7.

## 4. Vaiheet

Koot ovat likimääräisiä. Yksi sessio tarkoittaa yhtä työrupeamaa. Ehdotettu raja on 5 sessiota (luku 6).

| Vaihe | Mitä | Valmis, kun | Koko |
|---|---|---|---|
| **0. Päätä** | Omistaja vastaa lukuun 7 | Vastaukset on kirjattu | Lyhyt |
| **1. Yhteinen logiikka ja testit** | Siirrä puhdas logiikka pois kohtausskripteistä tavallisiin luokkiin: pyöristys kolmeen desimaaliin, 30 metrin raja, siirtymälaskenta, vuorokaudenajan nimi ja `setting`-tunnisteen luku. Lisää Edit Mode -testit Unity Test Frameworkilla, ajettavina komentoriviltä | Testit menevät läpi komentoriviltä | 1 sessio |
| **2. Kohtausasiakas** | Kutsu `POST /scene` Unityn verkkopyynnöillä. Lue ja tarkista vastaus. Käsittele jokainen virhe kiinteällä paikallisella viestillä. Testaa valevastauksilla | Oikeaa taustapalvelua vasten sovellus saa kohtauksen. Taustapalvelun ollessa pysäytetty se näyttää varakohtauksen, ei koskaan tyhjää ruutua | 1 sessio |
| **3. Tutki-toiminto ja käyttöliittymä** | "Explore here" -painike, jossa latausnäkymä, yksi pyyntö kerrallaan sekä otsikko ja teksti ruudulla. Korvaa pikaohjaimet Unityn sisäisellä käyttöliittymällä | Toiminto toimii puhelimessa askelpainikkeilla ja GPS:llä | 1 sessio |
| **4. Puhe** | Lue teksti ääneen Androidin tekstistä puheeksi -toiminnolla, kielillä `en` ja `fi`. Pysäytä, kun sovellus menee taustalle | Teksti luetaan ääneen molemmilla kielillä | Lyhyt |
| **5. Kuusi asetusta** | Rakenna jokaisen asetuksen esinejoukko yksinkertaisista muodoista samoilla suunnilla ja etäisyyksillä kuin Flutter-näkymässä. Vaihda `setting`-tunnisteen mukaan. Vain kehitysversiossa oleva valitsin näyttää kunkin asetuksen ilman kävelyä | Kaikki kuusi asetusta näyttävät oikealta Flutter-sovelluksen rinnalla | 1 sessio |
| **6. Mittaa ja tarkista tietosuoja** | Täytä luvun 5 taulukko puhelimella, mukaan lukien yksi pidempi ulkokävely | Jokaisella rivillä on luku tai kyllä/ei | Lyhyt |
| **7. Raportti ja opas** | Kirjoita havaintomuistio ja rakennusopas suomeksi ja englanniksi ja päivitä Unity-suunnitelma | Voit päättää vaiheesta 3 | Lyhyt |

## 5. Miten tiedämme, onnistuiko

| Tarkistus | Läpäisy | Mitä se kertoo |
|---|---|---|
| Kohtaus oikeasta taustapalvelusta | Otsikko ja teksti ilmestyvät puhelimeen 10 sekunnin sisällä, ei kaatumista | Unity-sovellus toimii kohtaus-API:n asiakkaana |
| Virheiden käsittely | Taustapalvelun ollessa pysäytetty näkyy kiinteä viesti. Ei tyhjää ruutua, ei kaatumista | Virheet ovat turvallisia |
| Puhe | Teksti luetaan ääneen englanniksi ja suomeksi | Puheen reitti toimii ilman pakettia |
| Kuusi asetusta | Jokainen on tunnistettavissa, vähintään 30 ruudulla sekunnissa | Miljöö siirtyy mukana |
| Pyöristys | Edit Mode -testit menevät läpi. Koko ajon aikana Androidin lokissa ei ole koordinaatteja | Sääntö on yhdessä paikassa ja se pitää |
| Luvat | Rakennettu sovellus ilmoittaa vain sijainnin ja internetin | Ei hiljaisia lisiä |
| Salaamaton HTTP | Julkaisuversio kieltäytyy `http://`-osoitteista | Kehityksen oikotiet eivät pääse julkaisuun |
| Lämpö ja akku | 30–60 minuutin ulkoilun jälkeen kohtauspyyntöjen kanssa akun kulutus ja lämpö kirjataan | Riittääkö se oikeaan kävelyyn |
| Sovelluksen koko ja käännösaika | Kirjataan ja verrataan kokeiluun | Uusien osien hinta |
| Työmäärä | Muistiinpanot siitä, mikä oli vaikeaa tai yllättävää | Kuinka realistinen vaihe 3 on |

## 6. Tietosuoja- ja tietoturvatarkistukset

- **Pyöristys yhdessä paikassa.** Sijainti pyöristetään kolmeen desimaaliin yhdessä moduulissa ennen kuin mikään lähettää sitä. Taustapalvelu pyöristää uudelleen. Testit kattavat pyöristyksen ja virheellisten arvojen hylkäämisen.
- **Tarkat koordinaatit pysyvät muistissa.** Kuten kokeilussa, ensimmäistä GPS-lukemaa käytetään vain siirtymän laskemiseen. Sitä ei koskaan tallenneta, kirjata, näytetä eikä lähetetä.
- **Lokeissa vain tapahtumien nimet, tilakoodit ja ajat.** Koko ajon jälkeen etsi Androidin lokista koordinaatteja varmistaaksesi asian.
- **Internet-lupaa käytetään vain kohtaus-API:lle,** eikä sovellus tee muita verkkokutsuja. Tarkista rakennetun sovelluksen manifesti.
- **Ei avaimia tai salaisuuksia sovelluksessa.** Tekoälyn avain on vain taustapalvelussa. Sovellus ei koskaan kutsu tekoälyä.
- **Tekoälyn tuloste on epäluotettavaa.** Taustapalvelu validoi sen, ja sovellus tarkistaa silti pituudet ja palaa oletusasetukseen, jos `setting`-tunniste on tuntematon, ennen kuin se näyttää tai lukee mitään ääneen.
- **Salaamaton HTTP vain kehitysversioissa.**
- **Ei kameraa** eikä taustasijaintia, kuten ennenkin.
- **Lisenssit.** Pidä lista jokaisesta käytetystä paketista ja resurssista. Tavoite on, ettei Unityn lisäksi ole mitään.
- **Katselmointi.** Sijainnin lukeminen ja sen lähettäminen palvelimelle on sijainnin käsittelyä, joten ihminen katselmoi sen ennen yhdistämistä.

**Pysäytyssäännöt.** Pysähdy ja raportoi, jos:
- vaihe vaatii yli 5 sessiota;
- ruudunpäivitys jää alle 30:n näillä kohtauksilla;
- pyyntöjen lähettämistä Unitystä ei saada noudattamaan tietosuojasääntöjä;
- se vaatii maksullisen resurssin, seurantapaketin tai luvan, jota ei ole hyväksytty.

## 7. Päätökset omistajalle

1. **Internet-lupa.** Päätetty (2.12.2026): kyllä, vain kohtaus-API:lle, salaamattomalla HTTP:llä vain kehitysversioissa. Se lisättiin vaiheessa 2. Rakennetun sovelluksen manifesti ilmoittaa vain internet-luvan sekä tarkan ja likimääräisen sijainnin. Puhelimen pakettiluettelossa näkyy lisäksi `ACCESS_LOCAL_NETWORK`, mutta sitä ei ole sovelluksen manifestissa, joten Android lisää sen itse, todennäköisesti koska sovelluksella on internet-lupa. Omistaja päätti jättää asiat ennalleen. Auki myöhemmäksi: käyttäytyykö julkaisuversio, joka puhuu verkossa olevan taustapalvelun kanssa HTTPS:llä, jotenkin toisin.
2. **Puhe.** Päätetty (2.12.2026): kyllä, Androidin oma tekstistä puheeksi -toiminto Java-sillan kautta, vain englannille ja suomelle, ilman pakettia. Jos se osoittautuu hankalaksi, pysähdytään yhden session jälkeen ja raportoidaan ennen kuin pakettia harkitaan.
3. **Käyttöliittymä.** Päätetty (2.12.2026): kyllä, pikaohjaimet korvataan Unityn sisäisellä käyttöliittymällä. Omistaja haluaa nähdä, miltä se näyttää, vaikka ohjaimet ovat pääasiassa testausta varten. Se rakennettiin vaiheessa 3 UI Toolkitilla, joka on Unityn sisäinen, koska projektissa ei ole uGUI-pakettia eikä sellaista lisätty. Lukema ja askelpainikkeet näkyvät vain kehitysversioissa.
4. **Taide.** Päätetty (2.12.2026): kyllä, yksinkertaiset muodot pidetään toistaiseksi kaikille kuudelle asetukselle. Omistaja miettii parempia ympäristömalleja työn edetessä.
5. **Vain kehitysversion asetusvalitsin.** Päätetty (2.12.2026): kyllä, vain kehitysversioissa, kuten Flutter-sovelluksen askelpainikkeet. Se kuuluu vaiheeseen 5, jossa kuusi asetusta on olemassa ja niiden välillä voi vaihtaa.
6. **Sessioraja.** Auki. Työrupeamien määrää ei seurattu, joten omistajan on kerrottava, ylittyikö 5:n raja. Jos ylittyi, [havainnot](GeoStory-Unity-Vaihe2-Loydokset-FI.md) ovat samalla pysäytyssääntöraportti.
7. **Haara.** Päätetty (2.12.2026): kokeilu on valmis, joten vaihe 2 jatkuu uudessa haarassa `unity-3d-phase2`, joka on luotu haarasta `unity-3d-poc`. Kokeilun yhdistäminen ja sitä edeltävä sen GPS-koodin katselmointi jäävät erilliseksi päätökseksi myöhemmin.
8. **Ruudun keskikohta.** Päätetty (2.12.2026): käytetään Flutter-sovelluksen määritelmää, eli sen kolmen desimaalin ruudun keskikohtaa, jolle kohtaus-API valitsee kohtauksen. Kokeilu mittasi sen sijaan ensimmäisestä GPS-lukemasta. Muutos tehtiin vaiheessa 3, ja se tarkoittaa myös, ettei sovellus enää pidä muistissa tarkkaa ensimmäistä sijaintia. Sen voi tarvittaessa vaihtaa takaisin myöhemmin.

Päätös 6 on ainoa, joka on yhä auki.

## 8. Riskit

| Riski | Mitä tehdä |
|---|---|
| Unity-sovelluksen ensimmäinen verkkokoodi menee tietosuojan kannalta pieleen | Pyöristysmoduuli, testit ja lokihaku tehdään ensin, ennen ensimmäistä pyyntöä |
| Androidin tekstistä puheeksi Java-sillan kautta on hankalaa | Pidä se pienenä. Jos se ei onnistu yhdessä sessiossa, raportoi ja harkitse pakettia hyväksynnällä |
| Asetukset vievät enemmän aikaa kuin yksinkertaiset muodot antavat ymmärtää | Jaa muotoja asetusten kesken. Tee Flutter-asettelut yksi kerrallaan |
| Taustapalvelu on tavoitettavissa vain paikallisverkosta | Sopii tähän vaiheeseen. Palvelinympäristö ja HTTPS ovat myöhempi arkkitehtuurikysymys |
| Pikaohjaimien korvaaminen osoittautuu vaikeaksi | Aloita "Explore here" -painikkeella ja tekstipaneelilla. Siirrä loput sen jälkeen |

## 9. Mitä tulee jälkeen

Jos vaihe 2 menee läpi, vaihe 3 lisää kävelytilan: uusi kohtaus uuteen ruutuun astuttaessa, 20 pyynnön raja ajoa kohti ja käytyjen ruutujen muisti, kuten Flutter-sovelluksessa.
