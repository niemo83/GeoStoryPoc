# GeoStory: Unity-suunnitelma (3D ja AR)

**Tila:** vaihe 1 (kokeilu) on tehty ja se menee läpi, ks. [havainnot](GeoStory-Unity-Spike-Loydokset-FI.md). Vaihe 2 (kohtaus-API) on tehty ja se menee läpi kahdella rajoituksella, ks. [vaiheen 2 havainnot](GeoStory-Unity-Vaihe2-Loydokset-FI.md). Vaihe 3 (kävelytila) on tehty ja sen sisätarkistukset menevät läpi. Ulkokävelyä ei ole vielä mitattu, koska omistaja lykkäsi sitä, joten vaihetta 3 ei ole hyväksytty kokonaisuudessaan, ks. [vaiheen 3 havainnot](GeoStory-Unity-Vaihe3-Loydokset-FI.md). Vaihe 4 (AR) on alkanut: sen ensimmäinen askel, kameranäkymä ja yksi asetettu esine kehitysversioissa, toimii puhelimella, ks. [vaiheen 4 askeleen 1 löydökset](GeoStory-Unity-Vaihe4-Askel1-Loydokset-FI.md).

Tämä suunnitelma kuvaa, miten GeoStoryyn voidaan lisätä oikea 3D ja myöhemmin AR mahdollisimman pienellä riskillä. Se perustuu [arkkitehtuurisuunnitelmaan](GeoStory-Arkkitehtuuri-FI.md), jossa Unity on jo nimetty AR:lle (`apps/mobile_ar`), sekä [Android-POC-oppaan](../Developer/GeoStory-Android-POC-FI.md) lukuun 12.

---

## 1. Miksi Unity, ja miksi ei vielä

Flutter-sovelluksessa on jo piirretty kartta ja 2,5D-ympärilläsi-näkymä. Oikea 3D-maailma, jossa kävelet, ja AR puhelimen kameralla tarvitsevat pelimoottorin. Unity on se moottori, jonka arkkitehtuurisuunnitelma valitsi. Se on iso askel (uusi työkaluketju, uusia taitoja, uusia resursseja), joten tämä suunnitelma alkaa pienellä kokeilulla ja päättää lopusta sen tulosten perusteella.

## 2. Rajaus

| Mukana | Ei mukana (toistaiseksi) |
|---|---|
| Android ensin | iOS |
| Nykyisen ruudun 3D-näkymä `setting`-tunnisteen mukaan | Moninpeli |
| Näkymän kääntäminen puhelimen suunnan mukaan | Oikeat karttalaatat |
| Myöhemmin: AR kameralla | Taustasijainnin seuranta |
| Nykyinen kohtaus-API muuttumattomana | Uudet tekoälyominaisuudet |

## 3. Mikä pysyy samana

- **Taustapalvelu:** kohtaus-API ja sen vastaus, `setting`-tunniste mukaan lukien, eivät muutu. Unity on vain toinen asiakas.
- **Tietosuojasäännöt:** käytetään vain kolmeen desimaaliin pyöristettyjä sijainteja; tarkka GPS ei koskaan poistu puhelimesta; sovellus ei koskaan kutsu tekoälyä suoraan; tekoälyn vastaus pysyy epäluotettavana ja validoituna.
- **Flutter-sovellus:** se pysyy pääsovelluksena, kunnes Unity-versio vastaa sitä.

## 4. Miten Unity liittyy Flutter-sovellukseen

| Vaihtoehto | Mitä se tarkoittaa | Arvio |
|---|---|---|
| **A. Erillinen Unity-sovellus** (`apps/mobile_ar`) | Toinen sovellus. Unity ja Flutter jakavat vain taustapalvelun. | Yksinkertaisin. Vastaa arkkitehtuurisuunnitelmaa. **Suositus kokeilulle.** |
| **B. Unity Flutter-sovelluksen sisällä** | Yksi sovellus, jossa Unity on upotettu kirjastona. | Käyttäjälle yksi asennus, mutta vaikeammat käännökset, päivitykset ja testaus. Päätetään kokeilun jälkeen. |
| **C. Flutter-sovellus avaa Unity-sovelluksen** | Sovellukset välittävät toisilleen. | Kiertotie, ei suunnitelma. Ei suositella. |

## 5. Vaiheet

| Vaihe | Tavoite | Valmis, kun |
|---|---|---|
| **0. Päätökset** | Omistaja vastaa luvun 9 kysymyksiin ja hyväksyy luvun 7 riippuvuudet. | Vastaukset on kirjattu. |
| **1. Kokeilu** | Unity-projekti rakentuu ja toimii testipuhelimessa. Se näyttää yhden kovakoodatun 3D-miljöön (järvenrantakylä, yksinkertainen low-poly) ja kääntyy puhelimen suunnan mukana. Yksityiskohtainen suunnitelma on [kokeilusuunnitelmassa](GeoStory-Unity-Spike-Suunnitelma-FI.md). | Se toimii oikeassa puhelimessa tasaisella ruudunpäivityksellä. **Tehty:** 60 ruutua sekunnissa testipuhelimessa, ja mukana ovat myös askelpainikkeet ja oikea GPS. Ks. [havainnot](GeoStory-Unity-Spike-Loydokset-FI.md). |
| **2. Kohtaus-API** | Sovellus lähettää pyöristetyn sijainnin, kielen ja vuorokaudenajan, näyttää otsikon ja tekstin sekä lukee sen ääneen. Jokaiselle kuudelle miljöölle on oma esinejoukko. | Kaikkien kuuden miljöön läpikäynti toimii oikeaa taustapalvelua vastaan. **Tehty, kahdella rajoituksella:** sovellus saa kohtauksen oikealta taustapalvelulta, näyttää ja lukee sen ääneen englanniksi ja suomeksi ja piirtää kaikki kuusi miljöötä 60 ruudulla sekunnissa. Ulkokävelyt jäivät suunniteltua lyhyemmiksi, eikä julkaisuversio tee verkkokutsuja ennen kuin omistaja päättää, missä taustapalvelu sijaitsee. Ks. [vaiheen 2 havainnot](GeoStory-Unity-Vaihe2-Loydokset-FI.md) ja [rakennusopas](../Developer/GeoStory-Unity-Rakennusopas-FI.md). |
| **3. Kävelytila** | Sama toiminta kuin Flutter-sovelluksessa: uusi kohtaus uuteen ruutuun astuttaessa, 20 pyynnön raja ajoa kohti ja käytyjen ruutujen muisti. | POC-oppaan testitaulukko menee läpi Unityssa. **Tehty, sisätarkistukset menevät läpi.** Kävelytilan kytkin, kävelysäännöt ja viestit ovat mukana, ja Edit Mode -testejä on 238. 30–60 minuutin ulkokävelyä ei ole vielä mitattu (akku, lämpö, oikea GPS), koska omistaja lykkäsi sitä 3.12.2026. Ks. [vaiheen 3 havainnot](GeoStory-Unity-Vaihe3-Loydokset-FI.md). |
| **4. AR** | Kameranäkymä, johon esineet on sijoitettu. | Kameran tietosuojatarkastus on tehty ensin (ks. luku 6). **Aloitettu:** ensimmäinen AR-näkymä toimii vain kehitysversioissa, ks. [askeleen 1 löydökset](GeoStory-Unity-Vaihe4-Askel1-Loydokset-FI.md). |
| **5. Upotuspäätös** | Valitaan vaihtoehto A tai B julkaisua varten. | Koko, nopeus ja päivitystyö on mitattu. |

## 6. Tietosuoja- ja tietoturvatarkistuslista

- Pyöristä sijainnit kolmeen desimaaliin **yhdessä paikassa**, ennen kuin mikään muu käyttää niitä. Tämä sääntö rikkoutuu helposti, kun sama logiikka on kahdessa sovelluksessa.
- **Kamera (AR):** käytä sitä vain suoran näkymän näyttämiseen. Älä koskaan tallenna tai lähetä kuvia. Selitä lupa selkeästi. Tämä vaatii tietosuojatarkastuksen ennen vaihetta 4.
- **Sovelluksen tietosuojatarkistus:** tietovirta, luvat, lokitarkistukset ja tarkistuskirjaus ovat kohdassa [docs/privacy](../privacy/GeoStory-Unity-Tietosuojatarkistus-FI.md). Vaihe 3 tarkistettiin 3.12.2026, ja siinä mainitut avoimet kohdat ovat yhä auki. Tarkistus on tehtävä uudelleen ennen vaihetta 4.
- Ei analytiikka-, mainos- tai seurantapaketteja, mukaan lukien ne, jotka Unity-paketit ottavat oletuksena käyttöön.
- Salaamaton HTTP vain kehitysversioissa, ei koskaan julkaisuversioissa.
- Ei avaimia tai salaisuuksia sovelluksessa.
- Jokaisen 3D-resurssin (mallit, tekstuurit, äänet) on oltava omaa tai asianmukaisesti lisensoitua. Pidä lisenssilistaa.

## 7. Hyväksyttävät riippuvuudet ja lisenssit

Mitään näistä ei ole vielä lisätty, ja jokainen vaatii ensin hyväksyntäsi:

- **Unity Editor** ja sen Android-tuki. Tarkista nykyiset lisenssiehdot ennen aloittamista.
- **AR Foundation** ARCore-liitännäisellä, vain vaiheeseen 4.
- Mahdolliset 3D-resurssipaketit. Jokaisen lisenssi on tarkistettava.

## 8. Riskit

| Riski | Mitä tehdä |
|---|---|
| Unity ja C# ovat projektille uusia | Pidä kokeilu pienenä ja opi siitä ennen sitoutumista. |
| Suurempi sovellus, pidemmät käännökset, enemmän lämpöä ja akun kulutusta | Mittaa vaiheessa 1 oikealla puhelimella. |
| Kaikki puhelimet eivät tue AR:ää | Tee AR valinnaiseksi. Ei-AR-näkymän on toimittava kaikkialla. |
| Samat säännöt ovat kahdessa sovelluksessa (ruudut, pyöristys, rajat) | Pidä lyhyt kirjallinen määrittely ja testaa molemmat sovellukset sitä vastaan. |
| Unityn lisenssiehdot tai hinnat voivat muuttua | Tarkista ne alussa ja uudelleen ennen julkaisua. |
| GPS:n ja kompassin tarkkuus | Näkymä on ruututasoinen (noin 100 m). Älä lupaa tarkkaa sijoittelua. |

## 9. Kysymykset projektin omistajalle

1. Pitäisikö Unityn olla erillinen sovellus (A) vai upotettu Flutter-sovellukseen (B)?
2. Onko tiimissä Unity-kokemusta, vai pitäisikö resurssit ostaa?
3. Onko AR kameralla vieraille hyväksyttävä tietosuojan kannalta?
4. Mikä tyyli: yksinkertainen low-poly vai realistisempi?
5. Vain Android vai iOS myöhemmin?
6. Mikä aikataulu ja budjetti ovat realistisia?
