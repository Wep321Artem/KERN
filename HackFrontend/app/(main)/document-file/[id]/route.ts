import { api, readError } from "../../../backend";

type Context = { params: Promise<{ id: string }> };

export async function GET(_request: Request, context: Context) {
  const id = Number((await context.params).id);
  if (!Number.isInteger(id) || id <= 0) {
    return Response.json({ error: "Карточка документа не найдена." }, { status: 404 });
  }

  let response: Response;
  try {
    response = await api(`/api/documents/${id}/file`);
  } catch {
    return Response.json({ error: "Не удалось связаться с сервером." }, { status: 502 });
  }
  if (!response.ok) {
    return Response.json({ error: await readError(response, "Файл не найден.") }, { status: response.status });
  }

  return new Response(await response.arrayBuffer(), {
    headers: { "Content-Type": "application/pdf", "Cache-Control": "no-store" },
  });
}
