"use server";

import { api, apiForm, readError } from "./backend";

export type DocumentStatus = "review" | "checked";

export type DocumentItem = {
  id: number;
  fileName: string;
  pdfPageCount: number;
  readingMethod: string | null;
  createdAt: string;
  status: DocumentStatus;
};

export type DocumentCard = DocumentItem & {
  fileForm: string | null;
  actLevel: string | null;
  headerAuthority: string | null;
  actType: string | null;
  firstPageSignature: string | null;
  instructionFragment: string | null;
  compilerFragment: string | null;
  departmentHeadMention: string | null;
  identicalFileHash: string | null;
  openingLines: string | null;
  headerCheckNote: string | null;
};

export type Finding = { id: number; kind: string; message: string };

export type DocumentCheck = {
  documentId: number;
  status: DocumentStatus;
  summary: string;
  findings: Finding[];
};

export type CheckRow = {
  documentId: number;
  fileName: string;
  status: DocumentStatus;
  summary: string;
  createdAt: string;
};

function statusOf(value: string): DocumentStatus {
  return value === "checked" ? "checked" : "review";
}

function asDocument(value: Partial<DocumentItem>): DocumentItem {
  return {
    id: Number(value.id),
    fileName: value.fileName ?? "Документ",
    pdfPageCount: Number(value.pdfPageCount ?? 0),
    readingMethod: value.readingMethod ?? null,
    createdAt: value.createdAt ?? "",
    status: statusOf(value.status ?? ""),
  };
}

function asCard(value: Partial<DocumentCard>): DocumentCard {
  const text = (key: keyof DocumentCard) => {
    const field = value[key];
    return typeof field === "string" && field.trim() ? field : null;
  };
  return {
    ...asDocument(value),
    fileForm: text("fileForm"),
    actLevel: text("actLevel"),
    headerAuthority: text("headerAuthority"),
    actType: text("actType"),
    firstPageSignature: text("firstPageSignature"),
    instructionFragment: text("instructionFragment"),
    compilerFragment: text("compilerFragment"),
    departmentHeadMention: text("departmentHeadMention"),
    identicalFileHash: text("identicalFileHash"),
    openingLines: text("openingLines"),
    headerCheckNote: text("headerCheckNote"),
  };
}

export async function listDocuments(): Promise<{ items: DocumentItem[] } | { error: string }> {
  let response: Response;
  try {
    response = await api("/api/documents");
  } catch {
    return { error: "Не удалось связаться с сервером." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы увидеть документы." };
  if (!response.ok) return { error: await readError(response, "Не удалось загрузить документы.") };
  const data = (await response.json()) as Partial<DocumentItem>[];
  return { items: Array.isArray(data) ? data.map(asDocument) : [] };
}

export async function submitDocument(form: FormData): Promise<{ item: DocumentItem } | { error: string }> {
  const file = form.get("file");
  if (!(file instanceof Blob) || file.size === 0) return { error: "Выберите файл в формате PDF." };
  const name = file instanceof File ? file.name : "document.pdf";
  const pdf = file.type === "application/pdf" || name.toLowerCase().endsWith(".pdf");
  if (!pdf) return { error: "Выберите файл в формате PDF." };
  if (file.size > 20 * 1024 * 1024) return { error: "Файл больше 20 МБ." };

  const body = new FormData();
  body.set("file", file, name);
  let response: Response;
  try {
    response = await apiForm("/api/documents/file", body);
  } catch {
    return { error: "Не удалось связаться с сервером." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы отправить документ." };
  if (!response.ok) return { error: await readError(response, "Сервер не принял документ.") };
  return { item: asDocument((await response.json()) as Partial<DocumentItem>) };
}

export async function documentCheck(id: number): Promise<{ check: DocumentCheck | null } | { error: string }> {
  let response: Response;
  try {
    response = await api(`/api/documents/${id}/check`);
  } catch {
    return { error: "Не удалось связаться с сервером." };
  }
  if (response.status === 404) return { check: null };
  if (response.status === 401) return { error: "Войдите, чтобы увидеть проверку." };
  if (!response.ok) return { error: await readError(response, "Не удалось загрузить проверку.") };
  const data = (await response.json()) as Partial<DocumentCheck>;
  return {
    check: {
      documentId: Number(data.documentId ?? id),
      status: statusOf(data.status ?? ""),
      summary: data.summary ?? "",
      findings: Array.isArray(data.findings) ? data.findings : [],
    },
  };
}

export async function listChecks(): Promise<{ items: CheckRow[] } | { error: string }> {
  let response: Response;
  try {
    response = await api("/api/checks");
  } catch {
    return { error: "Не удалось связаться с сервером." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы увидеть проверки." };
  if (!response.ok) return { error: await readError(response, "Не удалось загрузить проверки.") };
  const data = (await response.json()) as Partial<CheckRow>[];
  return {
    items: Array.isArray(data)
      ? data.map((item) => ({
          documentId: Number(item.documentId),
          fileName: item.fileName ?? "Документ",
          status: statusOf(item.status ?? ""),
          summary: item.summary ?? "",
          createdAt: item.createdAt ?? "",
        }))
      : [],
  };
}

export async function getDocument(id: number): Promise<{ card: DocumentCard } | { error: string }> {
  let response: Response;
  try {
    response = await api(`/api/documents/${id}`);
  } catch {
    return { error: "Не удалось связаться с сервером." };
  }
  if (response.status === 401) return { error: "Войдите, чтобы открыть карточку." };
  if (!response.ok) return { error: await readError(response, "Карточка документа не найдена.") };
  return { card: asCard((await response.json()) as Partial<DocumentCard>) };
}
