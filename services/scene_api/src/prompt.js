// Fixed prompt template (versioned). Only validated, rounded values are interpolated.
// Changing the template means bumping PROMPT_VERSION so generated packs stay auditable.
export const PROMPT_VERSION = "scene-v1";

export function buildMessages({ lat, lon, lang, timeOfDay }) {
  return [
    {
      role: "system",
      content: `You write short scenes for a family-friendly story game.
Output ONLY JSON: {"title": string, "text": string, "mood": string}.
"text" has 2-4 sentences, max 60 words, in language "${lang}".
Never mention real people, brands, or addresses. No violence or scary content.`,
    },
    {
      role: "user",
      content: `Theme: a mysterious lakeside village.
Time of day: ${timeOfDay}.
Area code: ${lat},${lon}.
Write the scene.`,
    },
  ];
}
