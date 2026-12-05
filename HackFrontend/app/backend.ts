import "server-only";
import { cookies } from "next/headers";

export const apiOrigin = process.env.API_ORIGIN ?? "http://localhost:5212";

const tokenCookie = "token";
const tokenLifetime = 60 * 60 * 12;

export async function apiForm(path: string, form: FormData) {
  const token = (await cookies()).get(tokenCookie)?.value;
  const headers = new Headers();
  if (token) headers.set("Authorization", `Bearer ${token}`);
  return fetch(new URL(path, apiOrigin), {
    method: "POST",
    headers,
    body: form,
    cache: "no-store",
    redirect: "error",
  });
}

export async function api(path: string, init: { method?: string; body?: unknown; token?: string | null; signal?: AbortSignal } = {}) {
  const token = init.token === undefined ? (await cookies()).get(tokenCookie)?.value : init.token;
  const headers = new Headers();
  if (token) headers.set("Authorization", `Bearer ${token}`);
  const hasBody = init.body !== undefined;
  if (hasBody) headers.set("Content-Type", "application/json");
  return fetch(new URL(path, apiOrigin), {
    method: init.method ?? "GET",
    headers,
    body: hasBody ? JSON.stringify(init.body) : undefined,
    cache: "no-store",
    redirect: "error",
    signal: init.signal,
  });
}

export async function readError(response: Response, fallback: string) {
  const text = await response.text();
  if (!text) return fallback;
  try {
    const data = JSON.parse(text) as { error?: string; title?: string };
    return data.error || data.title || fallback;
  } catch {
    return fallback;
  }
}

export async function saveToken(token: string, remember: boolean) {
  (await cookies()).set(tokenCookie, token, {
    httpOnly: true,
    secure: process.env.NODE_ENV === "production",
    sameSite: "lax",
    path: "/",
    maxAge: remember ? tokenLifetime : undefined,
  });
}

export async function clearToken() {
  (await cookies()).set(tokenCookie, "", {
    httpOnly: true,
    secure: process.env.NODE_ENV === "production",
    sameSite: "lax",
    path: "/",
    maxAge: 0,
  });
}
