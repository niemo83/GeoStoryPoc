import { test } from "node:test";
import assert from "node:assert/strict";
import { findSafetyViolation } from "../src/guardrails.js";
import { fallbackScene } from "../src/fallback.js";

const scene = (text, title = "The Whispering Shore", mood = "mysterious") => ({ title, text, mood });

test("flags violent or scary content in English", () => {
  const unsafe = scene("The shadow attacked the sailor with a knife. Mist curls over the water.");
  assert.equal(findSafetyViolation(unsafe), "violence_or_scary");
});

test("flags violent or scary content in Finnish", () => {
  const unsafe = scene("Puukko välähti ja veri valui laiturille. Järvi on hiljainen.");
  assert.equal(findSafetyViolation(unsafe), "violence_or_scary");
});

test("flags brand names", () => {
  const unsafe = scene("A glowing Google Maps pin marks the old boathouse. The lantern waits.");
  assert.equal(findSafetyViolation(unsafe), "brand");
});

test("flags real street addresses in English", () => {
  const unsafe = scene("Meet the keeper at 12 Main Street by the lake. The lantern waits.");
  assert.equal(findSafetyViolation(unsafe), "real_address");
});

test("flags real street addresses in Finnish", () => {
  const unsafe = scene("Kävele Kirkkotie 5:een ja katso järveen. Lyhty odottaa rannalla.");
  assert.equal(findSafetyViolation(unsafe), "real_address");
});

test("passes a family-friendly English scene", () => {
  const safe = scene("Mist curls over the water as an old lantern flickers by the path. A quiet boat rocks gently at the pier.");
  assert.equal(findSafetyViolation(safe), null);
});

test("passes a family-friendly Finnish scene", () => {
  const safe = scene("Järvi on tyyni ja sumu leijailee rannalla. Vanha lyhty odottaa polun varrella.", "Sumuinen ranta", "rauhallinen");
  assert.equal(findSafetyViolation(safe), null);
});

test("the built-in fallback scenes pass the content rules", () => {
  assert.equal(findSafetyViolation(fallbackScene("en")), null);
  assert.equal(findSafetyViolation(fallbackScene("fi")), null);
});
