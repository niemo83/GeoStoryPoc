# GeoStory: Arkkitehtuurisuunnitelma

Tekoälyllä tuotettu, tarinapohjainen ja GPS-ohjattu mobiilipeli iOS- ja Android-laitteille.

| | |
|---|---|
| Versio | 0.2 (luonnos) |
| Käyttö | Majoitusyrityksen sisäinen käyttö (ei kaupallistamista) |
| Tulevaisuus | Valmius moninpelille |

---

## 0. Oletukset (korjaa, jos väärin)

| # | Oletus | Vaikutus, jos toisin |
|---|---|---|
| O1 | Pelaajat ovat kohteen **asiakkaita** (ja mahdollisesti henkilökuntaa), jotka käyttävät omia puhelimiaan | Jos pelataan vain yrityksen laitteilla, jakelu ja tunnistautuminen yksinkertaistuvat (MDM) |
| O2 | Pelialue on **rajattu**: majoituskohde ja sen lähiympäristö (muutama km²) | Pieni alue tekee esituotetusta sisällöstä, offline-pelaamisesta ja paikallisesta (on-prem) ylläpidosta hyvin toteuttamiskelpoisia |
| O3 | Asiakkaiden **ei tarvitse luoda käyttäjätiliä** eikä antaa henkilötietoja | Ohjaa anonyymiin "majoituspassi"-tunnistusmalliin (§3.3) |
| O4 | Osa pelaajista voi olla **alaikäisiä** | Sisällön tulee olla koko perheelle sopivaa; alussa ei vapaata tekstikeskustelua tekoälyn kanssa |
| O5 | Tietojen sijainti: **EU (Suomi/Ruotsi)** | Azure-alueen valinta: Sweden Central / North Europe / West Europe |

---

## 1. Arkkitehtuuriperiaatteet

1. **Sijaintitieto pysyy laitteella.** Geoaidat (geofence) tarkistetaan puhelimessa. Palvelin saa tietää vain, että pelaaja suoritti tarinan kohdan X, ei koskaan koordinaatteja.
2. **Oletuksena anonyymi.** Pelaaja tunnistetaan vain satunnaisella pseudonyymillä tunnisteella, joka on sidottu majoitusjaksoon ja vanhenee sen jälkeen.
3. **Yksi taustajärjestelmä, kaksi sovellusta.** 2D- ja 3D/AR-sovellukset käyttävät samoja rajapintoja, samaa tarinaformaattia ja samoja sisältöpaketteja.
4. **Tarinan kaari on deterministinen.** Tekoäly täydentää sisältöä, mutta juonta ohjaa versioitu **tarinagraafi**. Tämä toimii sekä esituotetun että reaaliaikaisen tekoälyn kanssa.
5. **Offline ensin.** Tarinapaketit ladataan kerran, ja peli toimii myös heikolla Wi-Fi- tai 4G-yhteydellä.
6. **Palvelin on edistymisen auktoriteetti.** Näin moninpeli on myöhemmin laajennus eikä uudelleenkirjoitus.
7. **Riippumaton ylläpitoympäristöstä.** Kontit, PostgreSQL ja S3-yhteensopiva tallennus toimivat sekä Azuressa **että** paikallisesti (on-prem).

---

## 2. Looginen arkkitehtuuri (yhteinen kaikille vaihtoehdoille)

```mermaid
flowchart LR
  subgraph Device["Mobiililaite"]
    UI[Pelin käyttöliittymä]
    SE[Tarinamoottori<br/>sovelluksessa]
    GEO[Geoaita- / sijaintimoottori]
    PACK[(Salattu paikallinen<br/>tarinapakettivälimuisti)]
    UI --> SE --> PACK
    GEO --> SE
  end

  subgraph Edge["Reuna"]
    WAF[WAF + pyyntörajoitus]
    GW[API-yhdyskäytävä<br/>JWT-validointi]
  end

  subgraph Core["Taustapalvelut"]
    AUTH[Tunnistautuminen<br/>majoituspassi + henkilökunnan SSO]
    GAME[Peli-API<br/>edistyminen, esineet]
    CONTENT[Sisältö-API<br/>tarinapaketit, mediat]
    AIGW[Tekoäly-yhdyskäytävä<br/>kehotteet, turvallisuus, budjetit]
    RT[Reaaliaikakeskus<br/>tuleva moninpeli]
    ADMIN[Hallinta- / sisällöntuotantoportaali]
  end

  subgraph Data["Data"]
    DB[(PostgreSQL + PostGIS)]
    OBJ[(Objektitallennus + CDN)]
    Q[[Viestijono]]
    CACHE[(Redis / Valkey)]
  end

  subgraph AI["Tekoälypalvelut"]
    LLM[Kielimalli LLM]
    IMG[Kuva- / 3D-generointi]
    SAFE[Sisällön turvallisuus]
  end

  Device -->|TLS 1.3, varmenteen kiinnitys| WAF --> GW
  GW --> AUTH & GAME & CONTENT & AIGW & RT
  ADMIN --> CONTENT & AIGW
  GAME --> DB & CACHE
  CONTENT --> DB & OBJ
  AIGW --> Q --> LLM & IMG
  AIGW --> SAFE
  AIGW --> CACHE
```

### 2.1 Komponentit

| Komponentti | Vastuu | Sisältääkö henkilötietoja? |
|---|---|---|
| Tarinamoottori (sovellus) | Suorittaa tarinagraafia ja arvioi laukaisimet (geoaita, aika, esine, valinta) | Ei (vain paikallisesti) |
| Geoaitamoottori (sovellus) | Käyttöjärjestelmän alueseuranta ja etäisyystarkistukset tarinapaketin kohteisiin (POI) | Sijainti, joka **ei koskaan poistu laitteelta** |
| Tunnistautuminen | Myöntää asiakkaille anonyymit majoituspassitunnisteet; henkilökunnalle SSO | Minimaalisesti (vain henkilökunnan työsähköposti) |
| Peli-API | Tallentaa edistymistapahtumat, esineet ja valinnat | Vain pseudonyymi tunniste |
| Sisältö-API | Jakaa allekirjoitetut, versioidut tarinapaketit ja mediat | Ei |
| Tekoäly-yhdyskäytävä | Ainoa komponentti, joka saa kutsua tekoälyä. Hoitaa vakiopohjaiset kehotteet, turvallisuussuodatuksen, välimuistin, kustannusrajat ja auditoinnin | Ei (kehotteissa ei pelaajatunnisteita) |
| Hallintaportaali | Tarinoiden kirjoittaminen, tekoälygenerointi, ihmisen tekemä tarkistus ja julkaisu, kohteiden sijoittaminen kartalle | Vain henkilökunta |
| Reaaliaikakeskus | Ei käytössä v1:ssä. Myöhemmin moninpelin läsnäolo, yhteiset tapahtumat ja yhteistyöpulmat | Vain pseudonyymi tunniste |

### 2.2 Tarinaformaatti (yhteinen 2D:lle ja AR:lle)

Tarinasisältö on versioitu JSON-muotoinen **tarinapaketti**, jonka taustajärjestelmä allekirjoittaa, jotta sovellus voi tarkistaa sen aitouden:

```json
{
  "packId": "lakeside-mystery",
  "version": "1.4.0",
  "rating": "family",
  "pois": [
    { "id": "old-pier", "lat": 61.0, "lon": 25.0, "radiusM": 25, "arAnchor": "marker:pier-sign" }
  ],
  "nodes": [
    {
      "id": "ch1-arrive-pier",
      "trigger": { "type": "geofence_enter", "poi": "old-pier" },
      "content": { "text": "...", "audio": "cdn://...", "model3d": "cdn://.../ghost.glb" },
      "aiDynamic": { "enabled": false, "persona": "pier-keeper", "maxTurns": 3 },
      "choices": [ { "id": "help", "next": "ch1-help" }, { "id": "ignore", "next": "ch1-leave" } ]
    }
  ]
}
```

Vaihtoehtoja omalle skeemalle ovat **Ink** (ajoympäristöt C#:lle ja JavaScriptille) tai **Yarn Spinner** (Unity). Oma JSON-skeema on suositeltava, koska se toimii samalla tavalla Flutterissa ja Unityssä ja tekoälyn tuottaman sisällön validointi on helppoa.

---

## 3. Sovellusvaihtoehdot

### 3.1 Vaihtoehto A: 2D-karttasovellus

| Kerros | Valinta | Perustelu |
|---|---|---|
| Sovelluskehys | **Flutter** (vaihtoehto: React Native + Expo) | Yksi koodipohja, hyvä suorituskyky, hyvät karttakirjastot |
| Kartta | **MapLibre GL** ja itse ylläpidetyt vektoritiilet (**Protomaps PMTiles** tai OpenMapTiles) | Ei kolmansien osapuolten karttaseurantaa, toimii on-prem, oma fantasiatyyli |
| Sijainti | `geolocator` sekä käyttöjärjestelmän geoaidat (CLLocationManager / GeofencingClient) | Akkua säästävä alueseuranta |
| Tallennus | Salattu SQLite (sqlcipher) + `flutter_secure_storage` | Tunnisteet Keychainissa/Keystoressa |
| Ääni ja grafiikka | Lottie/Rive-animaatiot, tekoälyllä tuotettu 2D-grafiikka | Kevyet mediat, nopea tuottaa |

Vahvuudet: nopein toteuttaa, toimii lähes kaikilla puhelimilla, vähäinen akunkulutus, helppo saavutettavuus.
Heikkoudet: vähemmän immersiivinen.

### 3.2 Vaihtoehto B: 3D/AR-sovellus

| Kerros | Valinta | Perustelu |
|---|---|---|
| Pelimoottori | **Unity 6 + AR Foundation** (ARKit/ARCore) | Alan standardi; yksi koodipohja molemmille alustoille |
| Karttanäkymä | Unityn karttakerros (esim. Mapbox/MapLibre for Unity tai OSM-datasta tehty oma 3D-maasto) | 3D-yleisnäkymä AR-kohtausten välillä |
| AR-ankkurointi | Katso alla oleva taulukko | |
| Mediat | glTF/GLB Addressablesin kautta CDN:stä | Suoratoistettu, välimuistitettu, versioitu |
| Tallennus | Salatut paikalliset tiedostot; tunnisteet Keychainissa/Keystoressa natiivilisäosan kautta | |

**AR-ankkurointivaihtoehdot (yksityisyyden vaihtokauppa):**

| Menetelmä | Tarkkuus | Yksityisyys | Toimii on-prem |
|---|---|---|---|
| GPS + kompassi | 3–10 m | Erinomainen (laitteella) | Kyllä |
| **Kuva-/QR-merkit** kohteessa | senttimetritaso | Erinomainen | Kyllä |
| ARCore Geospatial API / VPS (Google) | alle metri | Kamerasta johdettua dataa lähetetään Googlelle, joten tarvitaan DPIA | Ei |
| Niantic Lightship VPS | alle metri | Kolmannen osapuolen käsittely | Ei |

**Suositus:** käytä **GPS:ää "olet lähellä" -tietoon ja kuvamerkkejä tarkkaan AR-sijoitteluun** (esimerkiksi laiturin kyltti). Tämä on yksityinen, luotettava ja täysin omassa hallinnassa, ja merkit toimivat myös fyysisinä tarinarekvisiitoina.

Vahvuudet: erittäin immersiivinen, vahva "wow"-efekti asiakkaille.
Heikkoudet: 2–3-kertainen toteutustyö, vaatii ARKit/ARCore-yhteensopivan puhelimen, suurempi akunkulutus, turvallisuushuolet (pelaajat katsovat näyttöä veden tai teiden lähellä).

### 3.3 Tunnistautuminen ja jakelu (molemmat sovellukset)

**Asiakkaat: "majoituspassi"**
1. Sisäänkirjautumisen yhteydessä vastaanotto tulostaa tai näyttää **QR-koodin**, joka sisältää kertakäyttöisen koodin. Koodi luodaan hallintaportaalissa, eikä sitä liitetä pelijärjestelmässä asiakkaan nimeen.
2. Sovellus vaihtaa koodin pseudonyymiin `playerId`-tunnisteeseen ja lyhytikäisiin tunnisteisiin (laitetyyppinen OAuth 2.0 -kulku PKCE:llä, käyttötunniste noin 15 min, uusimistunniste uloskirjautumiseen asti).
3. Tunniste sidotaan laitteeseen App Attestin / Play Integrityn avulla.
4. Tiedot poistetaan automaattisesti **N päivää uloskirjautumisen jälkeen** (esimerkiksi 7 päivää, säädettävä).
5. Valinnainen: perhe- tai ryhmäkoodilla useampi laite voi pelata samaa tarinaa (moninpelin varhainen muoto).

**Henkilökunta:** Entra ID -SSO (Azure-suunnitelma) tai Keycloak AD/LDAP-federoinnilla (on-prem-suunnitelma), MFA ja roolipohjainen käyttöoikeus (Kirjoittaja, Tarkastaja, Julkaisija, Ylläpitäjä).

**Jakelu** (julkista sovelluskauppalistausta ei tarvita):
- iOS: **Unlisted App Store -jakelu** (asiakkaiden omat puhelimet) tai **Apple Business Manager -mukautettu sovellus** (yrityksen laitteet).
- Android: **Managed Google Play -yksityissovellus** (yrityksen laitteet) tai listaamaton/suljettu Play-jakelukanava (asiakkaat).
- Valinnaisesti lainalaitteet, joita hallitaan **Intune**-MDM:llä.

---

## 4. Tekoälysisällön strategiat

### 4.1 Strategia 1: Esituotettu (suositus v1:lle)

Tekoälyä käytetään **vain sisällöntuotantovaiheessa**. Pelaajat eivät koskaan ole suoraan vuorovaikutuksessa tekoälyn kanssa.

```mermaid
sequenceDiagram
  actor Author as Kirjoittaja (henkilökunta)
  participant Portal as Hallintaportaali
  participant AIGW as Tekoäly-yhdyskäytävä
  participant LLM as LLM / kuvagenerointi
  participant Safe as Sisällön turvallisuus
  participant Store as Sisältövarasto + CDN
  participant App as Mobiilisovellus

  Author->>Portal: Tarinan tiivistelmä, kohteet kartalle, sävy, ikäsuositus
  Portal->>AIGW: Luo lukuluonnokset (vakiokehote + tarinaraamattu)
  AIGW->>LLM: Rakenteistettu pyyntö (JSON-skeema)
  LLM-->>AIGW: Solmut, dialogit, tehtävätekstit, kuvakehotteet
  AIGW->>Safe: Tekstin ja kuvien moderointi
  AIGW-->>Portal: Tarinapaketin luonnos
  Author->>Portal: Muokkaus, tarkistus, hyväksyntä (neljän silmän periaate)
  Portal->>Store: Julkaise allekirjoitettu, versioitu paketti
  App->>Store: Lataa paketti (muutospäivitys), pelaa offline
```

| Hyödyt | Haitat |
|---|---|
| Ei ajonaikaisia tekoälyriskejä (hallusinaatiot, kehoteinjektio, sopimaton sisältö) | Vähemmän "elävä", koska dialogi on kiinteä |
| Ennustettava, pieni kustannus (maksetaan vain sisällöntuotannosta) | Sisällön päivittäminen vaatii tuotantokierroksen |
| Toimii offline ja nopeasti | |
| Yksinkertaisin GDPR-tilanne, koska pelaajadata ei koskaan päädy tekoälylle | |
| On-prem on helppo (tekoäly voi olla jopa pilvirajapinta, jota vain henkilökunta käyttää) | |

Vaihtelua ilman reaaliaikaista tekoälyä: luo **useita versioita jokaiselle solmulle** (esimerkiksi 3–5 dialogiversiota, sää- ja vuorokaudenaikaversiot, sesonkiluvut) ja arvo niistä yksi laitteella.

### 4.2 Strategia 2: Reaaliaikainen tekoäly

Tekoäly tuottaa sisältöä **pelin aikana**, esimerkiksi keskustelevan hahmon (NPC) tai mukautuvia vihjeitä, tarinagraafin asettamissa rajoissa.

```mermaid
sequenceDiagram
  participant App as Mobiilisovellus
  participant GW as API-yhdyskäytävä
  participant AIGW as Tekoäly-yhdyskäytävä
  participant Cache as Välimuisti
  participant LLM as LLM
  participant Safe as Sisällön turvallisuus

  App->>GW: POST /npc/turn {nodeId, choiceId | presetQuestionId}
  GW->>AIGW: Validoitu pyyntö (playerId pseudonyymi)
  AIGW->>Cache: Haku (nodeId + tilan tiiviste)
  alt löytyy välimuistista
    Cache-->>AIGW: Välimuistissa oleva repliikki
  else ei löydy
    AIGW->>LLM: Järjestelmäkehote (hahmo + tarinaraamattu + solmun kaanon), ei henkilötietoja
    LLM-->>AIGW: Suoratoistettu JSON {line, emotion, allowedNext}
    AIGW->>Safe: Vastauksen moderointi
  end
  AIGW-->>App: SSE-suoratoisto, tarkista, että allowedNext löytyy tarinagraafista
  Note over App: Aikakatkaisussa tai virheessä käytetään esituotettua repliikkiä
```

Suojaukset (pakollisia):
- **Tarinagraafi on totuuden lähde.** Kielimalli voi valita vain `allowedNext`-solmujen joukosta, joten se ei voi rikkoa juonta.
- **Syötteiden hallinta.** Aloita **vain valmiilla vaihtoehdoilla**. Vapaa tekstisyöte tulee myöhemmin, jos koskaan, syötteen moderoinnin ja kehoteinjektiosuojausten kanssa (Azure Prompt Shields / Llama Guard).
- **Ei henkilötietoja kehotteissa.** Pelaajien nimiä tai sijainteja ei koskaan lähetetä; vain solmu- ja tilatunnisteet.
- **Budjetit.** Aseta rajat tokeneille per vuoro, vuoroille per solmu ja kustannuksille per päivä, sekä yleinen hätäkatkaisin.
- **Viive.** Tavoite alle 2 s ensimmäiseen tokeniin: suoratoista vastaukset, käytä pieniä ja nopeita malleja, hyödynnä välimuistia tehokkaasti.
- **Varasisältö.** Jokaisella tekoälysolmulla on esituotettu varasisältö, joten peli ei koskaan jumiudu.
- **Lokitus.** Kehotteet ja vastaukset lokitetaan turvallisuustarkistusta varten vain pseudonyymeillä tunnisteilla, ja niitä säilytetään lyhyen aikaa.

| Hyödyt | Haitat |
|---|---|
| Elävät hahmot, uudelleenpelattavuus | Ajonaikainen kustannus per pelaaja |
| Mukautuva vaikeustaso ja vihjeet | Viive ja riippuvuus verkkoyhteydestä |
| | Suurempi turvallisuus- ja moderointitaakka, erityisesti alaikäisten kanssa |
| | On-prem vaatii GPU-kapasiteettia (§6.3) |

### 4.3 Strategia 3: Hybridi (suositeltu tavoitetila)

Käytä esituotettua **runkoa** (juoni, paikat, keskeiset kohtaukset, mediat) ja **reaaliaikaista "lisämaustetta"** vain solmuissa, joissa `aiDynamic.enabled = true` (hahmojen jutustelu, vihjeet, "tarinasi tähän asti" -yhteenveto). Kyseessä on solmukohtainen kytkin, joten voit aloittaa täysin esituotetulla sisällöllä ja ottaa reaaliaikaisen tekoälyn käyttöön vähitellen.

### 4.4 Vertailu

| Kriteeri | Esituotettu | Reaaliaikainen | Hybridi |
|---|---|---|---|
| Toteutustyö | Pieni | Suuri | Keskitaso |
| Käyttökustannus | Hyvin pieni | Keskitaso–suuri | Pieni–keskitaso |
| Turvallisuusriski | Hyvin pieni | Keskitaso | Pieni |
| Offline-pelaaminen | Kyllä | Ei | Osittain |
| Immersio | Keskitaso | Korkea | Korkea |
| On-prem-toteutettavuus | Helppo | Vaatii GPU:t | Kohtuullinen |

---

## 5. Ylläpitosuunnitelma 1: Azure

```mermaid
flowchart TB
  subgraph Internet
    APP[Mobiilisovellukset]
    STAFF[Henkilökunnan selain]
  end

  subgraph Azure["Azure (Sweden Central / North Europe)"]
    FD[Front Door Premium + WAF<br/>CDN mediatiedostoille]
    APIM[API Management<br/>JWT, kiintiöt, skeemavalidointi]
    subgraph VNET["VNet (yksityiset päätepisteet)"]
      ACA[Container Apps -ympäristö<br/>game-api, content-api, ai-gateway,<br/>auth-svc, workers]
      PG[(PostgreSQL Flexible + PostGIS)]
      REDIS[(Azure Cache for Redis)]
      SB[[Service Bus]]
      BLOB[(Blob Storage)]
      KV[Key Vault]
      AOAI[Azure OpenAI<br/>EU Data Zone]
      CS[AI Content Safety<br/>+ Prompt Shields]
      WPS[Web PubSub / SignalR<br/>tuleva moninpeli]
    end
    SWA[Static Web Apps<br/>hallintaportaali]
    ENTRA[Entra ID<br/>henkilökunnan SSO + MFA]
    MON[App Insights + Log Analytics<br/>Defender for Cloud + Sentinel]
  end

  APP --> FD --> APIM --> ACA
  STAFF --> SWA --> APIM
  SWA -.SSO.-> ENTRA
  ACA --> PG & REDIS & SB & BLOB & KV & AOAI & CS
  FD --> BLOB
  ACA -.-> WPS
  ACA -.telemetria.-> MON
```

| Osa-alue | Azure-palvelu |
|---|---|
| Laskenta | Azure Container Apps (skaalautuu nollaan, sopii sisäiseen ja vaihtelevaan käyttöön) |
| API-reuna | Front Door Premium (WAF, DDoS, CDN) + API Management |
| Tietokanta | PostgreSQL Flexible Server + PostGIS, vyöhykeredundantti, yksityinen päätepiste, CMK valinnaisena |
| Objektitallennus | Blob Storage (yksityinen), jaetaan Front Doorin kautta allekirjoitetuilla URL-osoitteilla |
| Jono | Service Bus (tekoälyn generointityöt) |
| Välimuisti | Azure Cache for Redis |
| Tekoäly | Azure OpenAI (**Data Zone EU** -käyttöönotto, dataa ei käytetä mallien koulutukseen, väärinkäytösvalvonnasta voi hakea poikkeusta), Azure AI Content Safety, Prompt Shields |
| Kuvagenerointi | Azure OpenAI -kuvamallit (sisällöntuotantovaiheessa) |
| Salaisuudet | Key Vault + **hallitut identiteetit** (ei yhteysmerkkijonoja koodissa) |
| Tunnistautuminen | Entra ID (henkilökunta); oma majoituspassipalvelu asiakkaille (tai Entra External ID, jos asiakastilejä joskus tarvitaan) |
| Reaaliaika (tulevaisuus) | Azure Web PubSub tai SignalR Service |
| Valvonta ja tietoturva | App Insights, Log Analytics, Defender for Cloud, Microsoft Sentinel |
| Laitteet (valinnainen) | Intune |
| IaC / CI-CD | Bicep tai Terraform; GitHub Actions tai Azure DevOps OIDC-federoinnilla Azureen |

**Karkea kuukausikustannus (sisäinen mittakaava, alle 500 päivittäistä pelaajaa):**
- Esituotettu: noin 150–400 €/kk (tietokanta, Front Door, Container Apps, pieni tekoälykulu sisällöntuotannosta).
- Reaaliaikainen tekoäly: lisäksi noin 100–1 000+ €/kk pelaajamäärästä, vuoroista ja mallista riippuen (käytä pieniä malleja ja välimuistia).

Nämä ovat suuruusluokka-arvioita; tarkista ne Azure Pricing Calculatorilla.

---

## 6. Ylläpitosuunnitelma 2: Paikallinen ympäristö (on-prem)

### 6.1 Topologia

```mermaid
flowchart TB
  subgraph Internet
    APP[Mobiilisovellukset<br/>asiakas-Wi-Fi tai 4G]
    APNS[APNs / FCM<br/>vain push-ilmoitukset, valinnainen]
  end

  subgraph DMZ
    FW[Palomuuri]
    RP[Käänteinen välityspalvelin + WAF<br/>Traefik/NGINX + Coraza/ModSecurity<br/>TLS-päätepiste, pyyntörajoitus]
  end

  subgraph Internal["Sisäverkko (segmentoidut VLANit)"]
    subgraph K8S["Kubernetes-klusteri (RKE2 / k3s / OpenShift)<br/>vähintään 3 solmua"]
      SVC[game-api, content-api, ai-gateway,<br/>auth, workers, hallintaportaali]
      KC[Keycloak<br/>henkilökunnan SSO AD/LDAP:n kautta + MFA]
    end
    PG[(PostgreSQL + PostGIS<br/>Patroni HA)]
    MINIO[(MinIO<br/>S3-yhteensopiva tallennus)]
    VALKEY[(Valkey / Redis)]
    MQ[[RabbitMQ tai NATS]]
    VAULT[OpenBao / HashiCorp Vault]
    subgraph GPU["GPU-palvelin (vain reaaliaikaiselle tai paikalliselle tekoälylle)"]
      VLLM[vLLM / Ollama<br/>avoimen painon LLM]
      SD[Kuvagenerointi<br/>FLUX / SDXL]
      GUARD[Llama Guard<br/>moderointi]
    end
    OBS[Prometheus + Grafana + Loki<br/>Wazuh SIEM]
    BKP[Salatut varmuuskopiot toiseen sijaintiin]
  end

  APP --> FW --> RP --> SVC
  SVC --> PG & MINIO & VALKEY & MQ & VAULT & VLLM & GUARD
  SVC -.-> APNS
  SVC -.-> OBS
  PG & MINIO -.-> BKP
```

### 6.2 Komponenttivastaavuudet (Azure vs on-prem)

| Azure | On-prem-vastine |
|---|---|
| Container Apps | Kubernetes (RKE2/k3s/OpenShift) tai pienessä mittakaavassa Docker Swarm |
| Front Door + WAF | Palomuuri + Traefik/NGINX + Coraza/ModSecurity (OWASP CRS) |
| API Management | Kong / APISIX / Traefik-väliohjelmistot |
| PostgreSQL Flexible | PostgreSQL + PostGIS ja Patroni (HA) |
| Blob + CDN | MinIO (+ NGINX-välimuisti); CDN valinnainen yhdessä toimipisteessä |
| Service Bus | RabbitMQ tai NATS JetStream |
| Redis | Valkey |
| Key Vault | OpenBao / HashiCorp Vault (+ valinnainen HSM) |
| Entra ID | Keycloak (federoitu paikalliseen AD:hen) |
| Azure OpenAI | vLLM/Ollama ja avoimen painon mallit (esim. Llama, Mistral, Qwen; tarkista lisenssiehdot) |
| Content Safety | Llama Guard / ShieldGemma + sääntöpohjaiset suodattimet |
| Web PubSub | Itse ylläpidetty SignalR, Socket.IO tai Nakama/Colyseus |
| Monitor/Sentinel | Prometheus, Grafana, Loki, Wazuh |
| Karttatiilet | Itse ylläpidetyt PMTiles/OpenMapTiles (sama molemmissa suunnitelmissa) |

### 6.3 On-prem-tekoälyn mitoitus (suuntaa antava)

| Käyttö | Malliluokka | Laitteisto |
|---|---|---|
| Vain esituotettu sisällöntuotanto | 8–14B instruct-malli | 1x 24–48 Gt:n GPU-työasema (eräajot, ei palvelutasovaatimusta) |
| Reaaliaikaiset hahmot, noin 20–50 samanaikaista pelaajaa | 8–14B, kvantisoitu, vLLM | 1x 48 Gt:n konesalitason GPU (esim. L40S / RTX 6000 Ada) |
| Korkeampi laatu tai enemmän käyttäjiä | 30–70B | 2–4x 80 Gt:n GPU:ta; yleensä ei kustannustehokas tässä mittakaavassa |

### 6.4 Hybridiylläpito (usein paras tasapaino)

Pidä **kaikki pelaajadata ja rajapinnat paikallisesti**, mutta käytä **Azure OpenAI:ta (EU Data Zone) vain sisällöntuotantoputkessa** esituotettua sisältöä varten. Pelaajadata ei koskaan poistu kohteesta, eikä GPU-laitteita tarvitse hankkia.

### 6.5 On-prem-huomiot

- **Saavutettavuus:** 4G-yhteydellä pelaavat asiakkaat tarvitsevat julkisen päätepisteen DMZ:n kautta. Vaihtoehtoisesti peli voidaan rajata **asiakas-Wi-Fiin** (vain sisäinen DNS), mikä pienentää hyökkäyspintaa merkittävästi, mutta Wi-Fin kantaman ulkopuolella ei voi pelata.
- **Push-ilmoitukset** kulkevat aina Applen ja Googlen kautta (APNs/FCM). Älä lähetä ilmoituksissa sisältöä tai henkilötietoja, vain "uusi luku odottaa" -tyyppisiä viestejä.
- **Ylläpitotaakka:** päivitykset, varmuuskopiot, varmenteet, valvonta, korkea käytettävyys ja häiriötilanteiden hallinta ovat oman tiimin vastuulla. Varaa näihin resurssit.
- **Sähkö ja fyysinen turvallisuus** palvelinhuoneessa sekä UPS.

### 6.6 Azure vs on-prem

| Kriteeri | Azure | On-prem | Hybridi |
|---|---|---|---|
| Aika ensimmäiseen julkaisuun | Nopea | Hidas (laitteet, asennus) | Keskitaso |
| Alkuinvestointi | Pieni | Suuri (palvelimet, GPU:t) | Keskitaso |
| Käyttökustannus pienessä mittakaavassa | Pieni | Laitteet + henkilöstön aika | Pieni–keskitaso |
| Datan suvereniteetti | EU-alue, sopimuspohjainen | Täysi fyysinen hallinta | Pelaajadata paikallisesti |
| Tietoturvaoperaatiot | Jaettu (Microsoft hoitaa alustan) | Täysin omalla vastuulla | Pääosin omalla vastuulla |
| Reaaliaikainen tekoäly | Helppo, käytön mukaan laskutettava | Vaatii GPU-investoinnin | Azure OpenAI:n kautta (ei henkilötietoja) |
| Skaalautuvuus moninpelille | Joustava | Kiinteä kapasiteetti | Kiinteä kapasiteetti |

---

## 7. Tietoturva- ja tietosuojakontrollit

### 7.1 Tietoinventaario

| Tieto | Sijainti | Säilytysaika | Luokitus |
|---|---|---|---|
| Raaka GPS-sijainti | Vain laitteella | Muistissa pelin ajan | **Ei koskaan lähetetä** |
| Tarinan edistymistapahtumat (`playerId`, `nodeId`, aikaleima) | Tietokanta | Majoitus + N päivää | Pseudonyymi |
| Majoituspassikoodin ja `playerId`:n yhteys | Tietokanta (auth-skeema) | Vanhenemiseen asti | Pseudonyymi |
| Laitteen attestointitulos | Tilapäinen | Ei tallenneta | Tekninen |
| Henkilökunnan tilit | Identiteettipalvelu | Työsuhteen ajan | Henkilötieto (minimaalinen) |
| Tekoälyn kehote- ja vastauslokit | Lokivarasto | 30 päivää | Suunniteltu ilman henkilötietoja |
| Sovelluksen telemetria ja kaatumisraportit | Valvonta | 30–90 päivää | Siivottu, IP-osoitteita ei tallenneta |

**Ei yhteyttä PMS-järjestelmään (majoituksen hallintajärjestelmä):** peli ei saa asiakkaiden nimiä, huonenumeroita eikä varaustunnuksia. Vastaanotto antaa vain kertakäyttöisen koodin.

### 7.2 Kontrollit kerroksittain

| Kerros | Kontrollit |
|---|---|
| Mobiili | OWASP **MASVS L1** (L2 AR-sovellukselle), Keychain/Keystore, varmenteen kiinnitys, ei salaisuuksia sovelluspaketissa, App Attest / Play Integrity, koodin hämärtäminen, root/jailbreak-tunnistus (pehmeä), sijaintilupa vain "käytön aikana", turvallisuusvaroitukset (liikenne, vesistöt) |
| API | OAuth 2.0 + PKCE, lyhytikäiset JWT:t, pyyntörajoitukset per pelaaja/laite/IP, tiukka JSON-skeemavalidointi, OWASP **API Security Top 10** |
| Sisältö | Allekirjoitetut tarinapaketit (Ed25519), jotka tarkistetaan laitteella; allekirjoitetut, vanhenevat media-URL:t |
| Tekoäly | Vakiopohjaiset kehotteet, ei henkilötietoja, vastausten skeemavalidointi, moderointi (syöte ja vastaus), tarinagraafin rajoitteet, budjetit, hätäkatkaisin, OWASP **Top 10 for LLM Applications** |
| Data | Salaus levossa (AES-256) ja siirrossa (TLS 1.3), vain yksityiset verkkoyhteydet, vähimpien oikeuksien tietokantaroolit, rivitason suojaus, automaattiset TTL-poistotyöt |
| Salaisuudet | Key Vault / OpenBao, hallitut tai työkuormaidentiteetit, kierrätys |
| Operointi | Keskitetty lokitus henkilötietojen siivouksella, hälytykset, muuttumattomat varmuuskopiot, dokumentoitu häiriötilanteiden hallinta, vuosittainen penetraatiotestaus |
| Kehitysprosessi (SDLC) | Uhkamallinnus (STRIDE) ominaisuuksittain, haarojen suojaus, koodikatselmointi, SAST (CodeQL), SCA (Dependabot/Renovate), salaisuuksien skannaus, konttikuvien skannaus (Trivy), SBOM, allekirjoitetut buildit, IaC-politiikkatarkistukset (Checkov) |

### 7.3 GDPR-tarkistuslista

- [ ] Tietosuojan vaikutustenarviointi (DPIA) (sijaintiin perustuva käsittely, mahdollisesti alaikäisiä)
- [ ] Tietosuojaseloste sovelluksessa ja vastaanotossa, selkokielisenä ja useilla kielillä
- [ ] Käsittelyperuste dokumentoitu (suostumus sijainnille; oikeutettu etu pelaamiselle)
- [ ] Rekisteröidyn oikeudet: "poista tietoni" sovelluksessa (poistaa `playerId`:n perusteella)
- [ ] Käsittelijäsopimukset (Microsoftin DPA / ylläpitotoimittajat)
- [ ] Seloste käsittelytoimista
- [ ] Säilytysaikojen poistotyöt toteutettu ja testattu

---

## 8. Valmius moninpelille (tulevaisuus)

Nyt tehtävät suunnitteluratkaisut, jotka helpottavat moninpelin lisäämistä myöhemmin:

1. **Tapahtumapohjainen edistyminen:** sovellus lähettää `NodeCompleted`-, `ChoiceMade`- ja `ItemCollected`-tapahtumia, ja palvelin on auktoriteetti.
2. **Ryhmäkäsite alusta asti:** `playerId` kuuluu valinnaiseen `partyId`-ryhmään (perhe- tai ryhmäkoodi).
3. **Vain aluetason läsnäolo:** muut pelaajat näkyvät muodossa "joku on Metsä-alueella", **ei koskaan** tarkkoina koordinaatteina. Läsnäolon näyttäminen on vapaaehtoista.
4. **Reaaliaikakeskus erillisenä palveluna** (Web PubSub/SignalR, tai on-prem Nakama/Colyseus), jotta sen voi lisätä koskematta ydinrajapintoihin.
5. **Jaettu maailman tila** (esim. "kylän" pulma, jonka kaikki viikon asiakkaat ratkaisevat yhdessä) tallennetaan tarinapaketin version mukaan.
6. **Ei vapaata tekstikeskustelua** pelaajien välillä alussa (alaikäiset, moderointi). Käytä sen sijaan valmiita hymiöitä tai viestejä.

---

## 9. Suositeltu etenemispolku

| Vaihe | Sovellus | Tekoäly | Ylläpito | Tavoite |
|---|---|---|---|---|
| **0: PoC** (4–6 vk) | 2D (Flutter + MapLibre) | Esituotettu | Azure (kehitystilaus) | Tarina- ja GPS-konseptin validointi henkilökunnan kanssa kohteessa |
| **1: Pilotti** (2–3 kk) | 2D | Esituotettu + versiot | Azure **tai** hybridi | Oikeat asiakkaat, majoituspassi, hallintaportaali, GDPR kunnossa |
| **2: Rikastaminen** | 2D + **AR-kohtaukset** (Unity, merkkipohjainen), joko erillisenä sovelluksena tai Flutteriin upotettuna (Unity as a Library) | Hybridi (reaaliaikainen hahmojen lisämauste valituissa solmuissa) | Sama | Immersio, uudelleenpelattavuus |
| **3: Sosiaalinen** | Molemmat | Hybridi | Reaaliaikakeskus lisätään | Ryhmäpelaaminen, yhteiset maailmantapahtumat |

**Miksi aloittaa 2D:llä ja esituotetulla sisällöllä:** se on pienin riski, nopein ja edullisin tapa, toimii täysin offline ja pitää tietosuojatilanteen selkeimpänä. Kaikki myöhemmät vaihtoehdot (AR, reaaliaikainen tekoäly, on-prem, moninpeli) liittyvät samaan taustajärjestelmään ja tarinapakettiformaattiin ilman uudelleenkirjoitusta.

---

## 10. Ehdotettu repositoriorakenne

```
geostory/
├─ apps/
│  ├─ mobile_2d/          # Flutter-sovellus
│  ├─ mobile-ar/          # Unity-projekti
│  └─ admin-portal/       # React/Next.js-sisällöntuotantoportaali
├─ services/
│  ├─ scene_api/          # POC-taustapalvelu (kehittyy ai-gatewayksi)
│  ├─ game-api/
│  ├─ content-api/
│  ├─ auth-staypass/
│  ├─ ai-gateway/
│  └─ workers/            # generointityöt, säilytys/siivous
├─ packages/
│  └─ story-schema/       # Yhteinen JSON-skeema ja validaattorit
├─ infra/
│  ├─ azure/              # Bicep/Terraform
│  └─ onprem/             # Helm-kaaviot / Kustomize
└─ docs/
   ├─ architecture.md
   ├─ threat-model.md
   └─ dpia.md
```

---

## 11. Avoimet kysymykset

1. Ovatko pelaajat asiakkaita, henkilökuntaa vai molempia? Onko mukana lapsia?
2. Pelialueen koko ja tyyppi (sisätiloja? järviä, metsiä, teitä?)
3. Tarvittavat kielet (FI/SV/EN/...)?
4. Käyttävätkö asiakkaat omia puhelimiaan, lainalaitteita vai molempia?
5. Nykyinen infrastruktuuri: Microsoft 365 / Entra ID? Palvelinhuone ja IT-henkilöstö on-prem-vaihtoehtoa varten?
6. Kuka kirjoittaa tarinat: oma henkilökunta, ulkopuolinen toimisto vai pääosin tekoäly ihmisen tarkistamana?
7. Tarvitaanko integraatiota varausjärjestelmään (PMS)? Suositus: vältä, tai käytä vain yksisuuntaista integraatiota (koodien luonti).
