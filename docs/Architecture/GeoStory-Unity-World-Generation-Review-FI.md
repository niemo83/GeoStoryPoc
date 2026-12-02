# GeoStory: arvio Unityn generoitua maailmaa koskevasta ehdotuksesta

**Tila:** pelkkä arvio. Mitään ei ole päätetty, rakennettu eikä suunniteltu yksityiskohtaisesti. Kirjattu 2.12.2026.

**Lähde:** tekoälyavustajan vastaus yleiseen kysymykseen, jossa pyydettiin rakentamaan Android-AR-sovellus AR Foundationilla ja ARCore Geospatial -rajapinnalla. Sitä ei kirjoitettu GeoStorylle, eikä projektin omistaja ole hyväksynyt sitä. Kirjataan tänne, jotta se löytyy myöhemmin.

## 1. Mitä ehdotettiin

Neljä C#-komponenttia:

1. **MapDataFetcher:** kysyy OpenStreetMap Overpass -rajapinnasta puistot, rakennukset, vesistöt ja tiet 500 m:n säteellä GPS-koordinaatista.
2. **ZoneManager:** jakaa alueen 200 m × 200 m ruutuihin, tarkistaa onko ruudun 3D-resursseja `Application.persistentDataPath`-kansiossa ja jonottaa puuttuvat ruudut esilataukseen.
3. **AssetGenerator:** rajapinta, joka on toistaiseksi mockattu, 3D-generointipalveluun (Meshy tai Tripo). Se ottaa kartta-tagit, lataa `.glb`-mallit ja tallentaa ne ruudun tunnuksen mukaan.
4. **GeospatialSpawner:** muuntaa GPS-koordinaatit ARCore Geospatial -ankkureiksi ja sijoittaa välimuistissa olevat mallit, kun käyttäjä astuu alueelle.

Tavoite on kutsua ulkoisia rajapintoja vain kerran kutakin välimuistista puuttuvaa ruutua kohden, jotta kustannukset pysyvät pieninä.

## 2. Tuomio

**Ei kelpaa sellaisenaan.** Kaksi ideaa kannattaa säilyttää myöhempää varten:
- ruudukkovälimuisti, joka hakee vain puuttuvat ruudut;
- generointi mockatun rajapinnan takana, taustapalvelussa.

Kaikki, mikä ajetaan puhelimessa ja puhuu ulkoisille palveluille, on ristiriidassa [AGENTS.md](../../AGENTS.md)-ohjeen säännön kanssa.

## 3. Mikä sopii

- **Ruudut, haetaan vain puuttuvat.** Tämä vastaa sääntöjä, joiden mukaan välimuistitetaan pyöristetyn sijainnin mukaan ja asetetaan kustannusrajat (AGENTS.md kohta 6). Se kuuluu taustapalveluun.
- **Mockattu generointirajapinta.** Tämä vastaa testaussääntöä: testeissä käytetään valekurssivastauksia, ei koskaan oikeaa palvelua (kohta 5).
- **ARCore Geospatial ankkurointiin.** Oikea työkalu vaiheeseen 4 (AR), kun [Unity-suunnitelman](GeoStory-Unity-Suunnitelma-FI.md) luvun 6 kameran tietosuojatarkastus on tehty.
- **Paikallinen välimuisti `persistentDataPath`-kansiossa.** Periaatteessa hyvä, kunhan siinä on vain generoituja malleja eikä henkilötietoja.

## 4. Mikä on ristiriidassa

| Ehdotuksen osa | Sääntö, jota se rikkoo | Miksi | Parempi versio |
|---|---|---|---|
| Puhelin kysyy Overpassilta omilla koordinaateillaan | Kohta 2, sääntö 1: raaka GPS ei koskaan poistu laitteelta; taustapalveluun menee vain kolmeen desimaaliin pyöristetty sijainti. Kohta 10: uusi ulkoinen palvelu vaatii hyväksynnän. | Sijainti menee suoraan kolmannelle osapuolelle. Julkisilla Overpass-palvelimilla on käyttörajoitukset eikä palvelulupausta. | Taustapalvelu välittää ja välimuistittaa kyselyn. |
| Puhelin kutsuu Meshyä tai Tripoa | Kohta 2, sääntö 7: tekoälyä ei kutsuta koskaan sovelluksesta. Kohta 9: maksullisia pilvirajapintoja ei käytetä ilman hyväksyntää kustannuksille. Kohta 10: uusi tekoälyntarjoaja vaatii hyväksynnän. | Avaimet ja kustannukset olisivat sovelluksessa, eikä tulosta validoitaisi. | Taustapalvelun generointityö kiinteillä kehotepohjilla ja validoidulla tulosteella (sääntö 8). Arkkitehtuurisuunnitelmassa on jo `workers/` generointitöille. |
| OSM-tagit menevät generointikehotteeseen | Kohta 2, sääntö 2: ei henkilötietoja kehotteissa. Sääntö 10 ja kohta 6: perheystävällinen sisältö, ei oikeita paikkoja, brändejä tai osoitteita. | OSM-nimissä voi olla oikeita yrityksiä, ihmisiä ja osoitteita. | Sallittujen tagien lista, josta nimet ja osoitteet on poistettu. |
| ARCore Geospatial sovelluksessa | Kohta 10: uusi SDK tai palvelu vaatii hyväksynnän. Sääntö 3: sovelluksessa ei saa olla salaisuuksia. Unity-suunnitelma, luku 6: kameran tarkastus ennen vaihetta 4. | Paikannus käyttää kamerakuvia, jotka lähetetään Googlelle. Sen API-avain olisi sovelluksessa. | Päätös vaiheessa 4, tietosuojatarkastuksen jälkeen. |
| Todellisiin paikkoihin perustuva asettelu kartta-aineistosta | Tuotepäätös omistajalle. | Se toistaa todellisen ympäristön. Majoitusliiketoiminnassa se voi tehdä vieraan sijainnista helpommin arvattavan. Nykyinen peli käyttää kiinteitä `setting`-kohtauksia. | Omistaja päättää, halutaanko todellisiin paikkoihin perustuvia asetteluja lainkaan. |

**Lisenssit, jotka pitää tarkistaa, jos tätä joskus rakennetaan:**
- OpenStreetMap-aineisto on ODbL-lisenssin alainen, ja se vaatii lähdemaininnan.
- Kunkin generointipalvelun tulosteen käyttöehdot.
- ARCoren ja Overpassin käyttöehdot.

## 5. Ajankohtaisuus

- **Nyt:** ei lainkaan. Unity-suunnitelman vaihe 2 käyttää kiinteitä asetuksia kohtaus-API:sta.
- **Vaihe 3, kävelytila:** vain jos halutaan todellisiin paikkoihin perustuvia asetteluja.
- **Vaihe 4, AR:** ARCore on todennäköisesti oikea työkalu kameran tietosuojatarkastuksen jälkeen.

## 6. Kysymykset omistajalle, kun tätä suunnitellaan

1. Halutaanko kartta-aineistoon perustuvia todellisia asetteluja lainkaan?
2. Jos halutaan, mitä generointipalvelua saa käyttää, ja kuka maksaa siitä?
3. Onko ARCore Geospatial hyväksyttävä, kun se käyttää kamerakuvia, jotka lähetetään Googlelle?

## 7. Liittyvät asiakirjat

- [Unity-suunnitelma](GeoStory-Unity-Suunnitelma-FI.md)
- [Unity-kokeilun havainnot](GeoStory-Unity-Spike-Loydokset-FI.md)
- [Arkkitehtuurisuunnitelma](GeoStory-Arkkitehtuuri-FI.md)
- [AGENTS.md](../../AGENTS.md)
