export function loadConfig(env = process.env) {
  return {
    port: Number(env.PORT ?? 3000),
    openAiApiKey: env.OPENAI_API_KEY ?? "",
    openAiModel: env.OPENAI_MODEL ?? "gpt-6-luna",
    rateLimitPerMinute: Number(env.RATE_LIMIT_PER_MINUTE ?? 10),
  };
}
