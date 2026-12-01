// Returned when the AI call fails or its output does not match the scene schema.
const FALLBACK_SCENES = {
  en: {
    title: "The Quiet Shore",
    text: "The lake lies calm under the sky. A lantern waits by the path, ready for your next step.",
    mood: "calm",
  },
  fi: {
    title: "Hiljainen ranta",
    text: "Järvi lepää tyynenä taivaan alla. Polun varrella odottaa lyhty, valmiina seuraavaan askeleeseesi.",
    mood: "rauhallinen",
  },
};

export function fallbackScene(lang) {
  return { ...FALLBACK_SCENES[lang] };
}
