import express from "express";
import rateLimit from "express-rate-limit";
import { parseSceneRequest } from "./validate.js";

export function createApp({ getScene, logger, rateLimitPerMinute }) {
  const app = express();
  app.disable("x-powered-by");
  app.use(express.json({ limit: "1kb" }));
  app.use(
    rateLimit({
      windowMs: 60 * 1000,
      limit: rateLimitPerMinute,
      standardHeaders: "draft-7",
      legacyHeaders: false,
    }),
  );

  app.post("/scene", async (req, res) => {
    const started = Date.now();
    const request = parseSceneRequest(req.body);
    if (!request) {
      logger.warn("invalid_input", { status: 400 });
      return res.status(400).json({ error: "invalid_input" });
    }

    const { scene, source } = await getScene(request);
    logger.info("scene_served", { source, status: 200, durationMs: Date.now() - started });
    return res.json(scene);
  });

  // Body parser errors (bad JSON, too large). Details are not logged.
  app.use((error, req, res, next) => {
    if (res.headersSent) return next(error);
    if (error.type === "entity.too.large") {
      return res.status(413).json({ error: "payload_too_large" });
    }
    if (error.type === "entity.parse.failed") {
      return res.status(400).json({ error: "invalid_json" });
    }
    logger.warn("server_error", { status: 500 });
    return res.status(500).json({ error: "server_error" });
  });

  return app;
}
