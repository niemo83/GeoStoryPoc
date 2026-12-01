import { createApp } from "./app.js";
import { createOpenAiClient } from "./aiClient.js";
import { createCache } from "./cache.js";
import { loadConfig } from "./config.js";
import { createLogger } from "./logger.js";
import { createSceneService } from "./sceneService.js";

const config = loadConfig();
const logger = createLogger();

if (!config.openAiApiKey) {
  logger.warn("missing_api_key");
}

const sceneService = createSceneService({
  generate: createOpenAiClient({ apiKey: config.openAiApiKey, model: config.openAiModel }),
  cache: createCache(),
  logger,
});

const app = createApp({
  getScene: sceneService,
  logger,
  rateLimitPerMinute: config.rateLimitPerMinute,
});

app.listen(config.port, () => {
  logger.info("server_started", { port: config.port });
});
