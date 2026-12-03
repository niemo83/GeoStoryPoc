# GeoStory: release host options for the scene API

**Status:** proposal for the owner's decision, written 3 December 2026. Nothing here is decided. The full hosting designs are in the [architecture plan](../Architecture/GeoStory-Architecture.md), sections 5 (Azure), 6 (on-premises) and 6.4 (hybrid). This note applies them to what exists today: the Unity app and the scene API. To try the Azure option yourself, see [testing a release build against your own Azure](GeoStory-Release-Test-In-Azure.md).

## 1. What a release build needs from a host

- **HTTPS with a certificate that phones trust.** A release build accepts only `https://` addresses. A self-signed or private certificate would need installing on every phone, so plan for a certificate from a public authority.
- **A fixed address,** given to the release build when it is built (`GEOSTORY_RELEASE_SCENE_API_URL`). It is an address and not a secret.
- **Reachable from the guests' phones,** on the property's Wi-Fi, on mobile data, or both.
- **The AI key stays on the backend,** in a secret store, never in the app or in Git.
- **Logs hold events and status codes only,** never positions, and the backend's rate limit and cache stay on.
- **No personal data.** The app sends only a position rounded to about 100 m, the language and the time of day.

## 2. The three options

| | **Azure** (managed) | **On-premises** | **Hybrid** |
|---|---|---|---|
| What it is | Azure Container Apps in an EU region (Sweden Central, North Europe or West Europe), HTTPS from Azure | A server at the customer's site behind a firewall and a reverse proxy that handles TLS | The scene API on the premises, with the AI called from the cloud (EU data zone) |
| Time to first release | Fast | Slow: hardware, network, certificates | Medium |
| Upfront cost | Low | High for the full platform. Much lower for the scene API alone, because it is one small service (my estimate; the architecture plan sizes on-premises for the whole platform) | Medium |
| Running cost at small scale | Low, scales to zero when idle | Hardware plus staff time | Low to medium |
| Data sovereignty | EU region, contractual | Full physical control | Player data stays on the premises |
| Who runs security | Shared: Microsoft runs the platform, you run the app | Fully the customer's: patches, backups, certificates, monitoring | Mostly the customer's |
| Reaching guests | Public by default | Needs a public endpoint through the firewall for guests on mobile data. Limiting the game to the guest Wi-Fi reduces exposure but means no play outside it | Same as on-premises |
| The AI | Cloud AI, easy, pay per use | A cloud AI called from the backend (only a rounded square, language and time of day leave the site), or local GPUs for a fully on-site setup | Cloud AI, called without any personal data |
| Capacity for many players | Elastic | Fixed | Fixed |

## 3. Points to settle for each

**Azure**
- The region (proposed: Sweden Central, which fits the EU data residency rule; Azure has no region in Finland).
- The AI provider. The backend today reads an OpenAI-style key. Azure OpenAI with an EU data zone is the architecture plan's suggestion. Changing provider is a separate decision.
- Who owns the Azure subscription and pays for it.

**On-premises**
- **The certificate.** The public name must have a certificate from a public authority. That works even when the game is limited to the guest Wi-Fi, as long as the customer's IT can obtain the certificate for a public name that points at the internal server (to be confirmed with them).
- **Operations.** Who patches, backs up, renews certificates and answers an incident, and what happens when the server is down. The architecture plan says to budget for this.
- **The AI.** Whether a cloud AI may be called from the site, or whether the customer wants local GPUs (architecture plan, section 6.3).
- **Power and physical security** of the server room.

**Hybrid**
- Both lists above, applied to the parts they cover.

## 4. What stays the same either way

The app, the address built into the release build, HTTPS only, the backend's validation, rate limit and fallback scene, and the privacy rules in AGENTS.md section 2. Moving between hosts means building a new release with a new address. It does not change the app's behaviour.

## 5. Suggestion for now

Use **Azure** for the test and for a first release: it is the fastest and cheapest to start, and the architecture plan already describes it. Keep **on-premises** as the alternative to offer when a customer needs data to stay on their own premises, and **hybrid** when they want that without buying GPUs. The decisions the owner still has to make are the region, the AI provider, who runs and pays for the host, and, for on-premises, the certificate and operations questions above.
