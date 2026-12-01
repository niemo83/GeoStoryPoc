// In-memory cache keyed by rounded location, language and time of day.
export function createCache({ ttlMs = 60 * 60 * 1000, maxEntries = 1000, now = Date.now } = {}) {
  const entries = new Map();

  return {
    get(key) {
      const entry = entries.get(key);
      if (!entry) return undefined;
      if (now() >= entry.expiresAt) {
        entries.delete(key);
        return undefined;
      }
      return entry.value;
    },
    set(key, value) {
      if (!entries.has(key) && entries.size >= maxEntries) {
        const oldestKey = entries.keys().next().value;
        entries.delete(oldestKey);
      }
      entries.set(key, { value, expiresAt: now() + ttlMs });
    },
  };
}
