export default {
  async fetch(request, env, ctx) {
    const url = new URL(request.url);

    // Existing WAI chat endpoint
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

    // Simple health check
    if (url.pathname === "/telegram/health") {
      return Response.json({ ok: true, service: "telegram-business-webhook" });
    }

    // One-time setup page: enter the webhook secret to register this Worker with Telegram.
    if (url.pathname === "/telegram/setup" && request.method === "GET") {
      return new Response(`<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Подключение Telegram</title><body style="font:16px system-ui;max-width:520px;margin:48px auto;padding:0 18px"><h2>Подключение Telegram Business</h2><p>Вставь значение секрета TELEGRAM_WEBHOOK_SECRET из Cloudflare. Сам токен бота сюда не вводи.</p><form method="post" action="/telegram/setup"><input name="secret" type="password" required autocomplete="off" placeholder="Webhook secret" style="box-sizing:border-box;width:100%;padding:12px;margin:8px 0"><button style="padding:12px 18px">Подключить webhook</button></form></body></html>`, {
        headers: { "Content-Type": "text/html; charset=utf-8", "Cache-Control": "no-store" }
      });
    }

    if (url.pathname === "/telegram/setup" && request.method === "POST") {
      if (!env.TELEGRAM_BOT_TOKEN || !env.TELEGRAM_WEBHOOK_SECRET) {
        return Response.json({ ok: false, error: "Telegram secrets are not configured" }, { status: 503 });
      }
      const form = await request.formData();
      const supplied = form.get("secret");
      if (typeof supplied !== "string" || supplied !== env.TELEGRAM_WEBHOOK_SECRET) {
        return new Response("Неверный секрет.", { status: 403 });
      }

      const webhookUrl = `${url.origin}/telegram/webhook`;
      const telegramResponse = await fetch(`https://api.telegram.org/bot${env.TELEGRAM_BOT_TOKEN}/setWebhook`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          url: webhookUrl,
          secret_token: env.TELEGRAM_WEBHOOK_SECRET,
          allowed_updates: ["business_connection", "business_message", "edited_business_message", "deleted_business_messages"]
        })
      });
      const result = await telegramResponse.json();
      if (!telegramResponse.ok || !result.ok) {
        return Response.json({ ok: false, error: result.description || "Telegram setWebhook failed" }, { status: 502 });
      }
      return new Response("Webhook подключён. Можно закрыть эту страницу и вернуться в чат.", {
        headers: { "Content-Type": "text/plain; charset=utf-8", "Cache-Control": "no-store" }
      });
    }

    // Telegram Business updates
    if (url.pathname === "/telegram/webhook" && request.method === "POST") {
      if (!env.TELEGRAM_WEBHOOK_SECRET ||
          request.headers.get("X-Telegram-Bot-Api-Secret-Token") !== env.TELEGRAM_WEBHOOK_SECRET) {
        return new Response("Forbidden", { status: 403 });
      }
      if (!env.CHAT_HISTORY || !env.GROQ_API_KEY) {
        return Response.json({ ok: false, error: "CHAT_HISTORY or GROQ_API_KEY binding is missing" }, { status: 503 });
      }

      try {
        const update = await request.json();

        if (update.business_connection) {
          const connection = update.business_connection;
          await env.CHAT_HISTORY.put(
            `business-connection:${connection.id}`,
            JSON.stringify({
              user_id: connection.user?.id ?? null,
              is_enabled: connection.is_enabled,
              rights: connection.rights ?? null,
              updated_at: Date.now()
            }),
            { expirationTtl: 60 * 60 * 24 * 90 }
          );
        }

        const message = update.business_message || update.edited_business_message;
        if (!message || message.chat?.type !== "private" || !message.business_connection_id) {
          return Response.json({ ok: true });
        }

        const messageText = message.text || message.caption || "";
        if (!messageText.trim() || message.from?.is_bot) {
          return Response.json({ ok: true });
        }

        const updateKey = `processed-update:${update.update_id}`;
        if (update.update_id !== undefined && await env.CHAT_HISTORY.get(updateKey)) {
          return Response.json({ ok: true, duplicate: true });
        }
        if (update.update_id !== undefined) {
          await env.CHAT_HISTORY.put(updateKey, "1", { expirationTtl: 60 * 60 * 24 * 7 });
        }

        const chatKey = `${message.business_connection_id}:${message.chat.id}`;
        const historyKey = `history:${chatKey}`;
        const existing = await env.CHAT_HISTORY.get(historyKey, "json") || [];
        const entry = {
          sender_id: message.from?.id ?? null,
          sender_name: message.from?.first_name || "Участник",
          text: messageText.slice(0, 4000),
          date: message.date || Math.floor(Date.now() / 1000),
          message_id: message.message_id
        };
        const history = [...existing, entry].slice(-40);
        await env.CHAT_HISTORY.put(historyKey, JSON.stringify(history), { expirationTtl: 60 * 60 * 24 * 30 });

        const transcript = history.map(item =>
          `${item.sender_name} (id:${item.sender_id ?? "?"}): ${item.text}`
        ).join("\n");

        const analysisResponse = await fetch("https://api.groq.com/openai/v1/chat/completions", {
          method: "POST",
          headers: {
            "Authorization": `Bearer ${env.GROQ_API_KEY}`,
            "Content-Type": "application/json"
          },
          body: JSON.stringify({
            model: env.GROQ_MODEL || "openai/gpt-oss-120b",
            temperature: 0.2,
            max_tokens: 500,
            response_format: { type: "json_object" },
            messages: [
              {
                role: "system",
                content: "Ты нейтральный помощник по снижению напряжения в переписке. Анализируй только видимый контекст, не назначай виноватых, не ставь диагнозов и не делай выводов о намерениях. Оценивай приблизительное напряжение в диалоге от 0 до 100, а не объективную истину. Учитывай, что короткие сообщения и отсутствие контекста могут вводить в заблуждение. Верни только JSON с полями: tension (целое 0-100), status (короткая фраза по-русски), reasons (массив максимум из 3 коротких причин), advice (одно спокойное практическое предложение). Если данных мало, укажи это в status и не завышай оценку."
              },
              {
                role: "user",
                content: `Оцени последние сообщения переписки. История:\n${transcript}`
              }
            ]
          })
        });

        const analysisData = await analysisResponse.json();
        if (analysisResponse.ok) {
          const raw = analysisData?.choices?.[0]?.message?.content || "{}";
          let analysis;
          try { analysis = JSON.parse(raw); } catch { analysis = null; }
          if (analysis && Number.isFinite(Number(analysis.tension))) {
            const tension = Math.max(0, Math.min(100, Math.round(Number(analysis.tension))));
            const saved = {
              tension,
              status: String(analysis.status || "Оценка обновлена").slice(0, 180),
              reasons: Array.isArray(analysis.reasons) ? analysis.reasons.slice(0, 3).map(x => String(x).slice(0, 180)) : [],
              advice: String(analysis.advice || "").slice(0, 300),
              updated_at: Date.now(),
              message_count: history.length
            };
            await env.CHAT_HISTORY.put(`analysis:${chatKey}`, JSON.stringify(saved), { expirationTtl: 60 * 60 * 24 * 30 });
          }
        }

        return Response.json({ ok: true });
      } catch (error) {
        // Acknowledge valid webhook requests; avoid Telegram retry loops on transient analysis failures.
        return Response.json({ ok: true, processing_error: true });
      }
    }

    return env.ASSETS.fetch(request);
  }
};
