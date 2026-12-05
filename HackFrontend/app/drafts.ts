"use server";

import { api, readError } from "./backend";

export type Draft = { fileName: string; html: string; updatedAt: string };
export type DraftKind = "critical" | "spelling" | "space" | "reference";
export type DraftIssue = { id: string; kind: DraftKind; quote: string; suggestion: string | null; note: string };
export type DraftPassport = { type: string; budget: string; dates: string; validity: string; summary: string };
export type DraftReview = { score: number; verdict: "ready" | "needs_work"; passport: DraftPassport; issues: DraftIssue[] };

const emptyPassport: DraftPassport = {
  type: "Не определён",
  budget: "Не найден",
  dates: "Не найдены",
  validity: "Не указан",
  summary: "Добавьте текст черновика, чтобы получить выжимку.",
};

export async function loadDraft(): Promise<{ draft: Draft } | { empty: true } | { error: string }> {
  let response: Response;
  try {
    response = await api("/api/drafts/current");
  } catch {
    return { error: "Не удалось связаться с сервером." };
  }
  if (response.status === 404) return { empty: true };
  if (response.status === 401) return { error: "Войдите, чтобы открыть черновик." };
  if (!response.ok) return { error: await readError(response, "Не удалось открыть черновик.") };
  const data = (await response.json()) as Partial<Draft>;
  return { draft: { fileName: data.fileName ?? "Черновик", html: data.html ?? "", updatedAt: data.updatedAt ?? "" } };
}

export async function saveDraft(draft: { fileName: string; html: string }): Promise<{ draft: Draft } | { error: string }> {
  let response: Response;
  try {
    response = await api("/api/drafts/current", { method: "PUT", body: draft });
  } catch {
    return { error: "Не удалось связаться с сервером." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы сохранить черновик." };
  if (!response.ok) return { error: await readError(response, "Не удалось сохранить черновик.") };
  const data = (await response.json()) as Partial<Draft>;
  return { draft: { fileName: data.fileName ?? draft.fileName, html: data.html ?? draft.html, updatedAt: data.updatedAt ?? "" } };
}

export async function deleteDraft(): Promise<{ ok: true } | { error: string }> {
  let response: Response;
  try {
    response = await api("/api/drafts/current", { method: "DELETE" });
  } catch {
    return { error: "Не удалось связаться с сервером." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы удалить черновик." };
  if (!response.ok && response.status !== 204) return { error: await readError(response, "Не удалось удалить черновик.") };
  return { ok: true };
}

export async function expandDraft(gist: string): Promise<{ fileName: string; html: string } | { error: string }> {
  const text = gist.trim();
  if (!text) return { error: "Введите суть документа." };
  let response: Response;
  try {
    response = await api("/api/drafts/current/expand", { method: "POST", body: { gist: text }, signal: AbortSignal.timeout(60_000) });
  } catch {
    return { error: "Не удалось собрать черновик из сути." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы собрать черновик." };
  if (!response.ok) return { error: await readError(response, "Не удалось собрать черновик из сути.") };
  try {
    const data = (await response.json()) as { fileName?: string; html?: string };
    const html = typeof data.html === "string" ? data.html.trim() : "";
    if (!html) return { error: "Сервер не прислал текст документа." };
    return { fileName: data.fileName?.trim() || "Проект документа.docx", html };
  } catch {
    return { error: "Сервер прислал пустой черновик." };
  }
}

export async function reviewDraft(draft: { fileName: string; html: string }): Promise<{ review: DraftReview } | { error: string }> {
  let response: Response;
  try {
    response = await api("/api/drafts/current/review", { method: "POST", body: draft, signal: AbortSignal.timeout(20_000) });
  } catch {
    return { error: "Не удалось оценить черновик." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы проверить черновик." };
  if (!response.ok) return { error: await readError(response, "Не удалось оценить черновик.") };
  try {
    const data = (await response.json()) as {
      score?: number;
      verdict?: string;
      passport?: Partial<DraftPassport>;
      issues?: Partial<DraftIssue>[];
    };
    const issues = (Array.isArray(data.issues) ? data.issues : []).map(asIssue).slice(0, 40);
    const score = Number.isFinite(data.score) ? Math.max(0, Math.min(100, Math.round(Number(data.score)))) : scoreOf(issues);
    return {
      review: {
        score,
        verdict: data.verdict === "ready" ? "ready" : data.verdict === "needs_work" ? "needs_work" : score >= 85 ? "ready" : "needs_work",
        passport: asPassport(data.passport),
        issues,
      },
    };
  } catch {
    return { error: "Сервер прислал пустую оценку черновика." };
  }
}

function asKind(value: string | undefined): DraftKind {
  if (value === "critical" || value === "spelling" || value === "space" || value === "reference") return value;
  return "reference";
}

function asIssue(item: Partial<DraftIssue>, index: number): DraftIssue {
  const quote = typeof item.quote === "string" ? item.quote : "";
  const suggestion = item.suggestion == null ? null : String(item.suggestion);
  const id = typeof item.id === "string" ? item.id.trim() : "";
  const note = typeof item.note === "string" ? item.note.trim() : "";
  return {
    id: id || `issue-${index + 1}`,
    kind: asKind(item.kind),
    quote,
    suggestion,
    note: note || "Замечание по тексту черновика.",
  };
}

function asPassport(value: Partial<DraftPassport> | undefined): DraftPassport {
  const text = (key: keyof DraftPassport, fallback: string) => {
    const field = value?.[key];
    return typeof field === "string" && field.trim() ? field.trim() : fallback;
  };
  return {
    type: text("type", emptyPassport.type),
    budget: text("budget", emptyPassport.budget),
    dates: text("dates", emptyPassport.dates),
    validity: text("validity", emptyPassport.validity),
    summary: text("summary", emptyPassport.summary),
  };
}

function scoreOf(issues: DraftIssue[]) {
  const critical = issues.filter((item) => item.kind === "critical").length;
  return Math.max(0, Math.min(100, 100 - critical * 20 - (issues.length - critical) * 10));
}
