import { buildMessages, settingFor } from "./prompt.js";
import { validateScene } from "./validate.js";
import { findSafetyViolation } from "./guardrails.js";
import { fallbackScene } from "./fallback.js";

// Adds the setting id so the app can draw matching scenery. It comes from the rounded
// position, not from the AI, so it is also present on cached and fallback scenes.
const withSetting = (scene, request) => ({
  ...scene,
  setting: settingFor(request.lat, request.lon).id,
});

// Returns a scene for a validated, rounded request. The AI output is never trusted:
// output that fails the schema, breaks the content rules or comes from a failed AI call
// falls back to a fixed scene.
export function createSceneService({ generate, cache, logger }) {
  return async function getScene(request) {
    const key = `${request.lat},${request.lon}|${request.lang}|${request.timeOfDay}`;
    const cached = cache.get(key);
    if (cached) return { scene: withSetting(cached, request), source: "cache" };

    try {
      const scene = validateScene(await generate(buildMessages(request)));
      const rule = scene ? findSafetyViolation(scene) : null;
      if (scene && !rule) {
        cache.set(key, scene);
        return { scene: withSetting(scene, request), source: "ai" };
      }
      logger.warn("ai_output_rejected", { reason: scene ? rule : "schema" });
    } catch (error) {
      logger.warn("ai_call_failed", { reason: error.code ?? "unknown" });
    }

    // Fallbacks are not cached, so the next request can try the AI again.
    return { scene: withSetting(fallbackScene(request.lang), request), source: "fallback" };
  };
}
