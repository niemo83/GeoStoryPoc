// Fixed prompt template (versioned). Only validated, rounded values and items from the
// fixed SETTINGS list are interpolated; no user text enters the prompt.
// Changing the template or the list means bumping PROMPT_VERSION so generated packs stay auditable.
export const PROMPT_VERSION = "scene-v2";

// Story settings, all family-friendly and generic (no real places or brands).
// The id is returned to the app so it can draw matching scenery; the description goes into the prompt.
export const SETTINGS = [
  { id: "lakeside_village", description: "a mysterious lakeside village" },
  { id: "pine_forest", description: "a quiet pine forest with winding trails" },
  { id: "stone_harbour", description: "an old stone harbour with small fishing boats" },
  { id: "windmill_meadow", description: "a sunny meadow with a creaky windmill" },
  { id: "lookout_hill", description: "a hilltop with an old lookout tower" },
  { id: "village_square", description: "a cosy village square with a clock tower" },
];

// Picks the setting for a rounded position. The same square always gets the same
// setting, and squares next to each other (north or east) always get different ones.
export function settingFor(lat, lon) {
  const latCell = Math.round(lat * 1000);
  const lonCell = Math.round(lon * 1000);
  const index = (((latCell * 5 + lonCell) % SETTINGS.length) + SETTINGS.length) % SETTINGS.length;
  return SETTINGS[index];
}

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
      content: `Theme: ${settingFor(lat, lon).description}.
Time of day: ${timeOfDay}.
Area code: ${lat},${lon}.
Write the scene.`,
    },
  ];
}
