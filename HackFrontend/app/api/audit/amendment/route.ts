import { cookies } from "next/headers";

export const maxDuration = 90;

const searchOrigin = process.env.SEARCH_ORIGIN ?? "http://127.0.0.1:8000";

export async function POST(request: Request) {
  const token = (await cookies()).get("token")?.value;
  if (!token) return Response.json({ error: "Войдите, чтобы собрать проект поправки." }, { status: 401 });

  const body = await request.text();
  let response: Response;
  try {
    response = await fetch(new URL("/api/audit/amendment", searchOrigin), {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body,
      cache: "no-store",
      signal: AbortSignal.timeout(60_000),
    });
  } catch {
    return Response.json({ error: "Проект поправки сейчас недоступен." }, { status: 502 });
  }

  const payload = await response.arrayBuffer();
  if (!response.ok) {
    return Response.json({ error: errorFrom(payload, response.status) }, { status: response.status });
  }

  return new Response(payload, {
    headers: {
      "Content-Type": response.headers.get("Content-Type") || "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
      "Content-Disposition": response.headers.get("Content-Disposition") || 'attachment; filename="popravka.docx"',
      "Cache-Control": "no-store",
    },
  });
}

function errorFrom(payload: ArrayBuffer, status: number) {
  const text = new TextDecoder().decode(payload);
  if (text) {
    try {
      const data = JSON.parse(text) as { error?: string; detail?: unknown };
      if (typeof data.error === "string" && data.error.trim()) return data.error.trim();
      if (typeof data.detail === "string" && data.detail.trim()) return data.detail.trim();
    } catch {
      if (text.trim()) return text.trim();
    }
  }
  return status === 422 ? "Не удалось собрать проект поправки." : "Проект поправки сейчас недоступен.";
}
