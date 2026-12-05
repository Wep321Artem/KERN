import { api } from "../../../../backend";

const reports = new Set(["acts", "decisions", "amounts", "activity"]);

type Context = { params: Promise<{ report: string }> };

export async function GET(request: Request, context: Context) {
  const report = (await context.params).report;
  if (!reports.has(report)) return Response.json({ error: "Отчёт не найден." }, { status: 404 });

  const year = new URL(request.url).searchParams.get("year");
  const query = year ? `?year=${encodeURIComponent(year)}` : "";

  let response: Response;
  try {
    response = await api(`/api/analytics/reports/${report}${query}`);
  } catch {
    return Response.json({ error: "Не удалось загрузить отчёт" }, { status: 502 });
  }

  const body = await response.text();
  if (!response.ok) {
    let error = "Не удалось загрузить отчёт";
    if (body) {
      try {
        error = (JSON.parse(body) as { error?: string }).error || error;
      } catch {
        error = body;
      }
    } else if (response.status === 401) {
      error = "Войдите в систему.";
    }
    return Response.json({ error }, { status: response.status });
  }

  return new Response(body, {
    headers: { "Content-Type": "application/json", "Cache-Control": "no-store" },
  });
}
