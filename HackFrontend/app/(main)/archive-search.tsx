"use client";

import { useMemo, useState, type FormEvent } from "react";
import { auditPersonnel, searchArchive, type AuditHit, type SearchHit, type SearchSnippet } from "../search";

type Tab = "archive" | "audit";
type Picked = { file: string; pages: string; snippet: SearchSnippet };

export function ArchiveSearch() {
  const [tab, setTab] = useState<Tab>("archive");
  const [query, setQuery] = useState("");
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");
  const [result, setResult] = useState<SearchHit | null>(null);
  const [selected, setSelected] = useState<Record<string, Picked>>({});
  const [composePending, setComposePending] = useState(false);
  const [oldPerson, setOldPerson] = useState("");
  const [newPerson, setNewPerson] = useState("");
  const [auditPending, setAuditPending] = useState(false);
  const [auditError, setAuditError] = useState("");
  const [audit, setAudit] = useState<AuditHit | null>(null);
  const [amendPending, setAmendPending] = useState("");

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (pending) return;
    const phrase = query.trim();
    if (!phrase) {
      setError("Введите запрос.");
      return;
    }
    setPending(true);
    setError("");
    const response = await searchArchive(phrase);
    setPending(false);
    if ("error" in response) {
      setError(response.error);
      return;
    }
    setResult(response.result);
    setSelected({});
  }

  function toggle(item: Picked) {
    const key = `${item.file}:${item.snippet.id}`;
    setSelected((current) => {
      if (current[key]) {
        const next = { ...current };
        delete next[key];
        return next;
      }
      return { ...current, [key]: item };
    });
  }

  async function compose() {
    const picks = Object.values(selected);
    if (picks.length === 0 || composePending) return;
    setComposePending(true);
    setError("");
    try {
      const response = await fetch("/api/briefs/compose", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          query: query.trim(),
          fragments: picks.map((item) => ({ file: item.file, pages: item.pages, snippetId: item.snippet.id, page: item.snippet.page, text: item.snippet.text })),
        }),
      });
      if (!response.ok) {
        setError(await composeError(response, "Не удалось собрать справку."));
        return;
      }
      const blob = await response.blob();
      const link = document.createElement("a");
      link.href = URL.createObjectURL(blob);
      link.download = fileNameFrom(response.headers.get("content-disposition"), `spravka-${Date.now()}.docx`);
      document.body.append(link);
      link.click();
      link.remove();
      URL.revokeObjectURL(link.href);
    } catch {
      setError("Сборка справки сейчас недоступна.");
    } finally {
      setComposePending(false);
    }
  }

  const picks = useMemo(() => Object.values(selected), [selected]);
  const canAudit = oldPerson.trim().length > 0;

  async function runAudit() {
    if (!canAudit || auditPending) return;
    setAuditPending(true);
    setAuditError("");
    const response = await auditPersonnel(oldPerson, newPerson);
    setAuditPending(false);
    if ("error" in response) {
      setAuditError(response.error);
      return;
    }
    setAudit(response.result);
  }

  async function amend(item: AuditHit["acts"][number], index: number) {
    const key = `${item.file}-${item.page}-${index}`;
    if (amendPending) return;
    setAmendPending(key);
    setAuditError("");
    try {
      const response = await fetch("/api/audit/amendment", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          old_person: audit?.oldPerson ?? oldPerson.trim(),
          new_person: audit?.newPerson ?? newPerson.trim(),
          kind: item.kind,
          file: item.file,
          page: item.page,
          quote: item.quote,
        }),
      });
      if (!response.ok) {
        setAuditError(await composeError(response, "Проект поправки сейчас недоступен."));
        return;
      }
      const blob = await response.blob();
      const link = document.createElement("a");
      link.href = URL.createObjectURL(blob);
      link.download = fileNameFrom(response.headers.get("content-disposition"), "popravka.docx");
      document.body.append(link);
      link.click();
      link.remove();
      URL.revokeObjectURL(link.href);
    } catch {
      setAuditError("Проект поправки сейчас недоступен.");
    } finally {
      setAmendPending("");
    }
  }

  return (
    <div className="workspace-swap flex flex-col gap-[18px] pb-24">
      <div className="flex flex-wrap items-center gap-2">
        <button type="button" onClick={() => setTab("archive")} className={`h-9 rounded-[11px] px-3 text-[13px] font-semibold ${tab === "archive" ? "bg-[var(--brand-soft)] text-[var(--brand)]" : "text-[#5d6f82] hover:bg-[#eef3f8]"}`}>Архив и поиск</button>
        <button type="button" onClick={() => setTab("audit")} className={`h-9 rounded-[11px] px-3 text-[13px] font-semibold ${tab === "audit" ? "bg-[var(--brand-soft)] text-[var(--brand)]" : "text-[#5d6f82] hover:bg-[#eef3f8]"}`}>Кадровый аудит актов</button>
      </div>

      {tab === "archive" ? (
        <>
          <div className="flex flex-col gap-1">
            <h1 className="text-[clamp(36px,6vw,49px)] leading-[1.2] font-extrabold tracking-[-1.8px] min-[1100px]:leading-[59px]">Архив и умный поиск</h1>
            <p className="text-[15px] leading-[22px] font-medium text-[#4f647a]">Найдите сметы и документы по запросу на естественном языке и соберите справку из подтверждённых цитат.</p>
          </div>
          <form onSubmit={(event) => void submit(event)} className="flex flex-col gap-2 min-[800px]:flex-row">
            <label className="min-w-0 flex-1">
              <span className="sr-only">Запрос</span>
              <input
                value={query}
                onChange={(event) => setQuery(event.target.value)}
                placeholder="Поиск по архиву"
                className="h-14 w-full rounded-[14px] border border-[#dfe8f2] bg-white px-4 text-[15px] leading-6 font-medium outline-none focus:border-[var(--brand)] focus:shadow-[0_0_0_3px_var(--brand-ring)]"
              />
            </label>
            <button type="submit" disabled={pending} className="h-14 shrink-0 rounded-[14px] border border-[var(--brand-border)] bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] px-6 text-[16px] leading-6 font-semibold text-white shadow-[0_3px_5px_rgba(6,25,46,0.18)] disabled:cursor-wait disabled:opacity-70">{pending ? "Идет гибридный поиск по архиву..." : "Найти"}</button>
          </form>
          {error ? <p className="text-[14px] leading-5 font-medium text-[#9b2c2c]">{error}</p> : null}
          {result?.answer ? <p className="rounded-[18px] border border-[#dfe8f2] bg-white px-5 py-4 text-[15px] leading-[22px] font-semibold">{result.answer}</p> : null}
          {result?.notice ? <p className="text-[15px] leading-[22px] font-medium text-[#4f647a]">{result.notice}</p> : null}
          {result && result.files.length > 0 ? (
            <div className="overflow-hidden rounded-[22px] border border-[#dfe8f2] bg-white shadow-[0_3px_10px_rgba(16,41,68,0.05)]">
              {result.files.map((item, index) => (
                <article key={`${item.file}-${index}`} className="border-b border-[#dfe8f2] px-5 py-4 last:border-b-0">
                  <a href={archiveHref(item.file, item.pages)} target="_blank" rel="noreferrer" className="text-[15px] leading-5 font-bold break-all text-[var(--brand)] hover:underline">{item.file}</a>
                  {item.pages ? <p className="mt-1 text-[13px] leading-5 font-semibold text-[#5d6f82]">Страницы {item.pages}</p> : null}
                  {item.reason ? <p className="mt-1 text-[14px] leading-5 font-medium text-[#16324d]">{item.reason}</p> : null}
                  <div className="mt-2 flex flex-col gap-2">
                    {item.snippets.map((snippet) => {
                      const picked = !!selected[`${item.file}:${snippet.id}`];
                      const quote = emphasize(snippet.text, query);
                      return (
                        <label key={snippet.id} className={`flex cursor-pointer items-start gap-2 rounded-[12px] border px-3 py-2 ${picked ? "border-[var(--brand)] bg-[var(--brand-soft)]" : "border-[#dfe8f2] bg-[#fbfdff]"}`}>
                          <input type="checkbox" checked={picked} onChange={() => toggle({ file: item.file, pages: item.pages, snippet })} className="mt-0.5" />
                          <span className="min-w-0 flex-1 text-[13px] leading-5 text-[#4f647a]">
                            <a href={archiveHref(item.file, String(snippet.page || item.pages))} target="_blank" rel="noreferrer" className="font-semibold text-[var(--brand)] hover:underline" onClick={(event) => event.stopPropagation()}>стр. {snippet.page || "—"}</a>
                            : {quote}
                          </span>
                        </label>
                      );
                    })}
                  </div>
                </article>
              ))}
            </div>
          ) : null}
          {result?.note ? <p className="text-[13px] leading-5 font-medium text-[#5d6f82]">{result.note}</p> : null}

          {picks.length > 0 ? (
            <div className="fixed right-4 bottom-[calc(4.75rem+env(safe-area-inset-bottom))] z-30 flex max-w-[560px] items-center gap-3 rounded-[16px] border border-[#dfe8f2] bg-white px-4 py-3 shadow-[0_10px_24px_rgba(16,41,68,0.18)] min-[1100px]:right-6 min-[1100px]:bottom-6">
              <p className="text-[13px] leading-5 font-semibold text-[#16324d]">Выбрано фрагментов: {picks.length}. Готово к сборке.</p>
              <button type="button" onClick={() => void compose()} disabled={composePending} className="h-10 rounded-[10px] border border-[var(--brand-border)] bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] px-3 text-[13px] font-semibold text-white disabled:opacity-70">{composePending ? "Собираем..." : "📋 Собрать справку"}</button>
            </div>
          ) : null}
        </>
      ) : (
        <div className="rounded-[22px] border border-[#dfe8f2] bg-white p-5 shadow-[0_3px_10px_rgba(16,41,68,0.05)]">
          <div>
            <h2 className="text-[24px] leading-8 font-extrabold tracking-[-0.5px]">Кадровый аудит актов</h2>
            <p className="mt-1 text-[14px] leading-5 text-[#4f647a]">Проверьте, где в действующих актах нужно заменить упоминание сотрудника.</p>
          </div>

          <div className="mt-4 grid gap-3 rounded-[14px] border border-[#dfe8f2] bg-[#f8fbff] p-3 min-[900px]:grid-cols-2">
            <label className="text-[12px] font-semibold text-[#16324d]">Кого исключаем
              <input value={oldPerson} onChange={(event) => setOldPerson(event.target.value)} className="mt-1 h-11 w-full rounded-[12px] border border-[#dfe8f2] px-3 text-[14px] outline-none focus:border-[var(--brand)]" placeholder="Иванов И.И., министр" />
            </label>
            <label className="text-[12px] font-semibold text-[#16324d]">Кем заменяем
              <input value={newPerson} onChange={(event) => setNewPerson(event.target.value)} className="mt-1 h-11 w-full rounded-[12px] border border-[#dfe8f2] px-3 text-[14px] outline-none focus:border-[var(--brand)]" placeholder="Петров П.П., министр" />
            </label>
          </div>

          <div className="mt-3 flex justify-end">
            <button type="button" onClick={() => void runAudit()} disabled={!canAudit || auditPending} className="h-10 rounded-[10px] border border-[var(--brand-border)] bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] px-4 text-[13px] font-semibold text-white disabled:cursor-not-allowed disabled:opacity-40">{auditPending ? "Ищем акты..." : "Сформировать реестр"}</button>
          </div>
          {auditError ? <p className="mt-3 text-[14px] leading-5 font-medium text-[#9b2c2c]">{auditError}</p> : null}

          {audit ? (
            <div className="mt-3 overflow-hidden rounded-[12px] border border-[#dfe8f2]">
              {audit.acts.length === 0 ? (
                <p className="px-3 py-3 text-[13px] leading-5 font-medium text-[#4f647a]">В действующих актах таких упоминаний нет.</p>
              ) : audit.acts.map((item, index) => (
                <article key={`${item.file}-${item.page}-${index}`} className="flex flex-col gap-1 border-b border-[#dfe8f2] px-3 py-3 last:border-b-0">
                  <a href={archiveHref(item.file, String(item.page))} target="_blank" rel="noreferrer" className="text-[14px] font-bold text-[var(--brand)] hover:underline">{item.file} · стр. {item.page || "—"}</a>
                  {item.quote ? <p className="text-[13px] leading-5 text-[#4f647a]">{item.quote}</p> : null}
                  <button type="button" onClick={() => void amend(item, index)} disabled={!!amendPending} className="mt-1 w-fit rounded-[10px] border border-[#dfe8f2] bg-white px-2.5 py-1.5 text-[12px] leading-4 font-semibold text-[var(--brand)] hover:bg-[var(--brand-soft)] disabled:opacity-50">
                    {amendPending === `${item.file}-${item.page}-${index}` ? "Собираем проект…" : item.kind === "exclude" ? "Сформировать проект поправки (исключить)" : "Сформировать проект поправки (заменить)"}
                  </button>
                </article>
              ))}
            </div>
          ) : null}
        </div>
      )}
    </div>
  );
}

function emphasize(text: string, query: string) {
  const source = text.trim();
  if (!source) return "";
  const words = query.toLowerCase().split(/\s+/).filter((item) => item.length > 2);
  if (words.length === 0) return source;
  const has = words.some((word) => source.toLowerCase().includes(word));
  return has ? source : source;
}

async function composeError(response: Response, fallback: string) {
  try {
    const data = (await response.json()) as { error?: string; detail?: string };
    return data.error?.trim() || data.detail?.trim() || fallback;
  } catch {
    return fallback;
  }
}

function fileNameFrom(header: string | null, fallback: string) {
  if (!header) return fallback;
  const encoded = /filename\*=UTF-8''([^;]+)/i.exec(header);
  if (encoded?.[1]) {
    try {
      return decodeURIComponent(encoded[1]);
    } catch {
      return encoded[1];
    }
  }
  const plain = /filename="?([^";]+)"?/i.exec(header);
  return plain?.[1]?.trim() || fallback;
}

function archiveHref(file: string, pages: string) {
  const page = pages.split(",")[0]?.trim();
  const path = `/archive-file/${encodeURIComponent(file)}`;
  return page && Number(page) > 0 ? `${path}#page=${page}` : path;
}
