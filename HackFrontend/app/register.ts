"use server";

import { redirect } from "next/navigation";
import { api, clearToken, readError, saveToken } from "./backend";

export type LoginState = { email: string; error: string; remember: boolean; ok: boolean; stamp: number };

export async function register(_previous: LoginState, form: FormData) {
  return authenticate(form, "register");
}

export async function login(_previous: LoginState, form: FormData) {
  return authenticate(form, "login");
}

async function authenticate(form: FormData, mode: "login" | "register"): Promise<LoginState> {
  const email = String(form.get("email") ?? "").trim().toLowerCase();
  const password = form.get("password");
  const remember = form.get("remember") === "on";
  if (email.length > 254 || !/^[^\s@]+@[^\s@]+$/.test(email)) {
    return result(email, remember, "Введите корректную почту.");
  }
  if (typeof password !== "string" || password.length < 8 || password.length > 128) {
    return result(email, remember, "Введите пароль длиной от 8 до 128 символов.");
  }

  try {
    if (mode === "register") {
      const name = String(form.get("name") ?? "").trim() || email.split("@")[0] || "Пользователь";
      const created = await api("/api/register", { method: "POST", token: null, body: { name, email, password } });
      if (!created.ok) return result(email, remember, await readError(created, "Не удалось зарегистрироваться."));
    }
    const response = await api("/api/login", { method: "POST", token: null, body: { email, password } });
    const text = await response.text();
    if (!response.ok) return result(email, remember, messageOf(text, "Неверный email или пароль."));
    const token = tokenOf(text);
    if (!token.includes(".")) return result(email, remember, "Сервер не выдал ключ входа.");
    await saveToken(token, remember);
  } catch {
    return result(email, remember, "Не удалось связаться с сервером.");
  }
  if (mode === "register") redirect("/");
  return result(email, remember, "", true);
}

function result(email: string, remember: boolean, error = "", ok = false): LoginState {
  return { email, remember, error, ok, stamp: Date.now() };
}

export async function logout() {
  try {
    await api("/api/logout", { method: "POST" });
  } catch {
    // Local cookie still ends when the API cannot be reached.
  }
  await clearToken();
}

function tokenOf(text: string) {
  const trimmed = text.trim();
  if (!trimmed.startsWith("{")) return trimmed.replace(/^"|"$/g, "");
  const data = JSON.parse(trimmed) as { token?: string; accessToken?: string };
  return data.token || data.accessToken || "";
}

function messageOf(text: string, fallback: string) {
  if (!text) return fallback;
  try {
    return (JSON.parse(text) as { error?: string }).error || fallback;
  } catch {
    return fallback;
  }
}
