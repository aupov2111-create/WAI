export default {
  async fetch(request, env) {
    const url = new URL(request.url);

    if (url.pathname === "/.netlify/functions/chat") {
      if (request.method !== "POST") {
        return Response.json({ error: "Method not allowed" }, { status: 405 });
      }

      try {
        const body = await request.json();
        const message = body?.message;

        if (typeof message !== "string" || !message.trim()) {
          return Response.json({ error: "Message is required" }, { status: 400 });
        }
        if (message.length > 20000) {
          return Response.json({ error: "Message is too long" }, { status: 413 });
        }
        if (!env.GROQ_API_KEY) {
          return Response.json({ error: "Groq API key is not configured in Cloudflare" }, { status: 503 });
        }

        const upstream = await fetch("https://api.groq.com/openai/v1/chat/completions", {
          method: "POST",
          headers: {
            "Authorization": `Bearer ${env.GROQ_API_KEY}`,
            "Content-Type": "application/json"
          },
          body: JSON.stringify({
            model: env.GROQ_MODEL || "openai/gpt-oss-120b",
            messages: [{ role: "user", content: message }],
            temperature: 0.7,
            max_tokens: 1024
          })
        });

        const data = await upstream.json();
        if (!upstream.ok) {
          const detail = data?.error?.message || "Groq API request failed";
          return Response.json({ error: detail }, { status: upstream.status });
        }

        const answer = data?.choices?.[0]?.message?.content || "";
        return Response.json({ answer });
      } catch (error) {
        return Response.json({ error: error?.message || "Server error" }, { status: 500 });
      }
    }

    return env.ASSETS.fetch(request);
  }
};
