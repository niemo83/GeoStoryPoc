import { test } from "node:test";
import assert from "node:assert/strict";
import { parseSceneRequest, validateScene } from "../src/validate.js";

const valid = { lat: 61.12345, lon: 25.45678, lang: "en", timeOfDay: "evening" };

test("rounds coordinates to 3 decimals", () => {
  const parsed = parseSceneRequest(valid);
  assert.equal(parsed.lat, 61.123);
  assert.equal(parsed.lon, 25.457);
});

test("rejects coordinates that are not numbers or are out of range", () => {
  assert.equal(parseSceneRequest({ ...valid, lat: "61.1" }), null);
  assert.equal(parseSceneRequest({ ...valid, lat: NaN }), null);
  assert.equal(parseSceneRequest({ ...valid, lat: 91 }), null);
  assert.equal(parseSceneRequest({ ...valid, lon: -181 }), null);
});

test("rejects unknown language or time of day", () => {
  assert.equal(parseSceneRequest({ ...valid, lang: "de" }), null);
  assert.equal(parseSceneRequest({ ...valid, timeOfDay: "noon" }), null);
});

test("accepts a well-formed AI scene", () => {
  const scene = validateScene({
    title: "The Whispering Shore",
    text: "Mist curls over the water. A lantern flickers by the path.",
    mood: "mysterious",
  });
  assert.equal(scene.title, "The Whispering Shore");
});

test("rejects AI output with the wrong sentence count or missing fields", () => {
  assert.equal(validateScene({ title: "T", text: "One sentence only.", mood: "calm" }), null);
  assert.equal(validateScene({ title: "T", text: "A. B. C. D. E.", mood: "calm" }), null);
  assert.equal(validateScene({ title: "T", text: "A. B.", mood: "" }), null);
  assert.equal(validateScene({ text: "A. B.", mood: "calm" }), null);
  assert.equal(validateScene("not an object"), null);
});
