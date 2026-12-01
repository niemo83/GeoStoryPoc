import { buildMessages } from "./prompt.js";
import { validateScene } from "./validate.js";
import { findSafetyViolation } from "./guardrails.js";
import { fallbackScene } from "./fallback.js";

// Returns a scene for a validated, rounded request. The AI output is never trusted:
// output that fails the schema, breaks the content rules or comes from a failed AI call
// falls back to a fixed scene.
export function createSceneService({ generate, cache, logger }) {
  return async function getScene(request) {
    const key = `${request.lat},${request.lon}|${request.lang}|${request.timeOfDay}`;
    const cached = cache.get(key);
    if (cached) return { scene: cached, source: "cache" };

    try {
      const scene = validateScene(await generate(buildMessages(request)));
      const rule = scene ? findSafetyViolation(scene) : null;
      if (scene && !rule) {
        cache.set(key, scene);
        return { scene, source: "ai" };
      }
      logger.warn("ai_output_rejected", { reason: scene ? rule : "schema" });
    } catch (error) {
      logger.warn("ai_call_failed", { reason: error.code ?? "unknown" });
    }

    // Fallbacks are not cached, so the next request can try the AI again.
    return { scene: fallbackScene(request.lang), source: "fallback" };
  };
}
