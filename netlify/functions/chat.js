exports.handler = async (event) => {
  if (event.httpMethod !== "POST") {
    return {
      statusCode: 405,
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ error: "Method not allowed" })
    };
  }

  try {
    const { message } = JSON.parse(event.body || "{}");

    if (typeof message !== "string" || !message.trim()) {
      return {
        statusCode: 400,
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ error: "Message is required" })
      };
    }

    if (message.length > 20000) {
      return {
        statusCode: 413,
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ error: "Message is too long" })
      };
    }

    const provider = (process.env.AI_PROVIDER || "openai").toLowerCase();
    let endpoint;
    let headers = { "Content-Type": "application/json" };
    let requestBody;

    if (provider === "ollama") {
      const baseUrl = process.env.OLLAMA_BASE_URL;
      const model = process.env.OLLAMA_MODEL || "qwen3.5:4b";

      if (!baseUrl) {
        return {
          statusCode: 503,
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ error: "Local AI endpoint is not configured" })
        };
      }

      endpoint = baseUrl.replace(/\/$/, "") + "/api/chat";
      const tunnelUser = process.env.OLLAMA_TUNNEL_USER;
      const tunnelPassword = process.env.OLLAMA_TUNNEL_PASSWORD;
      if (!tunnelUser || !tunnelPassword) {
        return {
          statusCode: 503,
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ error: "Local AI tunnel authentication is not configured" })
        };
      }
      headers.Authorization = "Basic " + Buffer.from(tunnelUser + ":" + tunnelPassword).toString("base64");
      requestBody = {
        model,
        messages: [{ role: "user", content: message }],
        stream: false
      };
    } else if (provider === "openai") {
      const apiKey = process.env.OPENAI_API_KEY;
      if (!apiKey) {
        return {
          statusCode: 503,
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ error: "OpenAI API key is not configured" })
        };
      }

      endpoint = "https://api.openai.com/v1/responses";
      headers.Authorization = "Bearer " + apiKey;
      requestBody = {
        model: process.env.OPENAI_MODEL || "gpt-4.1-mini",
        input: message
      };
    } else if (provider === "groq") {
      const apiKey = process.env.GROQ_API_KEY;
      if (!apiKey) {
        return {
          statusCode: 503,
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ error: "Groq API key is not configured" })
        };
      }

      endpoint = "https://api.groq.com/openai/v1/chat/completions";
      headers.Authorization = "Bearer " + apiKey;
      requestBody = {
        model: process.env.GROQ_MODEL || "llama-3.3-70b-versatile",
        messages: [{ role: "user", content: message }],
        temperature: 0.7,
        max_tokens: 1024
      };
    } else {
      return {
        statusCode: 500,
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ error: "Unsupported AI provider" })
      };
    }

    const response = await fetch(endpoint, {
      method: "POST",
      headers,
      body: JSON.stringify(requestBody)
    });

    const data = await response.json();

    if (!response.ok) {
      const providerMessage = data.error?.message || data.error || "AI provider request failed";
      return {
        statusCode: response.status >= 400 && response.status < 600 ? response.status : 502,
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          error: typeof providerMessage === "string" ? providerMessage : "AI provider request failed"
        })
      };
    }

    let answer = "";
    if (provider === "ollama") {
      answer = data.message?.content || "";
    } else if (provider === "groq") {
      answer = data.choices?.[0]?.message?.content || "";
    } else {
      answer = (data.output || [])
        .flatMap(item => item.content || [])
        .filter(item => item.type === "output_text")
        .map(item => item.text)
        .join("\n");
    }

    return {
      statusCode: 200,
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ answer })
    };
  } catch (error) {
    console.error("WAI chat function error:", error);
    return {
      statusCode: 500,
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ error: error && error.message ? error.message : "Unknown server error" })
    };
  }
};
