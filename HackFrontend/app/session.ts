import "server-only";
import { cache } from "react";
import { api } from "./backend";

export type Account = { id: number; name: string; email: string; role: string };

export const currentUser = cache(async (): Promise<Account | null> => {
  try {
    const response = await api("/api/me");
    if (!response.ok) return null;
    return (await response.json()) as Account;
  } catch {
    return null;
  }
});

export async function currentEmail() {
  return (await currentUser())?.email ?? null;
}

export async function requireUser() {
  return (await currentEmail()) ?? "";
}

export async function hasAdminAccess() {
  try {
    const response = await api("/api/admin");
    return response.ok;
  } catch {
    return false;
  }
}

export async function requireAdmin() {
  return requireUser();
}

export async function allowGuest() {}
