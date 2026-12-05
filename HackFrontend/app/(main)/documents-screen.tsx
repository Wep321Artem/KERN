"use client";

import { useCallback, useEffect, useRef, useState, type ReactNode } from "react";
import gsap from "gsap";
import { useGSAP } from "@gsap/react";
import Link from "next/link";
import { documentCheck, listChecks, listDocuments, submitDocument, type CheckRow, type DocumentItem } from "../documents";
import { productName } from "../brand";
import { Logo } from "../logo";
import { ProfileLink } from "../profile-link";
import { DraftsEditor } from "./drafts-editor";
import { DocumentCardDialog } from "./document-panels";
import { ArchiveSearch } from "./archive-search";
import { HomeAnalytics } from "./home-analytics";

gsap.registerPlugin(useGSAP);

type Filter = "all" | "review" | "ready";
type Status = "checked" | "review";
type Row = { id: string; name: string; date: string; status: Status };
type DocsBlockId = "banner" | "stats" | "recent";
type DocsLayout = { order: DocsBlockId[]; hidden: DocsBlockId[] };

const DOCS_LAYOUT_KEY = "lint.documents.blocks";
const DOCS_BLOCK_IDS: DocsBlockId[] = ["banner", "stats", "recent"];
const DOCS_BLOCK_LABEL: Record<DocsBlockId, string> = {
  banner: "Проверка комплекта",
  stats: "Сводка",
  recent: "Последние комплекты",
};
const DEFAULT_DOCS_LAYOUT: DocsLayout = { order: [...DOCS_BLOCK_IDS], hidden: [] };

const filters: { id: Filter; label: string }[] = [
  { id: "all", label: "Все" },
  { id: "review", label: "На проверке" },
  { id: "ready", label: "Готовые" },
];

type Section = "home" | "documents" | "search" | "checks" | "drafts";

const nav: { id: Section; label: string; icon: string; width: number; height: number }[] = [
  { id: "home", label: "Главная", icon: "/documents/nav-home.svg", width: 20, height: 20 },
  { id: "documents", label: "Документы", icon: "/documents/nav-doc.svg", width: 20, height: 20 },
  { id: "search", label: "Поиск", icon: "/documents/nav-search.svg", width: 20, height: 20 },
  { id: "checks", label: "Проверки", icon: "/documents/nav-check.svg", width: 20, height: 20 },
  { id: "drafts", label: "Черновики", icon: "/documents/nav-draft.svg", width: 20, height: 20 },
];

export function DocumentsScreen({ admin }: { admin: boolean }) {
  const [section, setSection] = useState<Section>("documents");
  const [draftName, setDraftName] = useState("");
  const [filter, setFilter] = useState<Filter>("all");
  const [items, setItems] = useState<Row[] | null>(null);
  const [checks, setChecks] = useState<CheckRow[] | null>(null);
  const [listError, setListError] = useState("");
  const [checksError, setChecksError] = useState("");
  const [uploadOpen, setUploadOpen] = useState(false);
  const [cardId, setCardId] = useState<number | null>(null);
  const [toast, setToast] = useState<{ title: string; text: string } | null>(null);
  const [docsLayout, setDocsLayout] = useState<DocsLayout>(DEFAULT_DOCS_LAYOUT);
  const [docsLayoutReady, setDocsLayoutReady] = useState(false);
  const [docsEditing, setDocsEditing] = useState(false);
  const checkButton = useRef<HTMLButtonElement>(null);
  const rows = (items ?? []).filter((item) => filter === "all" || (filter === "review" ? item.status === "review" : item.status === "checked"));
  const reviewCount = (items ?? []).filter((item) => item.status === "review").length;
  const readyCount = (items ?? []).filter((item) => item.status === "checked").length;
  const totalCount = items?.length ?? 0;
  const closeUpload = useCallback(() => {
    setUploadOpen(false);
    checkButton.current?.focus();
  }, []);
  const refresh = useCallback(async () => {
    const [documentsResult, checksResult] = await Promise.all([listDocuments(), listChecks()]);
    if ("error" in documentsResult) {
      setListError(documentsResult.error);
      setItems([]);
    } else {
      setListError("");
      setItems(documentsResult.items.map(toRow));
    }
    if ("error" in checksResult) {
      setChecksError(checksResult.error);
      setChecks([]);
    } else {
      setChecksError("");
      setChecks(checksResult.items);
    }
  }, []);
  useEffect(() => {
    void refresh();
  }, [refresh]);
  useEffect(() => {
    setDocsLayout(readDocsLayout());
    setDocsLayoutReady(true);
  }, []);
  useEffect(() => {
    if (!docsLayoutReady) return;
    writeDocsLayout(docsLayout);
  }, [docsLayout, docsLayoutReady]);
  async function upload(file: File) {
    const body = new FormData();
    body.set("file", file);
    const result = await submitDocument(body);
    if ("error" in result) return result.error;
    const check = await documentCheck(result.item.id);
    await refresh();
    const name = displayName(result.item.fileName);
    if ("check" in check && check.check) {
      setToast({ title: check.check.status === "checked" ? "Замечаний нет" : "Проверка комплекта", text: check.check.summary || `«${name}» проверен.` });
    } else {
      setToast({ title: "Документ на проверке", text: `«${name}» отправлен на проверку.` });
    }
    setFilter(result.item.status === "checked" ? "ready" : "review");
    closeUpload();
  }
  const [tabDir, setTabDir] = useState(1);
  const active = nav.find((item) => item.id === section) ?? nav[1];
  function selectSection(id: Section) {
    if (id === section) return;
    const from = nav.findIndex((item) => item.id === section);
    const to = nav.findIndex((item) => item.id === id);
    setTabDir(to >= from ? 1 : -1);
    setSection(id);
  }

  return (
    <div className="flex h-dvh flex-col overflow-hidden bg-[#f5f8fc] text-[#0b1f33]" style={{ colorScheme: "light" }}>
      <style>{`
        @keyframes workspace-swap-next {
          from { opacity: 0; transform: translateX(28px); }
          to { opacity: 1; transform: none; }
        }
        @keyframes workspace-swap-prev {
          from { opacity: 0; transform: translateX(-28px); }
          to { opacity: 1; transform: none; }
        }
        .workspace-swap { animation: workspace-swap-next 340ms cubic-bezier(0.22, 1, 0.36, 1); }
        [data-dir="-1"] .workspace-swap { animation-name: workspace-swap-prev; }
        @media (prefers-reduced-motion: reduce) {
          .workspace-swap { animation: none; }
          .nav-indicator, .nav-item, .nav-item img, .nav-item span { transition: none; }
        }
      `}</style>
      <header className="relative z-30 flex h-16 shrink-0 items-center gap-3 border-b border-[#dfe8f2] bg-white px-4 min-[1100px]:px-8">
        <Link href="/" onClick={() => selectSection("documents")} className="shrink-0 rounded-[8px] transition duration-200 ease-out hover:opacity-80 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[var(--brand)]">
          <Logo tone="onLight" mark="always" />
        </Link>
        <p className="hidden min-w-0 flex-1 truncate text-[14px] leading-5 font-semibold text-[#4f647a] min-[800px]:block">Рабочее пространство&nbsp;&nbsp;/&nbsp;&nbsp;{section === "drafts" && draftName ? `Черновики  /  ${draftName}` : active.label}</p>
        <div className="ml-auto flex items-center gap-3">
          {admin ? <Link href="/admin" className="rounded-[10px] px-3 py-1.5 text-[14px] leading-5 font-semibold text-[var(--brand)] transition-[background-color,transform] duration-200 ease-out hover:-translate-y-px hover:bg-[var(--brand-soft)] motion-reduce:transition-none motion-reduce:hover:translate-y-0">Админка</Link> : null}
          <img src="/documents/bell.svg" width={20} height={20} alt="" className="max-w-none" />
          <ProfileLink />
        </div>
      </header>
      <div className={`flex min-h-0 flex-1 flex-col px-4 min-[1100px]:flex-row min-[1100px]:px-8 min-[1100px]:py-[22px] ${section === "drafts" ? "gap-3 py-3" : "gap-7 py-5"}`}>
        <aside className="hidden w-[218px] shrink-0 flex-col gap-4 min-[1100px]:flex">
          <WorkspaceNav section={section} onSelect={selectSection} />
        </aside>
        <section data-dir={tabDir} className={`flex min-h-0 min-w-0 flex-1 flex-col gap-[18px] ${section === "drafts" ? "overflow-hidden" : "overflow-y-auto"}`}>
          {section === "home" ? (
            <HomeAnalytics />
          ) : section === "documents" ? <div key="documents" className="workspace-swap flex flex-col gap-[18px]">
          <div className="flex flex-col gap-3 min-[800px]:flex-row min-[800px]:items-end">
            <div className="flex min-w-0 flex-1 flex-col gap-1">
              <h1 className="text-[clamp(36px,6vw,49px)] leading-[1.2] font-extrabold tracking-[-1.8px] min-[1100px]:leading-[59px]">Документы</h1>
              <p className="text-[15px] leading-[22px] font-medium text-[#4f647a]">{docsEditing ? "Перетащите блоки или скройте лишние. Порядок сохранится на этом устройстве." : "Найдите документ или проверьте комплект перед отправкой."}</p>
            </div>
            <div className="flex flex-wrap gap-2">
              {docsEditing ? (
                <button type="button" onClick={() => setDocsLayout(DEFAULT_DOCS_LAYOUT)} className="flex h-11 items-center gap-2 rounded-[12px] border border-[#dfe8f2] bg-white px-3 text-[14px] leading-5 font-semibold text-[#4f647a] transition duration-200 ease-out hover:bg-[#f1f5fa]">
                  <ResetIcon />
                  Сбросить
                </button>
              ) : null}
              <button type="button" aria-pressed={docsEditing} aria-label={docsEditing ? "Завершить настройку экрана" : "Настроить экран"} onClick={() => setDocsEditing((open) => !open)} className={`flex h-11 items-center gap-2 rounded-[12px] border px-3 text-[14px] leading-5 font-semibold transition duration-200 ease-out ${docsEditing ? "border-transparent bg-[var(--brand-soft)] text-[var(--brand)] hover:bg-[var(--brand-soft-strong)]" : "border-[#dfe8f2] bg-white text-[#16324d] hover:bg-[#f1f5fa] hover:text-[var(--brand)]"}`}>
                {docsEditing ? <DoneIcon /> : <TuneIcon />}
                {docsEditing ? "Готово" : "Настроить"}
              </button>
            </div>
          </div>
          {docsLayout.order.map((id, index) => (
            <DocsBlockFrame
              key={id}
              id={id}
              index={index}
              total={docsLayout.order.length}
              editing={docsEditing}
              onHide={() => setDocsLayout((current) => hideDocsBlock(current, id))}
              onMove={(dir) => setDocsLayout((current) => ({ ...current, order: moveDocsBlock(current.order, id, dir) }))}
              onDrop={(from) => setDocsLayout((current) => ({ ...current, order: placeDocsBlock(current.order, from, id) }))}
            >
              {id === "banner" ? (
                <div className="relative flex flex-col gap-5 overflow-hidden rounded-[24px] bg-[linear-gradient(90deg,var(--brand-deep),var(--brand))] px-6 py-[23px] shadow-[0_1px_2px_rgba(11,31,51,0.06),0_5px_16px_rgba(7,47,80,0.14)] min-[800px]:flex-row min-[800px]:items-center">
                  <div className="pointer-events-none absolute inset-y-0 right-10 hidden w-[410px] overflow-hidden min-[900px]:block">
                    <img src="/documents/banner-waves.svg" width={507.578} height={403.033} alt="" className="max-w-none" style={{ marginLeft: 70, marginTop: -108 }} />
                    <img src="/documents/banner-doc.svg" width={95.3} height={110.3} alt="" className="absolute max-w-none" style={{ right: 116, top: 28, transform: "rotate(-12deg)" }} />
                  </div>
                  <div className="relative z-10 flex min-w-0 flex-1 flex-col gap-1.5">
                    <p className="flex w-fit items-center gap-2 rounded-full bg-[var(--brand-glow)] py-[3px] pr-[9px] pl-2 text-[11px] leading-[17px] font-bold tracking-[0.12px] text-[var(--brand-on-dark)]">
                      <img src="/documents/banner-check.svg" width={11.8333} height={12.5} alt="" className="max-w-none" />
                      Проверка комплекта
                    </p>
                    <p className="text-[29px] leading-[37px] font-extrabold tracking-[-0.48px] text-white">Подготовьте комплект к отправке</p>
                    <p className="text-[14px] leading-[21px] font-medium text-[var(--brand-on-dark-muted)]">{productName} покажет, каких документов не хватает.</p>
                  </div>
                  <button ref={checkButton} type="button" onClick={() => setUploadOpen(true)} className="relative z-10 h-14 w-full shrink-0 rounded-[13px] border border-[var(--brand-border)] bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] px-5 text-[16px] leading-6 font-semibold whitespace-nowrap text-white shadow-[0_3px_5px_rgba(6,25,46,0.24)] min-[800px]:w-auto">Загрузить документ</button>
                </div>
              ) : id === "stats" ? (
                <div className="grid grid-cols-1 gap-[14px] min-[800px]:grid-cols-3">
                  <Stat title="В работе" value={String(totalCount)} note="Все комплекты" icon="/documents/stat-work.svg" iconWidth={15.4062} iconHeight={13.9896} filled={bar(totalCount, totalCount)} color="var(--brand)" />
                  <Stat title="На проверке" value={String(reviewCount)} note="Ожидают вашего решения" icon="/documents/stat-review.svg" iconWidth={13.9896} iconHeight={13.9896} filled={bar(reviewCount, totalCount)} color="var(--brand-deep)" />
                  <Stat title="Готовые" value={String(readyCount)} note="Можно передать дальше" icon="/documents/stat-ready.svg" iconWidth={13.9896} iconHeight={13.9896} filled={bar(readyCount, totalCount)} color="var(--brand)" />
                </div>
              ) : (
                <div className="flex flex-col gap-2.5">
                  <div className="flex flex-col gap-3 min-[800px]:flex-row min-[800px]:items-center">
                    <h2 className="min-w-0 flex-1 text-[24px] leading-[31px] font-extrabold tracking-[-0.45px]">Последние комплекты</h2>
                    <div className="flex w-fit gap-1 rounded-[12px] border border-[#dfe8f2] bg-[#f1f5fa] p-1">
                      {filters.map((item) => (
                        <button key={item.id} type="button" aria-pressed={filter === item.id} onClick={() => setFilter(item.id)} className={`rounded-[8px] px-2.5 py-2.5 text-[14px] leading-5 ${filter === item.id ? "bg-white font-bold text-[var(--brand)] shadow-[0_1px_3px_rgba(17,45,72,0.09)]" : "font-semibold text-[#4f647a]"}`}>{item.label}</button>
                      ))}
                    </div>
                  </div>
                  <div className="overflow-hidden rounded-[22px] border border-[#dfe8f2] bg-white shadow-[0_3px_10px_rgba(16,41,68,0.05)]">
                    <div className="flex items-center gap-3 border-b border-[#dfe8f2] bg-[#f1f5fa] px-5 py-4">
                      <p className="min-w-0 flex-1 text-[14px] leading-5 font-bold text-[#5d6f82]">Документ</p>
                      <p className="w-[104px] shrink-0 text-[13px] leading-[19px] font-semibold text-[#5d6f82]">Дата</p>
                      <p className="w-[120px] shrink-0 text-[12px] leading-[18px] font-semibold text-[#5d6f82]">Статус</p>
                    </div>
                    {listError ? <p className="px-5 py-4 text-[14px] leading-5 font-medium text-[#9b2c2c]">{listError}</p> : items && rows.length === 0 ? <p className="px-5 py-4 text-[14px] leading-5 font-medium text-[#5d6f82]">Документов пока нет.</p> : rows.map((item) => (
                      <button key={item.id} type="button" onClick={() => setCardId(Number(item.id))} className={`flex w-full items-center gap-3 border-b border-[#dfe8f2] px-5 py-4 text-left last:border-b-0 hover:bg-[#f3f7fc] ${item.status === "review" ? "bg-[#f8fbff]" : "bg-white"}`}>
                        <p className="min-w-0 flex-1 text-[14px] leading-5 font-bold">{item.name}</p>
                        <p className="w-[104px] shrink-0 text-[13px] leading-[19px] font-semibold text-[#5d6f82]">{item.date}</p>
                        <StatusBadge status={item.status} />
                      </button>
                    ))}
                  </div>
                </div>
              )}
            </DocsBlockFrame>
          ))}
          {docsEditing && docsLayout.hidden.length > 0 ? (
            <div className="flex flex-col gap-3 rounded-[22px] border border-dashed border-[#ccd9e6] bg-white px-5 py-4">
              <p className="text-[14px] leading-5 font-bold">Скрытые блоки</p>
              <div className="flex flex-col gap-2">
                {docsLayout.hidden.map((id) => (
                  <div key={id} className="flex items-center gap-3">
                    <p className="min-w-0 flex-1 text-[14px] leading-5 font-semibold">{DOCS_BLOCK_LABEL[id]}</p>
                    <button type="button" onClick={() => setDocsLayout((current) => showDocsBlock(current, id))} className="h-9 rounded-[10px] border border-[#dfe8f2] bg-[#f8fbff] px-3 text-[13px] leading-[19px] font-semibold text-[var(--brand)]">Показать</button>
                  </div>
                ))}
              </div>
            </div>
          ) : null}
          {!docsEditing && docsLayout.order.length === 0 ? (
            <p className="rounded-[22px] border border-[#dfe8f2] bg-white px-5 py-4 text-[14px] leading-5 font-medium text-[#5d6f82]">Все блоки скрыты. Нажмите «Настроить экран», чтобы вернуть их.</p>
          ) : null}
          {toast ? (
            <div className="flex w-full max-w-[380px] items-start gap-3 rounded-[18px] border border-[#dfe8f2] bg-white p-4 shadow-[0_2px_4.5px_rgba(17,45,72,0.05)]">
              <span className="flex rounded-[8px] bg-[var(--brand-soft)] p-1.5">
                <img src="/documents/toast-bang.svg" width={20} height={20} alt="" className="max-w-none" />
              </span>
              <div className="min-w-0 flex-1">
                <p className="text-[15px] leading-[21px] font-bold">{toast.title}</p>
                <p className="mt-1 text-[13px] leading-[19px] font-normal text-[#5d6f82]">{toast.text}</p>
              </div>
              <button type="button" aria-label="Закрыть" onClick={() => setToast(null)} className="shrink-0">
                <img src="/documents/toast-close.svg" width={16} height={16} alt="" className="max-w-none" />
              </button>
            </div>
          ) : null}
          </div> : section === "search" ? (
            <ArchiveSearch />
          ) : section === "checks" ? (
            <div key="checks" className="workspace-swap flex flex-col gap-[18px]">
              <div className="flex flex-col gap-1">
                <h1 className="text-[clamp(36px,6vw,49px)] leading-[1.2] font-extrabold tracking-[-1.8px] min-[1100px]:leading-[59px]">Проверки</h1>
                <p className="text-[15px] leading-[22px] font-medium text-[#4f647a]">Замечания по комплектам, которые уже загружены.</p>
              </div>
              <div className="overflow-hidden rounded-[22px] border border-[#dfe8f2] bg-white shadow-[0_3px_10px_rgba(16,41,68,0.05)]">
                {checksError ? <p className="px-5 py-4 text-[14px] leading-5 font-medium text-[#9b2c2c]">{checksError}</p> : checks && checks.length === 0 ? <p className="px-5 py-4 text-[14px] leading-5 font-medium text-[#5d6f82]">Проверок пока нет.</p> : (checks ?? []).map((item) => (
                  <button key={item.documentId} type="button" onClick={() => setCardId(item.documentId)} className="flex w-full flex-col gap-1 border-b border-[#dfe8f2] px-5 py-4 text-left last:border-b-0 hover:bg-[#f3f7fc]">
                    <span className="flex items-center gap-3">
                      <span className="min-w-0 flex-1 text-[14px] leading-5 font-bold">{displayName(item.fileName)}</span>
                      <span className="w-[104px] shrink-0 text-[13px] leading-[19px] font-semibold text-[#5d6f82]">{formatDate(item.createdAt)}</span>
                      <StatusBadge status={item.status === "checked" ? "checked" : "review"} />
                    </span>
                    {item.summary ? <span className="text-[13px] leading-5 font-medium text-[#4f647a]">{item.summary}</span> : null}
                  </button>
                ))}
              </div>
            </div>
          ) : section !== "drafts" ? (
            <div key={section} className="workspace-swap flex flex-col gap-1">
              <h1 className="text-[clamp(36px,6vw,49px)] leading-[1.2] font-extrabold tracking-[-1.8px] min-[1100px]:leading-[59px]">{active.label}</h1>
            </div>
          ) : null}
          <div className={section === "drafts" ? "workspace-swap flex min-h-0 flex-1 flex-col" : "hidden"}>
            <DraftsEditor visible={section === "drafts"} onName={setDraftName} />
          </div>
        </section>
      </div>
      <WorkspaceDock section={section} onSelect={selectSection} />
      {uploadOpen ? <UploadDialog onClose={closeUpload} onUpload={upload} /> : null}
      {cardId !== null ? <DocumentCardDialog id={cardId} onClose={() => setCardId(null)} /> : null}
    </div>
  );
}

function isDocsBlockId(value: string): value is DocsBlockId {
  return DOCS_BLOCK_IDS.includes(value as DocsBlockId);
}

function readDocsLayout(): DocsLayout {
  try {
    const raw = window.localStorage.getItem(DOCS_LAYOUT_KEY);
    if (!raw) return DEFAULT_DOCS_LAYOUT;
    const parsed = JSON.parse(raw) as { order?: unknown; hidden?: unknown };
    const seen = new Set<DocsBlockId>();
    const order = (Array.isArray(parsed.order) ? parsed.order : []).filter((id): id is DocsBlockId => typeof id === "string" && isDocsBlockId(id) && !seen.has(id) && (seen.add(id), true));
    const hidden = (Array.isArray(parsed.hidden) ? parsed.hidden : []).filter((id): id is DocsBlockId => typeof id === "string" && isDocsBlockId(id) && !seen.has(id) && (seen.add(id), true));
    for (const id of DOCS_BLOCK_IDS) {
      if (!seen.has(id)) order.push(id);
    }
    return { order, hidden };
  } catch {
    return DEFAULT_DOCS_LAYOUT;
  }
}

function writeDocsLayout(layout: DocsLayout) {
  try {
    window.localStorage.setItem(DOCS_LAYOUT_KEY, JSON.stringify(layout));
  } catch {
    /* ignore quota / private mode */
  }
}

function moveDocsBlock(order: DocsBlockId[], id: DocsBlockId, dir: -1 | 1) {
  const index = order.indexOf(id);
  const nextIndex = index + dir;
  if (index < 0 || nextIndex < 0 || nextIndex >= order.length) return order;
  const next = order.slice();
  [next[index], next[nextIndex]] = [next[nextIndex], next[index]];
  return next;
}

function placeDocsBlock(order: DocsBlockId[], from: string, to: DocsBlockId) {
  if (!isDocsBlockId(from) || from === to || !order.includes(from)) return order;
  const next = order.filter((id) => id !== from);
  next.splice(next.indexOf(to), 0, from);
  return next;
}

function hideDocsBlock(layout: DocsLayout, id: DocsBlockId): DocsLayout {
  if (layout.hidden.includes(id)) return layout;
  return { order: layout.order.filter((item) => item !== id), hidden: [...layout.hidden, id] };
}

function showDocsBlock(layout: DocsLayout, id: DocsBlockId): DocsLayout {
  if (layout.order.includes(id)) return { ...layout, hidden: layout.hidden.filter((item) => item !== id) };
  return { order: [...layout.order, id], hidden: layout.hidden.filter((item) => item !== id) };
}

function DocsBlockFrame({
  id,
  index,
  total,
  editing,
  onHide,
  onMove,
  onDrop,
  children,
}: {
  id: DocsBlockId;
  index: number;
  total: number;
  editing: boolean;
  onHide: () => void;
  onMove: (dir: -1 | 1) => void;
  onDrop: (from: string) => void;
  children: ReactNode;
}) {
  const [over, setOver] = useState(false);
  return (
    <div
      onDragOver={editing ? (event) => { event.preventDefault(); setOver(true); } : undefined}
      onDragLeave={editing ? () => setOver(false) : undefined}
      onDrop={editing ? (event) => {
        event.preventDefault();
        setOver(false);
        onDrop(event.dataTransfer.getData("text/plain"));
      } : undefined}
      className={editing ? `rounded-[26px] p-1.5 ${over ? "bg-[var(--brand-soft)] ring-2 ring-[var(--brand)]" : "bg-[#eef3f8]"}` : undefined}
    >
      {editing ? (
        <div className="mb-2 flex items-center gap-2 px-1">
          <button
            type="button"
            draggable
            aria-label={`Перетащить блок «${DOCS_BLOCK_LABEL[id]}»`}
            onDragStart={(event) => {
              event.dataTransfer.setData("text/plain", id);
              event.dataTransfer.effectAllowed = "move";
            }}
            className="flex size-9 shrink-0 cursor-grab items-center justify-center rounded-[10px] border border-[#dfe8f2] bg-white active:cursor-grabbing"
          >
            <span className="grid grid-cols-2 gap-[3px]">
              {Array.from({ length: 6 }, (_, dot) => <span key={dot} className="size-[3px] rounded-full bg-[#5d6f82]" />)}
            </span>
          </button>
          <p className="min-w-0 flex-1 text-[13px] leading-5 font-bold">{DOCS_BLOCK_LABEL[id]}</p>
          <button type="button" aria-label="Выше" disabled={index === 0} onClick={() => onMove(-1)} className="flex size-9 items-center justify-center rounded-[10px] border border-[#dfe8f2] bg-white text-[15px] font-bold text-[#4f647a] disabled:opacity-35">↑</button>
          <button type="button" aria-label="Ниже" disabled={index === total - 1} onClick={() => onMove(1)} className="flex size-9 items-center justify-center rounded-[10px] border border-[#dfe8f2] bg-white text-[15px] font-bold text-[#4f647a] disabled:opacity-35">↓</button>
          <button type="button" onClick={onHide} className="h-9 rounded-[10px] border border-[#dfe8f2] bg-white px-3 text-[13px] leading-[19px] font-semibold text-[#9b2c2c]">Скрыть</button>
        </div>
      ) : null}
      {children}
    </div>
  );
}

function WorkspaceDock({ section, onSelect }: { section: Section; onSelect: (id: Section) => void }) {
  const root = useRef<HTMLElement>(null);
  const pill = useRef<HTMLSpanElement>(null);
  const placed = useRef(false);

  useGSAP(() => {
    const navRoot = root.current;
    const marker = pill.current;
    if (!navRoot || !marker) return;
    const icon = navRoot.querySelector(`[data-dock-icon="${section}"]`);
    if (!(icon instanceof HTMLElement)) return;
    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const move = (animate: boolean) => {
      const from = navRoot.getBoundingClientRect();
      const to = icon.getBoundingClientRect();
      const next = { x: to.left - from.left, y: to.top - from.top, width: to.width, height: to.height, autoAlpha: 1 };
      if (!animate || reduced) gsap.set(marker, next);
      else gsap.to(marker, { ...next, duration: 0.38, ease: "power3.out", overwrite: "auto" });
    };
    move(placed.current);
    if (placed.current && !reduced) {
      gsap.fromTo(icon, { scale: 0.86 }, { scale: 1, duration: 0.32, ease: "back.out(1.6)", overwrite: "auto" });
    }
    placed.current = true;
    const onResize = () => move(false);
    window.addEventListener("resize", onResize);
    return () => window.removeEventListener("resize", onResize);
  }, { dependencies: [section], scope: root });

  return (
    <nav ref={root} aria-label="Рабочее пространство" className="relative shrink-0 border-t border-[#dfe8f2] bg-white px-1 pt-1.5 pb-[max(8px,env(safe-area-inset-bottom))] min-[1100px]:hidden">
      <span ref={pill} aria-hidden className="pointer-events-none invisible absolute top-0 left-0 z-0 size-8 rounded-[10px] bg-[var(--brand-soft)]" />
      <div className="relative z-10 grid grid-cols-5">
        {nav.map((item) => {
          const selected = item.id === section;
          return (
            <button
              key={item.id}
              type="button"
              aria-current={selected ? "page" : undefined}
              onClick={() => onSelect(item.id)}
              className={`flex min-w-0 flex-col items-center gap-1 rounded-[12px] px-1 py-1 transition-colors duration-200 ${selected ? "text-[var(--brand)]" : "text-[#5d6f82]"}`}
            >
              <span data-dock-icon={item.id} className="flex size-8 items-center justify-center rounded-[10px]">
                <img src={item.icon} width={18} height={18} alt="" className="max-w-none" />
              </span>
              <span className={`max-w-full truncate text-[11px] leading-[14px] ${selected ? "font-bold" : "font-semibold"}`}>{item.label}</span>
            </button>
          );
        })}
      </div>
    </nav>
  );
}

function WorkspaceNav({ section, onSelect }: { section: Section; onSelect: (id: Section) => void }) {
  const sectionIndex = Math.max(0, nav.findIndex((item) => item.id === section));
  return (
    <nav className="flex flex-col gap-1 rounded-[20px] border border-[#dfe8f2] bg-white p-3 shadow-[0_2px_4px_rgba(10,32,54,0.05)]">
      <p className="px-1 text-[12px] leading-[18px] font-semibold text-[#5d6f82]">Рабочее пространство</p>
      <div className="relative flex flex-col gap-1">
        <span aria-hidden className="nav-indicator pointer-events-none absolute inset-x-0 top-0 h-11 rounded-[10px] bg-[var(--brand-soft)] transition-transform duration-300 ease-[cubic-bezier(0.22,1,0.36,1)]" style={{ transform: `translateY(${sectionIndex * 48}px)` }} />
        {nav.map((item) => {
          const selected = item.id === section;
          return (
            <button key={item.id} type="button" aria-current={selected ? "page" : undefined} onClick={() => onSelect(item.id)} className={`nav-item group relative z-10 flex h-11 cursor-pointer items-center gap-3 rounded-[10px] py-2 pr-2 pl-3 text-left transition-[background-color,color,transform] duration-200 ease-out ${selected ? "text-[var(--brand)] hover:bg-[var(--brand-soft-strong)]" : "text-[#0b1f33] hover:bg-[var(--brand-mist)] hover:text-[var(--brand)]"}`}>
              <img src={item.icon} width={item.width} height={item.height} alt="" className={`max-w-none transition-transform duration-200 ease-out ${selected ? "scale-110 group-hover:scale-125" : "scale-100 group-hover:scale-110 group-hover:-translate-y-px"}`} />
              <span className="text-[14px] leading-5 font-semibold transition-transform duration-200 ease-out group-hover:translate-x-0.5">{item.label}</span>
            </button>
          );
        })}
      </div>
    </nav>
  );
}

function UploadDialog({ onClose, onUpload }: { onClose: () => void; onUpload: (file: File) => Promise<string | void> }) {
  const [file, setFile] = useState<File | null>(null);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");
  const [dragging, setDragging] = useState(false);
  const input = useRef<HTMLInputElement>(null);
  const panel = useRef<HTMLDivElement>(null);

  useEffect(() => {
    panel.current?.focus();
    function onKey(event: KeyboardEvent) {
      if (event.key === "Escape") onClose();
    }
    document.addEventListener("keydown", onKey);
    const root = document.documentElement;
    const gap = window.innerWidth - root.clientWidth;
    const overflow = root.style.overflow;
    const padding = root.style.paddingRight;
    root.style.overflow = "hidden";
    if (gap > 0) root.style.paddingRight = `${gap}px`;
    return () => {
      document.removeEventListener("keydown", onKey);
      root.style.overflow = overflow;
      root.style.paddingRight = padding;
    };
  }, [onClose]);

  function take(next: File | undefined) {
    if (!next) return;
    const pdf = next.type === "application/pdf" || next.name.toLowerCase().endsWith(".pdf");
    if (!pdf) {
      setFile(null);
      setError("Выберите файл в формате PDF.");
      return;
    }
    if (next.size > 20 * 1024 * 1024) {
      setFile(null);
      setError("Файл больше 20 МБ.");
      return;
    }
    setError("");
    setFile(next);
  }

  async function send() {
    if (!file || pending) return;
    setPending(true);
    setError("");
    const message = await onUpload(file);
    setPending(false);
    if (message) setError(message);
  }

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-[rgba(11,31,51,0.45)] px-4 py-8" onClick={onClose}>
      <div
        ref={panel}
        role="dialog"
        aria-modal="true"
        aria-labelledby="upload-title"
        tabIndex={-1}
        onClick={(event) => event.stopPropagation()}
        className="flex w-full max-w-[480px] flex-col gap-5 rounded-[24px] border border-[#dfe8f2] bg-white p-6 shadow-[0_12px_40px_rgba(11,31,51,0.18)] outline-none min-[480px]:p-7"
      >
        <div className="flex items-start gap-3">
          <div className="min-w-0 flex-1">
            <p className="text-[12px] leading-[18px] font-bold tracking-[0.12px] text-[var(--brand)]">Проверка комплекта</p>
            <h2 id="upload-title" className="mt-1 text-[24px] leading-[31px] font-extrabold tracking-[-0.45px]">Загрузите документ</h2>
            <p className="mt-1 text-[14px] leading-[21px] font-medium text-[#4f647a]">PDF попадёт в проверку комплекта. {productName} покажет, чего не хватает.</p>
          </div>
          <button type="button" aria-label="Закрыть" onClick={onClose} className="flex size-8 shrink-0 items-center justify-center rounded-[10px] bg-[#f1f5fa]">
            <img src="/documents/toast-close.svg" width={16} height={16} alt="" className="max-w-none" />
          </button>
        </div>
        <div
          onDragOver={(event) => { event.preventDefault(); setDragging(true); }}
          onDragLeave={() => setDragging(false)}
          onDrop={(event) => { event.preventDefault(); setDragging(false); take(event.dataTransfer.files[0]); }}
          className={`flex flex-col items-center gap-3 rounded-[18px] border border-dashed px-5 py-7 text-center ${dragging ? "border-[var(--brand)] bg-[var(--brand-soft)]" : "border-[#ccd9e6] bg-[#f8fbff]"}`}
        >
          <span className="pointer-events-none flex size-11 items-center justify-center rounded-[12px] bg-[var(--brand-soft)]">
            <img src="/documents/nav-doc.svg" width={20} height={20} alt="" className="max-w-none" />
          </span>
          <div className="pointer-events-none">
            <p className="text-[15px] leading-[21px] font-bold">Перетащите PDF сюда</p>
            <p className="mt-1 text-[13px] leading-[19px] font-medium text-[#5d6f82]">или выберите файл на компьютере. До 20 МБ.</p>
          </div>
          <button type="button" onClick={() => input.current?.click()} className="h-10 rounded-[12px] border border-[#dfe8f2] bg-white px-4 text-[14px] leading-5 font-semibold text-[var(--brand)]">Выбрать файл</button>
          <input ref={input} type="file" accept="application/pdf,.pdf" className="sr-only" onChange={(event) => { take(event.target.files?.[0]); event.target.value = ""; }} />
        </div>
        {file ? (
          <div className="flex items-center gap-3 rounded-[14px] border border-[#dfe8f2] bg-white px-3 py-2.5">
            <span className="flex size-9 shrink-0 items-center justify-center rounded-[10px] bg-[var(--brand-soft)] text-[11px] font-bold text-[var(--brand)]">PDF</span>
            <span className="min-w-0 flex-1">
              <span className="block truncate text-[14px] leading-5 font-bold">{file.name}</span>
              <span className="block text-[12px] leading-[18px] font-medium text-[#5d6f82]">{fileSize(file.size)}</span>
            </span>
            <button type="button" onClick={() => setFile(null)} className="text-[13px] leading-[19px] font-semibold text-[#9b2c2c]">Убрать</button>
          </div>
        ) : null}
        {error ? <p className="text-[13px] leading-[18px] font-medium text-[#9b2c2c]">{error}</p> : null}
        <div className="flex flex-col-reverse gap-2 min-[480px]:flex-row min-[480px]:justify-end">
          <button type="button" onClick={onClose} className="h-12 rounded-[13px] border border-[#dfe8f2] bg-white px-4 text-[15px] leading-6 font-semibold text-[#4f647a]">Отмена</button>
          <button type="button" disabled={!file || pending} onClick={send} className="h-12 rounded-[13px] border border-[var(--brand-border)] bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] px-4 text-[15px] leading-6 font-semibold text-white shadow-[0_3px_5px_rgba(6,25,46,0.18)] disabled:cursor-not-allowed disabled:opacity-60">{pending ? "Отправка…" : "Отправить на проверку"}</button>
        </div>
      </div>
    </div>
  );
}

function toRow(item: DocumentItem): Row {
  return { id: String(item.id), name: displayName(item.fileName), date: formatDate(item.createdAt), status: item.status };
}

function displayName(fileName: string) {
  return fileName.replace(/\.pdf$/i, "") || "Документ";
}

function formatDate(value: string) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return "";
  return date.toLocaleDateString("ru-RU");
}

function bar(count: number, total: number) {
  if (count <= 0 || total <= 0) return 0;
  return Math.max(1, Math.round((count / total) * 16));
}

function fileSize(bytes: number) {
  if (bytes < 1024) return `${bytes} Б`;
  if (bytes < 1024 * 1024) return `${Math.max(1, Math.round(bytes / 1024))} КБ`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} МБ`;
}

function Stat({ title, value, note, icon, iconWidth, iconHeight, filled, color }: { title: string; value: string; note: string; icon: string; iconWidth: number; iconHeight: number; filled: number; color: string }) {
  return (
    <article className="flex flex-col gap-[7px] rounded-[24px] border border-[#dfe8f2] bg-white px-[18px] py-[13px] shadow-[0_1px_2px_rgba(17,45,72,0.04),0_3px_10px_rgba(17,45,72,0.06)]">
      <div className="flex items-center justify-between">
        <p className="text-[13px] leading-5 font-bold">{title}</p>
        <span className="flex size-8 items-center justify-center rounded-[10px] bg-[var(--brand-soft)]">
          <img src={icon} width={iconWidth} height={iconHeight} alt="" className="max-w-none" />
        </span>
      </div>
      <p className="text-[34px] leading-[38px] font-extrabold tracking-[-0.65px]">{value}</p>
      <p className="text-[12px] leading-[17px] font-medium text-[#4f647a]">{note}</p>
      <div className="flex w-full gap-[2px]">
        {Array.from({ length: 16 }, (_, index) => (
          <span key={index} className="h-[3px] min-w-0 flex-1 rounded-[2px]" style={{ background: index < filled ? color : "#dfe8f2" }} />
        ))}
      </div>
    </article>
  );
}

function TuneIcon() {
  return (
    <svg width="18" height="18" viewBox="0 0 20 20" fill="none" aria-hidden className="max-w-none">
      <path d="M3.5 5.5h13M3.5 10h13M3.5 14.5h13" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
      <circle cx="8" cy="5.5" r="1.85" fill="white" stroke="currentColor" strokeWidth="1.5" />
      <circle cx="13" cy="10" r="1.85" fill="white" stroke="currentColor" strokeWidth="1.5" />
      <circle cx="7.5" cy="14.5" r="1.85" fill="white" stroke="currentColor" strokeWidth="1.5" />
    </svg>
  );
}

function DoneIcon() {
  return (
    <svg width="18" height="18" viewBox="0 0 20 20" fill="none" aria-hidden className="max-w-none">
      <path d="M4 10.2 8 14.2 16.2 6" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

function ResetIcon() {
  return (
    <svg width="18" height="18" viewBox="0 0 20 20" fill="none" aria-hidden className="max-w-none">
      <path d="M4.2 8.2A6 6 0 1 1 4 12" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
      <path d="M4 4.8v3.6h3.6" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

function StatusBadge({ status }: { status: Status }) {
  const checked = status === "checked";
  return (
    <span className={`flex h-7 w-[120px] shrink-0 items-center gap-1 rounded-full p-1.5 ${checked ? "bg-[var(--brand-soft)] text-[var(--brand)]" : "bg-[#f1f5fa] text-[#5d6f82]"}`}>
      <img src={checked ? "/documents/status-check.svg" : "/documents/status-clock.svg"} width={14} height={14} alt="" className="max-w-none" />
      <span className="text-[12px] leading-[18px] font-semibold whitespace-nowrap">{checked ? "Проверен" : "На проверке"}</span>
    </span>
  );
}
