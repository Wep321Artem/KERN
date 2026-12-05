"use server";

import { api, readError } from "../../backend";
import { restoreGraph, type RoutePayload } from "./route-model";

export async function loadRoute(): Promise<{ graph: NonNullable<ReturnType<typeof restoreGraph>> } | { empty: true } | { error: string }> {
  let response: Response;
  try {
    response = await api("/api/routes/current");
  } catch {
    return { error: "Не удалось связаться с сервером." };
  }
  if (response.status === 404) return { empty: true };
  if (response.status === 401) return { error: "Войдите, чтобы открыть схему." };
  if (response.status === 403) return { error: await readError(response, "Недостаточно прав.") };
  if (!response.ok) return { error: await readError(response, "Не удалось открыть схему.") };
  const graph = restoreGraph(await response.json());
  if (!graph) return { error: "Сервер прислал пустую схему." };
  return { graph };
}

export async function saveRoute(payload: RoutePayload): Promise<{ ok: true } | { error: string }> {
  let response: Response;
  try {
    response = await api("/api/routes/current", { method: "PUT", body: payload });
  } catch {
    return { error: "Не удалось связаться с сервером." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы сохранить схему." };
  if (!response.ok) return { error: await readError(response, "Не удалось сохранить схему.") };
  return { ok: true };
}
