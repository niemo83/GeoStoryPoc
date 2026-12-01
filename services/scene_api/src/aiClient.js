const OPENAI_URL = "https://api.openai.com/v1/chat/completions";
const TIMEOUT_MS = 15000;
const MAX_OUTPUT_TOKENS = 1000;

// Errors carry a fixed `code` so logs never contain AI output or request data.
function codedError(code) {
  const error = new Error(code);
  error.code = code;
  return error;
}

export function createOpenAiClient({ apiKey, model, fetchImpl = fetch }) {
  return async function generate(messages) {
    if (!apiKey) throw codedError("missing_api_key");

    const response = await fetchImpl(OPENAI_URL, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${apiKey}`,
      },
      body: JSON.stringify({
        model,
        messages,
        response_format: { type: "json_object" },
        max_completion_tokens: MAX_OUTPUT_TOKENS,
      }),
      signal: AbortSignal.timeout(TIMEOUT_MS),
    });
    if (!response.ok) throw codedError(`ai_http_${response.status}`);

    const data = await response.json();
    const content = data?.choices?.[0]?.message?.content;
    if (typeof content !== "string") throw codedError("ai_empty_response");

    try {
      return JSON.parse(content);
    } catch {
      throw codedError("ai_invalid_json");
    }
  };
}
