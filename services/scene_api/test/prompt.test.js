import { test } from "node:test";
import assert from "node:assert/strict";
import { SETTINGS, buildMessages, settingFor } from "../src/prompt.js";

test("the same rounded square always gets the same setting", () => {
  assert.equal(settingFor(61.123, 25.457), settingFor(61.123, 25.457));
});

test("squares next to each other get different settings", () => {
  const base = settingFor(61.123, 25.457);
  assert.notEqual(settingFor(61.124, 25.457), base);
  assert.notEqual(settingFor(61.123, 25.458), base);
  assert.notEqual(settingFor(61.125, 25.457), base);
});

test("every 150 m north step of the app's test control changes the setting", () => {
  // 150 m is 0.00135 degrees, so the rounded latitude moves 1 or 2 squares each step.
  let lat = 61.123;
  let previous = settingFor(lat, 25.457);
  for (let step = 0; step < 4; step += 1) {
    lat = Math.round((lat + 0.00135) * 1000) / 1000;
    const current = settingFor(lat, 25.457);
    assert.notEqual(current, previous);
    previous = current;
  }
});

test("negative coordinates still pick a setting from the list", () => {
  assert.ok(SETTINGS.includes(settingFor(-33.865, -151.209)));
  assert.ok(SETTINGS.includes(settingFor(0, 0)));
});

test("the prompt only contains a setting from the fixed list", () => {
  const user = buildMessages({ lat: 61.124, lon: 25.457, lang: "en", timeOfDay: "evening" })[1].content;
  const theme = user.match(/^Theme: (.+)\.$/m)[1];
  assert.ok(SETTINGS.includes(theme));
  assert.ok(user.includes("Area code: 61.124,25.457."));
});
