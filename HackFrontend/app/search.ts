"use server";

import { cookies } from "next/headers";

const searchOrigin = process.env.SEARCH_ORIGIN ?? "http://127.0.0.1:8000";

export type SearchSnippet = { id: string; page: number; text: string };
export type SearchFile = { file: string; pages: string; reason: string; snippets: SearchSnippet[] };
export type SearchHit = { answer: string; files: SearchFile[]; note: string; notice: string };
export type AuditAct = { file: string; page: number; quote: string; kind: "replace" | "exclude" };
export type AuditHit = { oldPerson: string; newPerson: string; acts: AuditAct[] };

type Snippet = { page?: number; text?: string };
type RawFile = { file?: string; pages?: number[]; reason?: string; snippets?: Snippet[] };
type RawSearch = { query?: string; search_mode?: string; ai_status?: string; answer?: string; files?: RawFile[]; detail?: unknown };

export async function searchArchive(query: string): Promise<{ result: SearchHit } | { error: string }> {
  const phrase = query.trim();
  if (!phrase) return { error: "Введите запрос." };

  const token = (await cookies()).get("token")?.value;
  if (!token) return { error: "Войдите, чтобы искать в архиве." };

  let response: Response;
  try {
    response = await fetch(new URL("/api/search-files", searchOrigin), {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ query: phrase }),
      cache: "no-store",
      signal: AbortSignal.timeout(90_000),
    });
  } catch {
    return { error: "Поиск сейчас недоступен." };
  }

  if (response.status === 422) return { error: await readDetail(response) };
  if (!response.ok) return { error: "Поиск сейчас недоступен." };

  let data: RawSearch;
  try {
    data = (await response.json()) as RawSearch;
  } catch {
    return { error: "Поиск сейчас недоступен." };
  }
  return { result: present(data) };
}

export async function auditPersonnel(oldPerson: string, newPerson: string): Promise<{ result: AuditHit } | { error: string }> {
  const from = oldPerson.trim();
  if (!from) return { error: "Укажите, кого исключаем." };

  const token = (await cookies()).get("token")?.value;
  if (!token) return { error: "Войдите, чтобы искать в архиве." };

  let response: Response;
  try {
    response = await fetch(new URL("/api/audit/personnel", searchOrigin), {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ old_person: from, new_person: newPerson.trim() }),
      cache: "no-store",
      signal: AbortSignal.timeout(90_000),
    });
  } catch {
    return { error: "Поиск сейчас недоступен." };
  }

  if (response.status === 422) return { error: await readDetail(response) };
  if (!response.ok) return { error: "Поиск сейчас недоступен." };

  try {
    const data = (await response.json()) as { old_person?: string; new_person?: string; acts?: { file?: string; page?: number; quote?: string; kind?: string }[] };
    return {
      result: {
        oldPerson: data.old_person?.trim() || from,
        newPerson: data.new_person?.trim() || newPerson.trim(),
        acts: (Array.isArray(data.acts) ? data.acts : []).map((item) => ({
          file: item.file?.trim() || "Файл",
          page: Number.isFinite(item.page) ? Number(item.page) : 0,
          quote: item.quote?.trim() || "",
          kind: item.kind === "exclude" ? "exclude" : "replace",
        })),
      },
    };
  } catch {
    return { error: "Поиск сейчас недоступен." };
  }
}

function present(data: RawSearch): SearchHit {
  const mode = data.search_mode ?? "";
  const status = data.ai_status ?? "";
  if (mode === "none") return { answer: "", files: [], note: "", notice: "Архив ещё готовится." };

  const hideReason = status === "unavailable";
  const files = (Array.isArray(data.files) ? data.files : []).map((item, fileIndex) => ({
    file: item.file?.trim() || "Файл",
    pages: Array.isArray(item.pages) ? item.pages.filter((page) => Number.isFinite(page)).join(", ") : "",
    reason: hideReason ? "" : item.reason?.trim() ?? "",
    snippets: (Array.isArray(item.snippets) ? item.snippets : [])
      .map((snippet, snippetIndex) => ({
        id: `${fileIndex}-${snippetIndex}`,
        page: Number.isFinite(snippet.page) ? Number(snippet.page) : 0,
        text: clip(snippet.text ?? ""),
      }))
      .filter((snippet) => snippet.text),
  }));
  const nothing = files.length === 0 && mode === "hybrid" && (status === "not_used" || status === "ok");
  return {
    answer: data.answer?.trim() ?? "",
    files,
    note: hideReason ? "Пояснение сейчас недоступно." : "",
    notice: nothing ? "Ничего не найдено." : "",
  };
}

function clip(value: string) {
  const text = value.replace(/\s+/g, " ").trim();
  if (text.length <= 300) return text;
  return `${text.slice(0, 300).trimEnd()}…`;
}

async function readDetail(response: Response) {
  try {
    const data = (await response.json()) as { detail?: unknown };
    if (typeof data.detail === "string" && data.detail.trim()) return data.detail.trim();
    if (Array.isArray(data.detail)) {
      const message = data.detail.find((item) => item && typeof item === "object" && "msg" in item) as { msg?: string } | undefined;
      if (message?.msg) return message.msg;
    }
  } catch {
    return "Введите запрос.";
  }
  return "Введите запрос.";
}
