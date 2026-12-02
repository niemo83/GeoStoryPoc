# GeoStory: Architecture Plan

AI-generated, story-based, GPS-driven mobile game for iOS and Android.

| | |
|---|---|
| Version | 0.2 (draft) |
| Scope | Internal use by an accommodation business (no monetization) |
| Future | Multiplayer-ready |

---

## 0. Assumptions (please correct if wrong)

| # | Assumption | Impact if different |
|---|---|---|
| A1 | Players are **guests** (and possibly staff) at the property, using their own phones | If players use company devices only, distribution and identity get simpler (MDM) |
| A2 | The play area is **bounded**: the property and its immediate surroundings (a few km²) | A small area makes pre-generation, offline play and on-prem hosting very feasible |
| A3 | Guests should **not need to create accounts** or give personal data | Drives the anonymous "stay pass" identity model (§3.3) |
| A4 | Some players may be **minors** | Content safety rating must be family-friendly; no free-text chat with AI at first |
| A5 | Data residency: **EU (Finland/Sweden)** | Azure region choice: Sweden Central / North Europe / West Europe |

---

## 1. Architecture principles

1. **Location stays on the device.** Geofences are evaluated on the phone. The server only learns that a player completed story node X, never their coordinates.
2. **Anonymous by default.** Players are identified only by a random pseudonymous ID that is bound to a stay and expires after it.
3. **One backend, two clients.** The 2D and 3D/AR apps share the same APIs, story format and content packs.
4. **Story canon is deterministic.** AI fills in content, but a versioned **story graph** controls the plot. This works for both pre-generated and real-time AI.
5. **Offline first.** Story packs are downloaded once, and the game keeps working on weak Wi-Fi or 4G.
6. **Server-authoritative progress.** This makes multiplayer a later extension rather than a rewrite.
7. **Hosting-agnostic.** Containers, PostgreSQL and S3-compatible storage run on Azure **or** on-prem.

---

## 2. Logical architecture (shared by all variants)

```mermaid
flowchart LR
  subgraph Device["Mobile device"]
    UI[Game UI]
    SE[Story engine<br/>client runtime]
    GEO[Geofence / location engine]
    PACK[(Encrypted local<br/>story pack cache)]
    UI --> SE --> PACK
    GEO --> SE
  end

  subgraph Edge["Edge"]
    WAF[WAF + rate limiting]
    GW[API gateway<br/>JWT validation]
  end

  subgraph Core["Backend services"]
    AUTH[Identity<br/>stay-pass + staff SSO]
    GAME[Game API<br/>progress, inventory]
    CONTENT[Content API<br/>story packs, assets]
    AIGW[AI gateway<br/>prompts, safety, budgets]
    RT[Realtime hub<br/>future multiplayer]
    ADMIN[Admin / authoring portal]
  end

  subgraph Data["Data"]
    DB[(PostgreSQL + PostGIS)]
    OBJ[(Object storage + CDN)]
    Q[[Message queue]]
    CACHE[(Redis / Valkey)]
  end

  subgraph AI["AI services"]
    LLM[LLM]
    IMG[Image / 3D gen]
    SAFE[Content safety]
  end

  Device -->|TLS 1.3, pinned| WAF --> GW
  GW --> AUTH & GAME & CONTENT & AIGW & RT
  ADMIN --> CONTENT & AIGW
  GAME --> DB & CACHE
  CONTENT --> DB & OBJ
  AIGW --> Q --> LLM & IMG
  AIGW --> SAFE
  AIGW --> CACHE
```

### 2.1 Components

| Component | Responsibility | Holds personal data? |
|---|---|---|
| Story engine (client) | Runs the story graph, evaluates triggers (geofence, time, item, choice) | No (local only) |
| Geofence engine (client) | Native region monitoring and distance checks against POIs from the story pack | Location, **never leaves the device** |
| Identity | Issues anonymous stay-pass tokens to guests; SSO for staff | Minimal (staff work email only) |
| Game API | Saves progress events, inventory and choices | Pseudonymous ID only |
| Content API | Serves signed, versioned story packs and assets | No |
| AI gateway | The only component allowed to call AI. Handles templated prompts, safety filtering, caching, cost limits and audit | No (prompts contain no player identifiers) |
| Admin portal | Story authoring, AI generation, human review and publishing, POI placement on map | Staff only |
| Realtime hub | Not used in v1. Later used for multiplayer presence, shared events and co-op puzzles | Pseudonymous ID only |

### 2.2 Story format (shared by 2D and AR)

Story content is a versioned JSON **story pack**, signed by the backend so the client can verify it:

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

Alternatives to a custom schema: **Ink** (runtimes for C# and JavaScript) or **Yarn Spinner** (Unity). A custom JSON schema is recommended because it works the same in Flutter and Unity and keeps AI output easy to validate.

---

## 3. Client options

### 3.1 Option A: 2D map client

| Layer | Choice | Why |
|---|---|---|
| Framework | **Flutter** (alternative: React Native + Expo) | One codebase, strong performance, good map SDKs |
| Map | **MapLibre GL** with self-hosted vector tiles (**Protomaps PMTiles** or OpenMapTiles) | No 3rd-party map tracking, works on-prem, custom fantasy styling |
| Location | `geolocator` plus native geofencing (CLLocationManager / GeofencingClient) | Battery-efficient region monitoring |
| Storage | Encrypted SQLite (sqlcipher) + `flutter_secure_storage` | Keychain/Keystore-backed tokens |
| Audio/visuals | Lottie/Rive animations, AI-generated 2D art | Light assets, quick to generate |

Strengths: fastest to build, works on almost any phone, low battery use, easy accessibility.
Weaknesses: less immersive.

### 3.2 Option B: 3D/AR client

| Layer | Choice | Why |
|---|---|---|
| Engine | **Unity 6 + AR Foundation** (ARKit/ARCore) | Industry standard; one codebase for both platforms |
| Map view | Unity map layer (e.g. Mapbox/MapLibre for Unity, or a custom 3D terrain from OSM data) | 3D overworld between AR scenes |
| AR anchoring | See the table below | |
| Assets | glTF/GLB via Addressables from the CDN | Streamed, cached, versioned |
| Storage | Encrypted local files; tokens via a native Keychain/Keystore plugin | |

**AR anchoring options (privacy trade-off):**

| Method | Accuracy | Privacy | Works on-prem |
|---|---|---|---|
| GPS + compass anchoring | 3–10 m | Excellent (on-device) | Yes |
| **Image/QR markers** placed at the property | cm-level | Excellent | Yes |
| ARCore Geospatial API / VPS (Google) | sub-meter | Camera-derived data sent to Google, so a DPIA is needed | No |
| Niantic Lightship VPS | sub-meter | 3rd-party processing | No |

**Recommendation:** use **GPS for "you are near" plus image markers for precise AR** (for example a sign on the pier). This is private, reliable and you control it fully, and markers also work as physical story props.

Strengths: very immersive, a strong "wow" factor for guests.
Weaknesses: 2–3x the build effort, needs ARKit/ARCore-capable phones, more battery use, safety concerns (players looking at screens near water or roads).

### 3.3 Identity and distribution (both clients)

**Guests: "stay pass"**
1. At check-in, reception prints or shows a **QR code** containing a one-time code. It is generated by the admin portal and is **not** linked to the guest's name in the game system.
2. The app exchanges the code for a pseudonymous `playerId` plus short-lived tokens (OAuth 2.0 device-style flow with PKCE, access token around 15 min, refresh token valid until checkout).
3. The token is bound to the device using App Attest / Play Integrity.
4. Automatic deletion happens **N days after checkout** (for example 7 days, configurable).
5. Optional: a family or group code lets several devices share one story (an early form of multiplayer).

**Staff:** Entra ID SSO (Azure plan) or Keycloak with AD/LDAP federation (on-prem plan), with MFA and role-based access (Author, Reviewer, Publisher, Admin).

**Distribution** (no public store listing needed):
- iOS: **Unlisted App Store distribution** (guests' own phones) or **Apple Business Manager custom app** (company devices).
- Android: **Managed Google Play private app** (company devices) or an unlisted/closed-track Play listing (guests).
- Optional loaner devices managed with **Intune** MDM.

---

## 4. AI content strategies

### 4.1 Strategy 1: Pre-generated (recommended for v1)

AI is used **at authoring time only**. Players never interact with AI directly.

```mermaid
sequenceDiagram
  actor Author as Staff author
  participant Portal as Admin portal
  participant AIGW as AI gateway
  participant LLM as LLM / image gen
  participant Safe as Content safety
  participant Store as Content store + CDN
  participant App as Mobile app

  Author->>Portal: Define story brief, POIs on map, tone, rating
  Portal->>AIGW: Generate chapter drafts (templated prompt + story bible)
  AIGW->>LLM: Structured-output request (JSON schema)
  LLM-->>AIGW: Nodes, dialogue, quest text, image prompts
  AIGW->>Safe: Moderate text + images
  AIGW-->>Portal: Draft story pack
  Author->>Portal: Edit, review, approve (4-eyes)
  Portal->>Store: Publish signed, versioned pack
  App->>Store: Download pack (delta update), play offline
```

| Pros | Cons |
|---|---|
| Zero runtime AI risk (hallucination, prompt injection, unsafe output) | Less "alive", since dialogue is fixed |
| Predictable, low cost (pay only when authoring) | Content refresh needs an authoring cycle |
| Works offline and fast | |
| Easiest GDPR story, since no player data touches AI | |
| On-prem is trivial (AI can even be a cloud API used only by staff) | |

Variety without real-time AI: generate **several variants per node** (for example 3–5 dialogue variants, weather/time-of-day variants, seasonal chapters) and pick one at random on the device.

### 4.2 Strategy 2: Real-time AI

AI generates content **during play**, for example a conversational NPC or adaptive hints, within the limits of the story graph.

```mermaid
sequenceDiagram
  participant App as Mobile app
  participant GW as API gateway
  participant AIGW as AI gateway
  participant Cache as Cache
  participant LLM as LLM
  participant Safe as Content safety

  App->>GW: POST /npc/turn {nodeId, choiceId | presetQuestionId}
  GW->>AIGW: Validated request (playerId pseudonymous)
  AIGW->>Cache: Lookup (nodeId + state hash)
  alt cache hit
    Cache-->>AIGW: Cached line
  else miss
    AIGW->>LLM: System prompt (persona + story bible + node canon), no PII
    LLM-->>AIGW: Streamed JSON {line, emotion, allowedNext}
    AIGW->>Safe: Moderate output
  end
  AIGW-->>App: SSE stream, validate allowedNext is in the story graph
  Note over App: On timeout or failure, fall back to pre-generated line
```

Guardrails (required):
- **The story graph is the source of truth.** The LLM may only choose among `allowedNext` nodes, so it can't break the plot.
- **Input control.** Start with **preset choices only**. Free-text input comes later, if ever, with input moderation and prompt-injection shields (Azure Prompt Shields / Llama Guard).
- **No PII in prompts.** Player names and locations are never sent; only node and state IDs are.
- **Budgets.** Set limits for tokens per turn, turns per node, cost per day, and a global kill switch.
- **Latency.** Target under 2 s to first token: stream responses, use small fast models, cache aggressively.
- **Fallback.** Every AI node has a pre-generated fallback, so the game never blocks.
- **Logging.** Prompts and responses are logged for safety review with pseudonymous IDs only, and retained for a short period.

| Pros | Cons |
|---|---|
| Living characters, replayability | Runtime cost per player |
| Adaptive difficulty and hints | Latency and an online dependency |
| | Higher safety and moderation burden, especially with minors |
| | On-prem needs GPU capacity (§6.3) |

### 4.3 Strategy 3: Hybrid (recommended target)

Use the pre-generated **skeleton** (plot, locations, key scenes, assets) plus **real-time "flavour"** only in nodes marked `aiDynamic.enabled = true` (NPC small talk, hints, recap of "your story so far"). This is a per-node switch, so you can start fully pre-generated and turn real-time AI on gradually.

### 4.4 Comparison

| Criteria | Pre-generated | Real-time | Hybrid |
|---|---|---|---|
| Build effort | Low | High | Medium |
| Running cost | Very low | Medium–high | Low–medium |
| Safety risk | Very low | Medium | Low |
| Offline play | Yes | No | Partly |
| Immersion | Medium | High | High |
| On-prem feasibility | Easy | Needs GPUs | Moderate |

---

## 5. Hosting plan 1: Azure

```mermaid
flowchart TB
  subgraph Internet
    APP[Mobile apps]
    STAFF[Staff browser]
  end

  subgraph Azure["Azure (Sweden Central / North Europe)"]
    FD[Front Door Premium + WAF<br/>CDN for assets]
    APIM[API Management<br/>JWT, quotas, schema validation]
    subgraph VNET["VNet (private endpoints)"]
      ACA[Container Apps environment<br/>game-api, content-api, ai-gateway,<br/>auth-svc, workers]
      PG[(PostgreSQL Flexible + PostGIS)]
      REDIS[(Azure Cache for Redis)]
      SB[[Service Bus]]
      BLOB[(Blob Storage)]
      KV[Key Vault]
      AOAI[Azure OpenAI<br/>EU Data Zone]
      CS[AI Content Safety<br/>+ Prompt Shields]
      WPS[Web PubSub / SignalR<br/>future multiplayer]
    end
    SWA[Static Web Apps<br/>admin portal]
    ENTRA[Entra ID<br/>staff SSO + MFA]
    MON[App Insights + Log Analytics<br/>Defender for Cloud + Sentinel]
  end

  APP --> FD --> APIM --> ACA
  STAFF --> SWA --> APIM
  SWA -.SSO.-> ENTRA
  ACA --> PG & REDIS & SB & BLOB & KV & AOAI & CS
  FD --> BLOB
  ACA -.-> WPS
  ACA -.telemetry.-> MON
```

| Concern | Azure service |
|---|---|
| Compute | Azure Container Apps (scale-to-zero suits internal, bursty use) |
| API edge | Front Door Premium (WAF, DDoS, CDN) + API Management |
| Database | PostgreSQL Flexible Server + PostGIS, zone-redundant, private endpoint, CMK optional |
| Object storage | Blob Storage (private), served via Front Door with signed URLs |
| Queue | Service Bus (AI generation jobs) |
| Cache | Azure Cache for Redis |
| AI | Azure OpenAI (**Data Zone EU** deployment, no training on your data, abuse monitoring opt-out can be requested), Azure AI Content Safety, Prompt Shields |
| Image gen | Azure OpenAI image models (authoring time) |
| Secrets | Key Vault + **managed identities** (no connection strings in code) |
| Identity | Entra ID (staff); custom stay-pass service for guests (or Entra External ID if guest accounts are ever needed) |
| Realtime (future) | Azure Web PubSub or SignalR Service |
| Observability/Security | App Insights, Log Analytics, Defender for Cloud, Microsoft Sentinel |
| Devices (optional) | Intune |
| IaC/CI-CD | Bicep or Terraform; GitHub Actions or Azure DevOps with OIDC federation to Azure |

**Rough monthly cost (internal scale, under 500 daily players):**
- Pre-generated: about €150–400/month (DB, Front Door, Container Apps, small AI authoring spend).
- Real-time AI: add roughly €100–1,000+/month depending on players, turns and model (use small models and caching).

These are order-of-magnitude estimates; validate with the Azure Pricing Calculator.

---

## 6. Hosting plan 2: On-premises

### 6.1 Topology

```mermaid
flowchart TB
  subgraph Internet
    APP[Mobile apps<br/>guest Wi-Fi or 4G]
    APNS[APNs / FCM<br/>push only, optional]
  end

  subgraph DMZ
    FW[Firewall]
    RP[Reverse proxy + WAF<br/>Traefik/NGINX + Coraza/ModSecurity<br/>TLS termination, rate limits]
  end

  subgraph Internal["Internal network (segmented VLANs)"]
    subgraph K8S["Kubernetes cluster (RKE2 / k3s / OpenShift)<br/>3 nodes min"]
      SVC[game-api, content-api, ai-gateway,<br/>auth, workers, admin portal]
      KC[Keycloak<br/>staff SSO via AD/LDAP + MFA]
    end
    PG[(PostgreSQL + PostGIS<br/>Patroni HA)]
    MINIO[(MinIO<br/>S3-compatible storage)]
    VALKEY[(Valkey / Redis)]
    MQ[[RabbitMQ or NATS]]
    VAULT[OpenBao / HashiCorp Vault]
    subgraph GPU["GPU server (only if real-time or local AI)"]
      VLLM[vLLM / Ollama<br/>open-weight LLM]
      SD[Image gen<br/>FLUX / SDXL]
      GUARD[Llama Guard<br/>moderation]
    end
    OBS[Prometheus + Grafana + Loki<br/>Wazuh SIEM]
    BKP[Encrypted offsite backups]
  end

  APP --> FW --> RP --> SVC
  SVC --> PG & MINIO & VALKEY & MQ & VAULT & VLLM & GUARD
  SVC -.-> APNS
  SVC -.-> OBS
  PG & MINIO -.-> BKP
```

### 6.2 Component mapping (Azure to on-prem)

| Azure | On-prem equivalent |
|---|---|
| Container Apps | Kubernetes (RKE2/k3s/OpenShift) or Docker Swarm for small scale |
| Front Door + WAF | Firewall + Traefik/NGINX + Coraza/ModSecurity (OWASP CRS) |
| API Management | Kong / APISIX / Traefik middleware |
| PostgreSQL Flexible | PostgreSQL + PostGIS with Patroni (HA) |
| Blob + CDN | MinIO (+ NGINX cache); CDN optional for a single site |
| Service Bus | RabbitMQ or NATS JetStream |
| Redis | Valkey |
| Key Vault | OpenBao / HashiCorp Vault (+ HSM optional) |
| Entra ID | Keycloak (federated to on-prem AD) |
| Azure OpenAI | vLLM/Ollama serving open-weight models (e.g. Llama, Mistral, Qwen; check licence terms) |
| Content Safety | Llama Guard / ShieldGemma + rule-based filters |
| Web PubSub | Self-hosted SignalR, Socket.IO, or Nakama/Colyseus |
| Monitor/Sentinel | Prometheus, Grafana, Loki, Wazuh |
| Map tiles | Self-hosted PMTiles/OpenMapTiles (same in both plans) |

### 6.3 On-prem AI sizing (indicative)

| Use | Model class | Hardware |
|---|---|---|
| Pre-generated authoring only | 8–14B instruct model | 1x 24–48 GB GPU workstation (batch jobs, no SLA needed) |
| Real-time NPCs, about 20–50 concurrent players | 8–14B, quantized, vLLM | 1x 48 GB data-center GPU (e.g. L40S / RTX 6000 Ada) |
| Higher quality or more users | 30–70B | 2–4x 80 GB GPUs; usually not cost-effective at this scale |

### 6.4 Hybrid hosting option (often the sweet spot)

Keep **all player data and APIs on-prem**, but use **Azure OpenAI (EU Data Zone) only from the authoring pipeline** for pre-generated content. No player data ever leaves the premises, and you avoid buying GPUs.

### 6.5 On-prem considerations

- **Reachability:** guests on 4G need a public endpoint through the DMZ. Alternatively, restrict the game to the **guest Wi-Fi** (internal DNS only), which greatly reduces the attack surface but means no play outside Wi-Fi coverage.
- **Push notifications** always go through Apple and Google (APNs/FCM). Send no content or PII in push payloads, only "you have a new chapter" style messages.
- **Operations burden:** patching, backups, certificates, monitoring, HA and incident response become your team's responsibility. Budget for it.
- **Power and physical security** of the server room, and UPS.

### 6.6 Azure vs on-prem

| Criteria | Azure | On-prem | Hybrid |
|---|---|---|---|
| Time to first release | Fast | Slow (hardware, setup) | Medium |
| Upfront cost | Low | High (servers, GPUs) | Medium |
| Running cost at small scale | Low | Hardware + staff time | Low–medium |
| Data sovereignty | EU region, contractual | Full physical control | Player data on-prem |
| Security operations | Shared (Microsoft handles the platform) | Fully yours | Mostly yours |
| Real-time AI | Easy, pay-per-use | Needs GPU investment | Via Azure OpenAI (no PII) |
| Scalability for multiplayer | Elastic | Fixed capacity | Fixed capacity |

---

## 7. Security and privacy controls

### 7.1 Data inventory

| Data | Where | Retention | Classification |
|---|---|---|---|
| Raw GPS location | Device only | In memory during play | **Never transmitted** |
| Story progress events (`playerId`, `nodeId`, timestamp) | DB | Stay + N days | Pseudonymous |
| Stay-pass code to `playerId` mapping | DB (auth schema) | Until expiry | Pseudonymous |
| Device attestation result | Transient | Not stored | Technical |
| Staff accounts | IdP | Employment | Personal (minimal) |
| AI prompt and response logs | Log store | 30 days | No PII by design |
| App telemetry/crashes | Monitoring | 30–90 days | Scrubbed, no IP storage |

**Not linked to the PMS (property management system):** the game does not receive guest names, room numbers or booking IDs. Reception only hands out a one-time code.

### 7.2 Controls by layer

| Layer | Controls |
|---|---|
| Mobile | OWASP **MASVS L1** (L2 for AR client), Keychain/Keystore, cert pinning, no secrets in the binary, App Attest / Play Integrity, obfuscation, root/jailbreak detection (soft), "while in use" location only, safety warnings (traffic, water) |
| API | OAuth 2.0 + PKCE, short-lived JWTs, rate limits per player/device/IP, strict JSON schema validation, OWASP **API Security Top 10** |
| Content | Signed story packs (Ed25519) verified on the device; signed, expiring asset URLs |
| AI | Templated prompts, no PII, output schema validation, moderation (input and output), story-graph constraints, budgets, kill switch, OWASP **Top 10 for LLM Applications** |
| Data | Encryption at rest (AES-256) and in transit (TLS 1.3), private networking only, least-privilege DB roles, row-level security, automatic TTL deletion jobs |
| Secrets | Key Vault / OpenBao, managed or workload identities, rotation |
| Ops | Centralized logging with PII scrubbing, alerting, immutable backups, documented incident response, yearly pentest |
| SDLC | Threat modeling (STRIDE) per feature, branch protection, code review, SAST (CodeQL), SCA (Dependabot/Renovate), secret scanning, container image scanning (Trivy), SBOM, signed builds, IaC policy checks (Checkov) |

### 7.3 GDPR checklist

- [ ] DPIA (location-based processing, possibly minors)
- [ ] Privacy notice in the app and at reception, in plain language and multiple languages
- [ ] Lawful basis documented (consent for location; legitimate interest for gameplay)
- [ ] Data subject rights: "delete my data" in the app (deletes by `playerId`)
- [ ] Processor agreements (Microsoft DPA / hosting vendors)
- [ ] Records of processing activities
- [ ] Retention jobs implemented and tested

---

## 8. Multiplayer readiness (future)

Design choices made now that keep multiplayer easy later:

1. **Event-sourced progress:** the client sends `NodeCompleted`, `ChoiceMade` and `ItemCollected` events, and the server is authoritative.
2. **Group concept from day 1:** `playerId` belongs to an optional `partyId` (family or group code).
3. **Zone-level presence only:** other players appear as "someone is in the Forest zone", **never** at exact coordinates. Presence is opt-in.
4. **Realtime hub as a separate service** (Web PubSub/SignalR, or Nakama/Colyseus on-prem), so it can be added without touching the core APIs.
5. **Shared world state** (e.g. a "village" puzzle solved by all guests this week) is stored per story pack version.
6. **No free-text chat** between players at first (minors, moderation). Use preset emotes or messages instead.

---

## 9. Recommended path

| Phase | Client | AI | Hosting | Goal |
|---|---|---|---|---|
| **0: PoC** (4–6 wks) | 2D (Flutter + MapLibre) | Pre-generated | Azure (dev subscription) | Validate the story + GPS concept with staff on the property |
| **1: Pilot** (2–3 mo) | 2D | Pre-generated + variants | Azure **or** hybrid | Real guests, stay-pass, admin portal, GDPR done |
| **2: Enrich** | 2D + **AR scenes** (Unity, marker-based), either as a separate app or Unity-as-a-Library embedded in Flutter | Hybrid (real-time NPC flavour on selected nodes) | Same | Immersion, replayability |
| **3: Social** | Both | Hybrid | Add realtime hub | Party play, shared world events |

**Why start 2D + pre-generated:** it is the lowest risk, fastest, cheapest and fully offline-capable approach, and it keeps the cleanest privacy position. All later options (AR, real-time AI, on-prem, multiplayer) plug into the same backend and story-pack format without a rewrite.

---

## 10. Suggested repository structure

```
geostory/
├─ apps/
│  ├─ mobile_2d/          # Flutter app
│  ├─ mobile_ar/          # Unity project
│  └─ admin-portal/       # React/Next.js authoring portal
├─ services/
│  ├─ scene_api/          # POC backend (grows into ai-gateway)
│  ├─ game-api/
│  ├─ content-api/
│  ├─ auth-staypass/
│  ├─ ai-gateway/
│  └─ workers/            # generation jobs, retention/cleanup
├─ packages/
│  └─ story-schema/       # JSON Schema + validators shared by all
├─ infra/
│  ├─ azure/              # Bicep/Terraform
│  └─ onprem/             # Helm charts / Kustomize
└─ docs/
   ├─ architecture.md
   ├─ threat-model.md
   └─ dpia.md
```

---

## 11. Open questions

1. Are players guests, staff or both? Children included?
2. Size and type of the play area (indoor parts? lakes, forests, roads?)
3. Languages needed (FI/SV/EN/...)?
4. Will guests use their own phones, loaner devices, or both?
5. Existing infrastructure: Microsoft 365 / Entra ID? Server room / IT staff for on-prem?
6. Who authors stories: internal staff, an agency, or mostly AI with review?
7. Is there any need for integration with the booking system (PMS)? Recommendation: avoid it, or use one-way only (issue codes).
