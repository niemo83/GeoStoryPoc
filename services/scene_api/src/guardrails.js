// Family-friendly content rules for AI output (AGENTS.md section 2, rule 10, and section 6):
// no violence or scary content, no brands, no real addresses.
// These are deterministic word and pattern checks, a safety net for the POC and not a full
// moderation service. Real-person detection is not covered here.
// Lookarounds with \p{L} are used instead of \b so Finnish letters (ä, ö, å) count as word characters.
const word = (alternatives) => new RegExp(`(?<!\\p{L})(?:${alternatives})(?!\\p{L})`, "iu");

const RULES = [
  {
    name: "violence_or_scary",
    patterns: [
      word(
        "kill|kills|killed|killing|murder|murdered|blood|bloody|knife|knives|gun|guns|weapon|weapons|" +
          "attack|attacked|corpse|scream|screams|screamed|" +
          "tappaa|tappo|murha|veri|verinen|verta|puukko|ase|aseella|hyökkä\\p{L}*",
      ),
    ],
  },
  {
    name: "brand",
    patterns: [
      word("google|facebook|instagram|coca-cola|mcdonald's|nokia|amazon|youtube|tiktok|netflix|spotify|microsoft|airbnb"),
    ],
  },
  {
    name: "real_address",
    patterns: [
      // "12 Main Street", "5 Oak Road"
      word("\\d{1,4}\\s+\\p{L}+\\s+(?:street|st|road|rd|avenue|ave|lane)"),
      // "Kirkkotie 5", "Hämeenkatu 12"
      word("\\p{L}*(?:katu|tie|kuja|polku)\\s+\\d{1,4}"),
    ],
  },
];

// Returns the name of the first rule the scene breaks, or null when it is family-friendly.
// The returned name is safe to log; the scene text itself is never logged.
export function findSafetyViolation(scene) {
  const text = [scene.title, scene.text, scene.mood].join("\n");
  const rule = RULES.find((candidate) => candidate.patterns.some((pattern) => pattern.test(text)));
  return rule ? rule.name : null;
}
