import { test } from "node:test";
import assert from "node:assert/strict";
import { createSceneService } from "../src/sceneService.js";
import { createCache } from "../src/cache.js";
import { createLogger } from "../src/logger.js";
import { createOpenAiClient } from "../src/aiClient.js";
import { parseSceneRequest } from "../src/validate.js";
import { settingFor } from "../src/prompt.js";

const request = parseSceneRequest({ lat: 61.12345, lon: 25.45678, lang: "en", timeOfDay: "evening" });
const goodScene = {
  title: "The Whispering Shore",
  text: "Mist curls over the water. A lantern flickers by the path.",
  mood: "mysterious",
};

function captureLogger() {
  const lines = [];
  return { logger: createLogger((line) => lines.push(line)), lines };
}

test("returns the AI scene when its output is valid", async () => {
  const { logger } = captureLogger();
  const getScene = createSceneService({
    generate: async () => goodScene,
    cache: createCache(),
    logger,
  });
  const result = await getScene(request);
  assert.equal(result.source, "ai");
  assert.deepEqual(result.scene, { ...goodScene, setting: settingFor(request.lat, request.lon).id });
});

test("every scene carries the setting id for the position: AI, cached and fallback", async () => {
  const expected = settingFor(request.lat, request.lon).id;
  const { logger } = captureLogger();

  const working = createSceneService({ generate: async () => goodScene, cache: createCache(), logger });
  assert.equal((await working(request)).scene.setting, expected);
  assert.equal((await working(request)).scene.setting, expected);

  const failing = createSceneService({
    generate: async () => ({ title: "bad" }),
    cache: createCache(),
    logger,
  });
  const fallback = await failing(request);
  assert.equal(fallback.source, "fallback");
  assert.equal(fallback.scene.setting, expected);
});

test("returns the fallback scene when AI output is invalid", async () => {
  const { logger } = captureLogger();
  const getScene = createSceneService({
    generate: async () => ({ title: "Only a title" }),
    cache: createCache(),
    logger,
  });
  const result = await getScene(request);
  assert.equal(result.source, "fallback");
  assert.equal(result.scene.title, "The Quiet Shore");
});

test("returns the fallback scene when the AI call throws", async () => {
  const { logger } = captureLogger();
  const getScene = createSceneService({
    generate: async () => {
      throw new Error("network down");
    },
    cache: createCache(),
    logger,
  });
  const result = await getScene(request);
  assert.equal(result.source, "fallback");
});

test("replaces AI output that breaks the content rules with the fallback scene", async () => {
  const { logger, lines } = captureLogger();
  const getScene = createSceneService({
    generate: async () => ({
      title: "Night Hunt",
      text: "The villager drew a knife. Blood ran along the dock.",
      mood: "dark",
    }),
    cache: createCache(),
    logger,
  });
  const result = await getScene(request);
  assert.equal(result.source, "fallback");
  const output = lines.join("\n");
  assert.ok(output.includes('"reason":"violence_or_scary"'));
  assert.ok(!output.includes("knife"));
});

test("serves repeat requests for the same rounded location from cache", async () => {
  const { logger } = captureLogger();
  let calls = 0;
  const getScene = createSceneService({
    generate: async () => {
      calls += 1;
      return goodScene;
    },
    cache: createCache(),
    logger,
  });
  await getScene(request);
  const second = await getScene(request);
  assert.equal(calls, 1);
  assert.equal(second.source, "cache");
});

test("does not cache fallback scenes", async () => {
  const { logger } = captureLogger();
  let calls = 0;
  const getScene = createSceneService({
    generate: async () => {
      calls += 1;
      return { title: "bad" };
    },
    cache: createCache(),
    logger,
  });
  await getScene(request);
  await getScene(request);
  assert.equal(calls, 2);
});

test("logs never contain raw or rounded coordinates", async () => {
  const { logger, lines } = captureLogger();
  const getScene = createSceneService({
    generate: async () => {
      throw Object.assign(new Error("ai_http_500"), { code: "ai_http_500" });
    },
    cache: createCache(),
    logger,
  });
  await getScene(request);
  const output = lines.join("\n");
  assert.ok(output.includes("ai_call_failed"));
  assert.ok(!output.includes("61.12345"));
  assert.ok(!output.includes("25.45678"));
  assert.ok(!output.includes("61.123"));
});

test("OpenAI client sends the configured model and reports a fixed error code", async () => {
  let sentBody;
  const fakeFetch = async (url, init) => {
    sentBody = JSON.parse(init.body);
    return new Response(JSON.stringify({ choices: [{ message: { content: "not json" } }] }), {
      status: 200,
      headers: { "Content-Type": "application/json" },
    });
  };
  const generate = createOpenAiClient({ apiKey: "test-key", model: "gpt-6-luna", fetchImpl: fakeFetch });
  await assert.rejects(generate([{ role: "user", content: "hi" }]), { code: "ai_invalid_json" });
  assert.equal(sentBody.model, "gpt-6-luna");
  assert.deepEqual(sentBody.response_format, { type: "json_object" });
});
