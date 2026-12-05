import { cookies } from "next/headers";

const searchOrigin = process.env.SEARCH_ORIGIN ?? "http://127.0.0.1:8000";

type Context = { params: Promise<{ name: string }> };

export async function GET(_request: Request, context: Context) {
  const token = (await cookies()).get("token")?.value;
  if (!token) return Response.json({ error: "Войдите, чтобы открыть файл." }, { status: 401 });

  const name = decodeURIComponent((await context.params).name);
  if (!name || name !== name.split(/[/\\]/).pop() || !name.toLowerCase().endsWith(".pdf")) {
    return Response.json({ error: "Файл не найден." }, { status: 404 });
  }

  let response: Response;
  try {
    response = await fetch(new URL(`/api/archive-files/${encodeURIComponent(name)}`, searchOrigin), { cache: "no-store" });
  } catch {
    return Response.json({ error: "Не удалось открыть файл." }, { status: 502 });
  }
  if (!response.ok) return Response.json({ error: "Файл не найден." }, { status: 404 });

  return new Response(await response.arrayBuffer(), {
    headers: {
      "Content-Type": "application/pdf",
      "Content-Disposition": `inline; filename="${name.replaceAll("\"", "")}"`,
      "Cache-Control": "no-store",
    },
  });
}
