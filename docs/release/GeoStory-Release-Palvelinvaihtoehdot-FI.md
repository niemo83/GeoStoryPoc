# GeoStory: julkaisupalvelimen vaihtoehdot kohtaus-API:lle

**Tila:** ehdotus omistajan päätettäväksi, kirjattu 3.12.2026. Mitään tässä ei ole päätetty. Täydet isännöintisuunnitelmat ovat [arkkitehtuurisuunnitelmassa](../Architecture/GeoStory-Arkkitehtuuri-FI.md), luvuissa 5 (Azure), 6 (omat tilat) ja 6.4 (hybridi). Tämä muistio soveltaa niitä siihen, mitä nyt on: Unity-sovellukseen ja kohtaus-API:in. Azure-vaihtoehdon voit kokeilla itse ohjeella [julkaisuversion testaus omassa Azuressa](GeoStory-Release-Testaus-Azuressa-FI.md).

## 1. Mitä julkaisuversio tarvitsee palvelimelta

- **HTTPS ja varmenne, jonka puhelimet hyväksyvät.** Julkaisuversio hyväksyy vain `https://`-osoitteet. Itse allekirjoitettu tai yksityinen varmenne pitäisi asentaa jokaiseen puhelimeen, joten suunnittele varmenne julkiselta myöntäjältä.
- **Kiinteä osoite,** joka annetaan julkaisuversiolle sen rakennusvaiheessa (`GEOSTORY_RELEASE_SCENE_API_URL`). Se on osoite eikä salaisuus.
- **Tavoitettavissa vieraiden puhelimista,** kiinteistön Wi-Fillä, mobiilidatalla tai molemmilla.
- **Tekoälyn avain pysyy taustapalvelussa,** salaisuuksien säilössä, ei koskaan sovelluksessa eikä Gitissä.
- **Lokeissa on vain tapahtumia ja tilakoodeja,** ei koskaan sijainteja, ja taustapalvelun nopeusraja ja välimuisti pysyvät päällä.
- **Ei henkilötietoja.** Sovellus lähettää vain noin 100 metriin pyöristetyn sijainnin, kielen ja vuorokaudenajan.

## 2. Kolme vaihtoehtoa

| | **Azure** (hallittu) | **Omat tilat** | **Hybridi** |
|---|---|---|---|
| Mitä se on | Azure Container Apps EU-alueella (Sweden Central, North Europe tai West Europe), HTTPS Azuren puolesta | Palvelin asiakkaan tiloissa palomuurin ja TLS:n hoitavan käänteisen välityspalvelimen takana | Kohtaus-API tiloissa, tekoäly kutsutaan pilvestä (EU-datavyöhyke) |
| Aika ensimmäiseen julkaisuun | Nopea | Hidas: laitteet, verkko, varmenteet | Keskinkertainen |
| Alkukustannus | Matala | Korkea koko alustalle. Paljon matalampi pelkälle kohtaus-API:lle, koska se on yksi pieni palvelu (oma arvioni; arkkitehtuurisuunnitelma mitoittaa omat tilat koko alustalle) | Keskinkertainen |
| Käyttökustannus pienessä mittakaavassa | Matala, skaalautuu nollaan tyhjäkäynnillä | Laitteet ja henkilötyö | Matala–keskinkertainen |
| Tietojen suvereniteetti | EU-alue, sopimuksellinen | Täysi fyysinen hallinta | Pelaajatiedot pysyvät tiloissa |
| Kuka hoitaa tietoturvan | Jaettu: Microsoft hoitaa alustan, sinä sovelluksen | Kokonaan asiakkaan: päivitykset, varmuuskopiot, varmenteet, valvonta | Pääosin asiakkaan |
| Vieraiden tavoittaminen | Oletuksena julkinen | Tarvitsee julkisen päätepisteen palomuurin läpi mobiilidatalla oleville vieraille. Pelin rajaaminen vierasverkkoon pienentää altistusta, mutta tarkoittaa, ettei sen ulkopuolella voi pelata | Sama kuin omissa tiloissa |
| Tekoäly | Pilvitekoäly, helppo, käytön mukaan | Pilvitekoäly kutsuttuna taustapalvelusta (tiloista lähtee vain pyöristetty ruutu, kieli ja vuorokaudenaika) tai paikalliset GPU:t täysin paikalliseen ratkaisuun | Pilvitekoäly, kutsutaan ilman henkilötietoja |
| Kapasiteetti monelle pelaajalle | Joustava | Kiinteä | Kiinteä |

## 3. Ratkaistavat asiat kussakin

**Azure**
- Alue (ehdotus: Sweden Central, joka sopii EU:n tietojen sijaintisääntöön; Azurella ei ole aluetta Suomessa).
- Tekoälyn palveluntarjoaja. Taustapalvelu lukee nyt OpenAI-tyylistä avainta. Azure OpenAI EU-datavyöhykkeellä on arkkitehtuurisuunnitelman ehdotus. Palveluntarjoajan vaihtaminen on erillinen päätös.
- Kenen on Azure-tilaus ja kuka sen maksaa.

**Omat tilat**
- **Varmenne.** Julkisella nimellä on oltava varmenne julkiselta myöntäjältä. Se onnistuu myös silloin, kun peli rajataan vierasverkkoon, kunhan asiakkaan IT saa varmenteen julkiselle nimelle, joka osoittaa sisäiseen palvelimeen (varmistettava heiltä).
- **Ylläpito.** Kuka päivittää, varmuuskopioi, uusii varmenteet ja vastaa häiriöön, ja mitä tapahtuu, kun palvelin on alhaalla. Arkkitehtuurisuunnitelma kehottaa varaamaan tähän resurssit.
- **Tekoäly.** Saako pilvitekoälyä kutsua tiloista, vai haluaako asiakas paikalliset GPU:t (arkkitehtuurisuunnitelma, luku 6.3).
- **Virransaanti ja fyysinen turvallisuus** palvelinhuoneessa.

**Hybridi**
- Molemmat yllä olevat luettelot sovellettuina niihin osiin, joita ne koskevat.

## 4. Mikä pysyy samana kummassakin

Sovellus, julkaisuversioon rakennettu osoite, vain HTTPS, taustapalvelun validointi, nopeusraja ja varakohtaus sekä AGENTS.md:n luvun 2 tietosuojasäännöt. Palvelimen vaihtaminen tarkoittaa uuden julkaisuversion rakentamista uudella osoitteella. Se ei muuta sovelluksen toimintaa.

## 5. Ehdotus nyt

Käytä **Azurea** testiin ja ensimmäiseen julkaisuun: se on nopein ja halvin aloittaa, ja arkkitehtuurisuunnitelma kuvaa sen jo. Pidä **omat tilat** vaihtoehtona tarjottavaksi, kun asiakas haluaa tietojen pysyvän omissa tiloissaan, ja **hybridi**, kun hän haluaa sen ilman GPU-hankintoja. Omistajan päätettäväksi jäävät alue, tekoälyn palveluntarjoaja, kuka ylläpitää ja maksaa palvelimen sekä omissa tiloissa varmenne- ja ylläpitokysymykset yllä.
