# GeoStory: review of a generated-world suggestion for Unity

**Status:** evaluation only. Nothing is decided, built or planned in detail. Written 2 December 2026.

**Source:** an AI assistant's answer to a generic prompt about building an Android AR app with AR Foundation and the ARCore Geospatial API. It was not written for GeoStory and the project owner has not approved it. It is recorded here so it can be found later.

## 1. What was suggested

Four C# components:

1. **MapDataFetcher:** queries the OpenStreetMap Overpass API for parks, buildings, water and roads within 500 m of a GPS coordinate.
2. **ZoneManager:** divides the area into 200 m × 200 m grid cells, checks whether 3D assets for a cell exist in `Application.persistentDataPath`, and queues missing cells for pre-loading.
3. **AssetGenerator:** an interface, mocked for now, to a 3D generation service (Meshy or Tripo). It takes map tags, downloads `.glb` models and saves them by grid ID.
4. **GeospatialSpawner:** converts GPS coordinates to ARCore Geospatial anchors and places the cached models when the user enters a zone.

The stated aim is to call external APIs only once per uncached grid cell, to limit cost.

## 2. Verdict

**Not adoptable as written.** Two ideas are worth keeping for later:
- the grid cache that fetches only what is missing;
- generation behind a mocked interface, run by the backend.

Everything that runs on the phone and talks to outside services conflicts with the rules in [AGENTS.md](../../AGENTS.md).

## 3. What fits

- **Grid cells, fetch only what is uncached.** This matches the rules to cache by rounded location and to set cost limits (AGENTS.md section 6). It belongs in the backend.
- **A mocked generator interface.** This matches the testing rule: fake AI responses in tests, never a real service (section 5).
- **ARCore Geospatial for anchoring.** The right kind of tool for phase 4 (AR), once the camera review in the [Unity plan](GeoStory-Unity-Plan.md), section 6, is done.
- **A local cache in `persistentDataPath`.** Fine in principle, as long as it holds only generated models and no personal data.

## 4. What conflicts

| Part of the suggestion | Rule it breaks | Why | Better version |
|---|---|---|---|
| The phone queries Overpass with its coordinates | Section 2, rule 1: raw GPS never leaves the device; only 3-decimal coordinates go to the backend. Section 10: a new external service needs approval. | Sends location straight to a third party. Public Overpass servers have usage limits and no service guarantee. | The backend proxies and caches the query. |
| The phone calls Meshy or Tripo | Section 2, rule 7: the AI is never called from the app. Section 9: no paid cloud APIs without approval for the cost. Section 10: a new AI provider needs approval. | Keys and cost would sit in the app, and the output would not be validated. | A backend generation job, with fixed prompt templates and validated output (rule 8). The architecture plan already has `workers/` for generation jobs. |
| OSM tags go into a generation prompt | Section 2, rule 2: no personal data in prompts. Rule 10 and section 6: family-friendly content, with no real places, brands or addresses. | OSM names can include real businesses, people and addresses. | A tag allow-list, with names and addresses removed. |
| ARCore Geospatial in the app | Section 10: a new SDK or service needs approval. Rule 3: no secrets in the app. Unity plan, section 6: camera review before phase 4. | Localisation uses camera imagery sent to Google. Its API key would sit in the app. | Decide in phase 4, after the privacy review. |
| Real-world layouts from map data | A product decision for the owner. | It reproduces real surroundings. For an accommodation business it could make a guest's whereabouts easier to guess. The current game uses fixed `setting` scenes. | The owner decides whether real-world layouts are wanted at all. |

**Licences to check if this is ever built:**
- OpenStreetMap data is under the ODbL, which requires attribution.
- Each generation service's output terms.
- The ARCore and Overpass terms of use.

## 5. Relevance

- **Now:** none. Phase 2 of the Unity plan uses fixed settings from the scene API.
- **Phase 3, walk mode:** only if real-world layouts are wanted.
- **Phase 4, AR:** ARCore is the likely tool, after the camera privacy review.

## 6. Questions for the owner, when this is planned

1. Do you want real-world layouts from map data at all?
2. If yes, which generation service may be used, and who pays for it?
3. Is ARCore Geospatial acceptable, given that it uses camera imagery sent to Google?

## 7. Related documents

- [Unity plan](GeoStory-Unity-Plan.md)
- [Unity spike findings](GeoStory-Unity-Spike-Findings.md)
- [Architecture plan](GeoStory-Architecture.md)
- [AGENTS.md](../../AGENTS.md)
