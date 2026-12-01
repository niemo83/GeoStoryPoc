import { test } from "node:test";
import assert from "node:assert/strict";
import { createApp } from "../src/app.js";
import { createLogger } from "../src/logger.js";

function startApp(getScene) {
  const lines = [];
  const logger = createLogger((line) => lines.push(line));
  const app = createApp({ getScene, logger, rateLimitPerMinute: 100 });
  return new Promise((resolve) => {
    const server = app.listen(0, () => {
      const { port } = server.address();
      resolve({
        url: `http://127.0.0.1:${port}/scene`,
        lines,
        close: () => new Promise((done) => server.close(done)),
      });
    });
  });
}

const post = (url, body) =>
  fetch(url, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: typeof body === "string" ? body : JSON.stringify(body),
  });

test("POST /scene returns 400 for invalid coordinates without echoing them", async () => {
  const server = await startApp(async () => {
    throw new Error("should not be called");
  });
  try {
    const response = await post(server.url, { lat: 99.5, lon: 25.45678, lang: "en", timeOfDay: "night" });
    const text = await response.text();
    assert.equal(response.status, 400);
    assert.equal(text.includes("99.5"), false);
    assert.ok(!server.lines.join("\n").includes("99.5"));
  } finally {
    await server.close();
  }
});

test("POST /scene returns 400 for malformed JSON", async () => {
  const server = await startApp(async () => null);
  try {
    const response = await post(server.url, "{not json");
    assert.equal(response.status, 400);
  } finally {
    await server.close();
  }
});

test("POST /scene returns the scene from the scene service for valid input", async () => {
  const scene = { title: "Title", text: "One. Two.", mood: "calm" };
  const server = await startApp(async (request) => {
    assert.equal(request.lat, 61.123);
    return { scene, source: "fallback" };
  });
  try {
    const response = await post(server.url, { lat: 61.12345, lon: 25.45678, lang: "en", timeOfDay: "night" });
    assert.equal(response.status, 200);
    assert.deepEqual(await response.json(), scene);
  } finally {
    await server.close();
  }
});
