"use server";

import { requireAdmin } from "../../session";
import { remoteSave, remoteStructure } from "./remote";
import type { Snapshot } from "./model";
import { StructureError } from "./store";

export async function loadOrganization(id: number | null): Promise<Snapshot> {
  await requireAdmin();
  return remoteStructure(id);
}

export async function save(form: FormData) {
  await requireAdmin();
  try {
    const id = await remoteSave(form);
    const data = await loadOrganization(id);
    return { data, id: id ?? data.organizations[0]?.id ?? 0 };
  } catch (error) {
    if (error instanceof StructureError) return { error: error.message };
    throw error;
  }
}

