"use server";

import { api, readError } from "./backend";

export type HintStatus = "ok" | "short" | "warming" | "model_unavailable" | "unavailable";
export type LocalDuplicate = { file: string; page: number; text: string; similarity: number };
export type RegionalPractice = LocalDuplicate & {
  region: string;
  where: string;
  kind: string;
  number: string;
  date: string;
  title: string;
  topic: string;
  source: string;
};
export type Hints = { status: HintStatus; localDuplicates: LocalDuplicate[]; regionalPractices: RegionalPractice[] };
export type AdaptedHint = { text: string; mode: "llm" | "rules"; targetRegion: string };

const statuses: HintStatus[] = ["ok", "short", "warming", "model_unavailable", "unavailable"];

function asText(value: unknown) {
  return typeof value === "string" ? value : "";
}

function asLocal(item: Record<string, unknown>): LocalDuplicate {
  return {
    file: asText(item.file),
    page: Number.isFinite(item.page) ? Math.max(1, Number(item.page)) : 1,
    text: asText(item.text),
    similarity: Number.isFinite(item.similarity) ? Number(item.similarity) : 0,
  };
}

function asRegional(item: Record<string, unknown>): RegionalPractice {
  return {
    ...asLocal(item),
    region: asText(item.region),
    where: asText(item.where),
    kind: asText(item.kind),
    number: asText(item.number),
    date: asText(item.date),
    title: asText(item.title),
    topic: asText(item.topic),
    source: asText(item.source),
  };
}

function records(value: unknown) {
  return Array.isArray(value) ? value.filter((item): item is Record<string, unknown> => item != null && typeof item === "object") : [];
}

export async function suggestHints(currentText: string, debounceMs: number): Promise<{ hints: Hints } | { error: string }> {
  let response: Response;
  try {
    response = await api("/api/documents/suggest-hints", {
      method: "POST",
      body: { current_text: currentText.slice(-2000), debounce_ms: debounceMs },
      signal: AbortSignal.timeout(8_000),
    });
  } catch {
    return { error: "Подсказки сейчас недоступны." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы получать подсказки." };
  if (!response.ok) return { error: await readError(response, "Подсказки сейчас недоступны.") };
  try {
    const data = (await response.json()) as Record<string, unknown>;
    const status = statuses.find((item) => item === data.status) ?? "unavailable";
    return {
      hints: {
        status,
        localDuplicates: records(data.local_duplicates).map(asLocal).filter((item) => item.file && item.text),
        regionalPractices: records(data.regional_practices).map(asRegional).filter((item) => item.file && item.text),
      },
    };
  } catch {
    return { error: "Подсказки сейчас недоступны." };
  }
}

export async function adaptHint(file: string, text: string): Promise<{ adapted: AdaptedHint } | { error: string }> {
  let response: Response;
  try {
    response = await api("/api/documents/adapt-hint", { method: "POST", body: { file, text }, signal: AbortSignal.timeout(140_000) });
  } catch {
    return { error: "Не удалось адаптировать фрагмент." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы адаптировать фрагмент." };
  if (!response.ok) return { error: await readError(response, "Не удалось адаптировать фрагмент.") };
  try {
    const data = (await response.json()) as Record<string, unknown>;
    const adapted = asText(data.text).trim();
    if (!adapted) return { error: "Не удалось адаптировать фрагмент." };
    return { adapted: { text: adapted, mode: data.mode === "llm" ? "llm" : "rules", targetRegion: asText(data.target_region) } };
  } catch {
    return { error: "Не удалось адаптировать фрагмент." };
  }
}
