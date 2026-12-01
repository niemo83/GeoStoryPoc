const ALLOWED_LANGS = new Set(["en", "fi"]);
const ALLOWED_TIMES = new Set(["morning", "afternoon", "evening", "night"]);

const MAX_TITLE_LENGTH = 80;
const MAX_MOOD_LENGTH = 30;
const MAX_TEXT_LENGTH = 600;
const MAX_WORDS = 60;
const MIN_SENTENCES = 2;
const MAX_SENTENCES = 4;

// Rounds to 3 decimals (about 100 m). Raw coordinates must never reach this server.
export function roundCoordinate(value) {
  return Math.round(value * 1000) / 1000;
}

export function parseSceneRequest(body) {
  if (!body || typeof body !== "object") return null;
  const { lat, lon, lang, timeOfDay } = body;
  if (!isCoordinate(lat, 90) || !isCoordinate(lon, 180)) return null;
  if (!ALLOWED_LANGS.has(lang) || !ALLOWED_TIMES.has(timeOfDay)) return null;
  return { lat: roundCoordinate(lat), lon: roundCoordinate(lon), lang, timeOfDay };
}

// Checks AI output against the scene schema before it is returned to the app.
export function validateScene(value) {
  if (!value || typeof value !== "object") return null;
  const { title, text, mood } = value;
  if (!isText(title, MAX_TITLE_LENGTH) || !isText(text, MAX_TEXT_LENGTH) || !isText(mood, MAX_MOOD_LENGTH)) {
    return null;
  }
  const sentences = text.split(/[.!?]+/).map((s) => s.trim()).filter(Boolean).length;
  if (sentences < MIN_SENTENCES || sentences > MAX_SENTENCES) return null;
  if (text.trim().split(/\s+/).length > MAX_WORDS) return null;
  return { title: title.trim(), text: text.trim(), mood: mood.trim() };
}

function isCoordinate(value, limit) {
  return typeof value === "number" && Number.isFinite(value) && Math.abs(value) <= limit;
}

function isText(value, maxLength) {
  return typeof value === "string" && value.trim().length > 0 && value.length <= maxLength;
}
