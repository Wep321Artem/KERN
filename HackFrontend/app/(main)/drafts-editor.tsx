"use client";

import { useEffect, useRef, useState, useSyncExternalStore, type ReactNode } from "react";
import JSZip from "jszip";
import { deleteDraft, expandDraft, loadDraft, reviewDraft, saveDraft, type DraftPassport } from "../drafts";
import { adaptHint, suggestHints, type Hints, type RegionalPractice } from "../hints";
import { downloadDocx } from "./draft-docx";

const emptyPassport: DraftPassport = {
  type: "Не определён",
  budget: "Не найден",
  dates: "Не найдены",
  validity: "Не указан",
  summary: "Добавьте текст черновика, чтобы получить выжимку.",
};

type Kind = "critical" | "spelling" | "space" | "reference";
type Issue = { id: string; kind: Kind; quote: string; suggestion: string | null; note: string };
type Match = Issue & { start: number; end: number };
type KindFilter = "all" | Kind;
type Paper = { width: number; height: number; top: number; right: number; bottom: number; left: number };

const defaultPaper: Paper = { width: 794, height: 1123, top: 96, right: 96, bottom: 96, left: 96 };
const gostPaper: Paper = { width: 794, height: 1123, top: 76, right: 38, bottom: 76, left: 113 };

const word = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
const months = "января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря";
const letter = "А-Яа-яЁё";

const t9Key = "draft-t9";
const t9Event = "draft-t9-change";
const hintDebounceMs = 500;

function t9Enabled() {
  return window.localStorage.getItem(t9Key) !== "off";
}

function subscribeT9(onChange: () => void) {
  window.addEventListener(t9Event, onChange);
  window.addEventListener("storage", onChange);
  return () => {
    window.removeEventListener(t9Event, onChange);
    window.removeEventListener("storage", onChange);
  };
}

const kindMeta: { id: Kind; label: string }[] = [
  { id: "critical", label: "Критично" },
  { id: "spelling", label: "Орфография" },
  { id: "space", label: "Пробелы" },
  { id: "reference", label: "Ссылки" },
];

export function DraftsEditor({ onName, visible = true }: { onName: (name: string) => void; visible?: boolean }) {
  const sheets = useRef<HTMLDivElement>(null);
  const scroll = useRef<HTMLDivElement>(null);
  const pageRefs = useRef<(HTMLDivElement | null)[]>([]);
  const caret = useRef<number | null>(null);
  const opened = useRef(false);
  const input = useRef<HTMLInputElement>(null);
  const [ready, setReady] = useState(false);
  const [html, setHtml] = useState("");
  const [pages, setPages] = useState<string[]>([]);
  const [paper, setPaper] = useState<Paper>(defaultPaper);
  const [fontPx, setFontPx] = useState(16);
  const [header, setHeader] = useState("");
  const [footer, setFooter] = useState("");
  const [scale, setScale] = useState(1);
  const [sheetIndex, setSheetIndex] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [issues, setIssues] = useState<Issue[]>([]);
  const [fileName, setFileName] = useState("");
  const [filter, setFilter] = useState<KindFilter>("all");
  const [active, setActive] = useState<string | null>(null);
  const [dragging, setDragging] = useState(false);
  const [savedNote, setSavedNote] = useState("");
  const [rawText, setRawText] = useState("");
  const [loadingNote, setLoadingNote] = useState("");
  const [diffIssue, setDiffIssue] = useState<Issue | null>(null);
  const [pane, setPane] = useState<"doc" | "help">("doc");
  const [score, setScore] = useState(0);
  const [passport, setPassport] = useState<DraftPassport>(emptyPassport);
  const t9 = useSyncExternalStore(subscribeT9, t9Enabled, () => true);
  const [hints, setHints] = useState<Hints | null>(null);
  const [hintBusy, setHintBusy] = useState(false);
  const [hintNote, setHintNote] = useState("");
  const [snippet, setSnippet] = useState<string | null>(null);
  const [adapting, setAdapting] = useState<string | null>(null);
  const [inserted, setInserted] = useState("");
  const hintTimer = useRef<number | null>(null);
  const hintRun = useRef(0);
  const savedRange = useRef<Range | null>(null);

  async function open(file: File) {
    if (file.size > 20 * 1024 * 1024) {
      setError("Файл больше 20 МБ. Загрузите документ меньшего размера.");
      return;
    }
    const lower = file.name.toLowerCase();
    if (lower.endsWith(".pdf")) {
      setError("Для PDF пока нет текстового предпросмотра. Вставьте текст в поле «Набросал суть своими словами» или загрузите .docx.");
      return;
    }
    if (!lower.endsWith(".docx")) {
      setError("Поддерживаются .docx и .pdf до 20 МБ.");
      return;
    }
    opened.current = true;
    setBusy(true);
    setLoadingNote("ИИ анализирует структуру по ГОСТу...");
    setError("");
    try {
      const zip = await JSZip.loadAsync(await file.arrayBuffer());
      const read = await readDocx(zip);
      if (!read) {
        setError("В файле нет текста документа.");
        return;
      }
      setPaper(read.paper);
      setFontPx(read.fontPx);
      setHeader(read.header);
      setFooter(read.footer);
      const inspected = await inspectDraft(read.html, file.name);
      applyInspection(inspected, file.name);
      onName(file.name);
    } catch {
      setError("Не удалось открыть документ.");
    } finally {
      setBusy(false);
      setLoadingNote("");
    }
  }

  async function openRawText() {
    const plain = rawText.trim();
    if (!plain) {
      setError("Введите текст, чтобы запустить проверку.");
      return;
    }
    opened.current = true;
    setBusy(true);
    setLoadingNote("ИИ анализирует структуру по ГОСТу...");
    setError("");
    try {
      const expanded = await expandDraft(plain);
      if ("error" in expanded) {
        opened.current = false;
        setError(expanded.error);
        return;
      }
      setPaper(gostPaper);
      setFontPx(19);
      setHeader("");
      setFooter("");
      const inspected = await inspectDraft(expanded.html, expanded.fileName);
      applyInspection(inspected, expanded.fileName);
      onName(expanded.fileName.replace(/\.docx$/i, "") || "Черновик");
    } finally {
      setBusy(false);
      setLoadingNote("");
    }
  }

  useEffect(() => {
    let cancel = false;
    loadDraft().then(async (result) => {
      if (cancel || opened.current || "empty" in result) return;
      if ("error" in result) {
        setError(result.error);
        return;
      }
      const stored = takeMeta(result.draft.html);
      setPaper(stored.paper);
      setFontPx(stored.fontPx);
      setHeader(stored.header);
      setFooter(stored.footer);
      const inspected = await inspectDraft(stored.html, result.draft.fileName);
      if (cancel || opened.current) return;
      applyInspection(inspected, result.draft.fileName);
      onName(result.draft.fileName);
    });
    return () => { cancel = true; };
  }, [onName]);

  useEffect(() => {
    if (!visible || !ready || !html || pane === "help") return;
    const scroller = scroll.current;
    if (!scroller) return;
    const frame = requestAnimationFrame(() => {
      const available = Math.max(280, scroller.clientWidth - 32);
      setScale(Math.min(1, available / paper.width));
      setPages(splitPages(html, contentHeight(paper), paper.width, paper.left, paper.right, fontPx));
      scroller.scrollTop = 0;
      setSheetIndex(0);
    });
    return () => cancelAnimationFrame(frame);
  }, [visible, html, ready, paper, fontPx, pane]);

  useEffect(() => {
    pages.forEach((markup, index) => {
      const sheet = pageRefs.current[index];
      if (sheet && sheet.innerHTML !== markup) sheet.innerHTML = markup;
    });
    pageRefs.current.length = pages.length;
    if (caret.current != null && sheets.current) {
      restoreCaret(sheets.current, caret.current);
      caret.current = null;
    }
    const overflow = pageRefs.current.some((sheet) => sheet && sheet.scrollHeight > sheet.clientHeight + 2);
    if (!overflow || !sheets.current) return;
    const markup = pagesMarkup(sheets.current);
    const next = splitPages(markup, contentHeight(paper), paper.width, paper.left, paper.right, fontPx);
    if (next.length === pages.length && next.every((item, index) => item === pages[index])) return;
    caret.current = caretOffset(sheets.current);
    setPages(next);
  }, [pages, paper, fontPx]);

  function trackSheet() {
    const scroller = scroll.current;
    if (!scroller) return;
    const line = scroller.getBoundingClientRect().top + 28;
    let index = 0;
    scroller.querySelectorAll("article").forEach((article, item) => {
      if (article.getBoundingClientRect().top <= line) index = item;
    });
    setSheetIndex(index);
  }

  function reflow(keepCaret: boolean) {
    const root = sheets.current;
    if (!root) return;
    const next = splitPages(pagesMarkup(root), contentHeight(paper), paper.width, paper.left, paper.right, fontPx);
    if (next.length === pages.length && next.every((item, index) => item === pages[index])) return;
    if (keepCaret) caret.current = caretOffset(root);
    setPages(next);
  }

  function reflowIfNeeded() {
    const overflow = pageRefs.current.some((sheet) => sheet && sheet.scrollHeight > sheet.clientHeight + 2);
    if (overflow) reflow(true);
  }

  useEffect(() => {
    function remember() {
      const selection = window.getSelection();
      if (!selection || selection.rangeCount === 0) return;
      const range = selection.getRangeAt(0);
      if (pageOf(range.startContainer) && sheets.current?.contains(range.startContainer)) savedRange.current = range.cloneRange();
    }
    document.addEventListener("selectionchange", remember);
    return () => {
      document.removeEventListener("selectionchange", remember);
      if (hintTimer.current != null) window.clearTimeout(hintTimer.current);
    };
  }, []);

  function resetHints() {
    if (hintTimer.current != null) window.clearTimeout(hintTimer.current);
    hintRun.current += 1;
    savedRange.current = null;
    setHints(null);
    setHintBusy(false);
    setHintNote("");
    setSnippet(null);
    setInserted("");
  }

  function toggleT9(on: boolean) {
    window.localStorage.setItem(t9Key, on ? "on" : "off");
    window.dispatchEvent(new Event(t9Event));
    if (hintTimer.current != null) window.clearTimeout(hintTimer.current);
    hintRun.current += 1;
    setHintBusy(false);
    setHintNote("");
    setInserted("");
    if (!on) {
      setHints(null);
      setSnippet(null);
    } else scheduleHints(0);
  }

  function scheduleHints(delay = hintDebounceMs) {
    if (!t9Enabled()) return;
    if (hintTimer.current != null) window.clearTimeout(hintTimer.current);
    hintTimer.current = window.setTimeout(() => void runHints(), delay);
  }

  async function runHints() {
    const root = sheets.current;
    if (!root || !t9Enabled()) return;
    const text = textBeforeCaret(root, savedRange.current);
    const run = ++hintRun.current;
    setHintBusy(true);
    const result = await suggestHints(text, hintDebounceMs);
    if (run !== hintRun.current) return;
    setHintBusy(false);
    if ("error" in result) {
      setHintNote(result.error);
      return;
    }
    setHintNote("");
    setHints(result.hints);
    setInserted("");
  }

  async function adaptAndInsert(item: RegionalPractice) {
    if (adapting) return;
    setAdapting(item.file);
    setHintNote("");
    setInserted("");
    const result = await adaptHint(item.file, item.text);
    setAdapting(null);
    if ("error" in result) {
      setHintNote(result.error);
      return;
    }
    if (!insertAtCaret(result.adapted.text)) {
      setHintNote("Поставьте курсор в документ и повторите.");
      return;
    }
    const swap = `${item.region} → ${result.adapted.targetRegion}`;
    setInserted(result.adapted.mode === "llm"
      ? `Вставлено. Регион заменён моделью Qwen: ${swap}.`
      : `Вставлено. Регион заменён по правилам (модель недоступна): ${swap}.`);
  }

  function insertAtCaret(text: string) {
    const root = sheets.current;
    if (!root) return false;
    let range = savedRange.current?.cloneRange() ?? null;
    if (!range || !range.startContainer.isConnected || !pageOf(range.startContainer)) {
      const last = [...root.querySelectorAll<HTMLElement>(".draft-page")].at(-1);
      if (!last) return false;
      range = document.createRange();
      range.selectNodeContents(last);
    }
    range.collapse(false);
    const page = pageOf(range.startContainer)!;
    const start = range.startContainer instanceof Element ? range.startContainer : range.startContainer.parentElement;
    const block = start?.closest<HTMLElement>("p, li, h1, h2, h3, h4");
    const scope = block && page.contains(block) ? block : page;
    const probe = document.createRange();
    probe.selectNodeContents(scope);
    probe.setEnd(range.startContainer, range.startOffset);
    const before = probe.toString().slice(-1);
    probe.selectNodeContents(scope);
    probe.setStart(range.startContainer, range.startOffset);
    const rest = probe.toString();
    const after = rest.slice(0, 1);
    const piece = document.createElement("span");
    piece.className = "t9-inserted";
    if (block && scope === block && !rest.trim() && block.textContent?.trim()) {
      const paragraph = document.createElement(block.tagName);
      for (const name of ["style", "class"]) {
        const value = block.getAttribute(name);
        if (value) paragraph.setAttribute(name, value);
      }
      piece.textContent = text;
      paragraph.append(piece);
      block.after(paragraph);
    } else {
      piece.textContent = `${before && !/\s/.test(before) ? " " : ""}${text}${after && !/[\s.,;:)]/.test(after) ? " " : ""}`;
      range.insertNode(piece);
    }
    const caretAfter = document.createRange();
    caretAfter.setStartAfter(piece);
    caretAfter.collapse(true);
    const selection = window.getSelection();
    selection?.removeAllRanges();
    selection?.addRange(caretAfter);
    savedRange.current = caretAfter.cloneRange();
    setPane("doc");
    requestAnimationFrame(() => piece.scrollIntoView({ block: "center", behavior: "smooth" }));
    window.setTimeout(() => {
      sheets.current?.querySelectorAll(".t9-inserted").forEach((node) => node.replaceWith(document.createTextNode(node.textContent ?? "")));
    }, 1800);
    reflowIfNeeded();
    return true;
  }

  async function download() {
    const root = sheets.current;
    if (!root || busy) return;
    const clean = root.cloneNode(true) as HTMLElement;
    clean.querySelectorAll("mark[data-issue]").forEach((mark) => mark.replaceWith(mark.textContent ?? ""));
    const pages = [...clean.querySelectorAll<HTMLElement>(".draft-page")].map((sheet) => sheet.innerHTML).join("");
    setError("");
    try {
      await downloadDocx(fileName || "Черновик.docx", `${header}${pages}${footer}`, paper, fontPx);
    } catch {
      setError("Не удалось собрать файл .docx.");
    }
  }

  async function persist() {
    const root = sheets.current;
    if (!root || !fileName) return;
    const clean = root.cloneNode(true) as HTMLElement;
    clean.querySelectorAll("mark[data-issue]").forEach((mark) => mark.replaceWith(mark.textContent ?? ""));
    const markup = `${pagesMarkup(clean)}<!--lint-meta ${encodeURIComponent(JSON.stringify({ paper, fontPx, header, footer }))}-->`;
    setError("");
    const result = await saveDraft({ fileName, html: markup });
    if ("error" in result) {
      setSavedNote("");
      setError(result.error);
      return;
    }
    setSavedNote("Сохранено");
  }

  async function removeDraft() {
    const result = await deleteDraft();
    if ("error" in result) {
      setError(result.error);
      return;
    }
    setReady(false);
    setHtml("");
    setPages([]);
    setIssues([]);
    setFileName("");
    setSavedNote("");
    setError("");
    setScore(0);
    setPassport(emptyPassport);
    resetHints();
    onName("");
  }

  async function inspectDraft(html: string, name: string) {
    const clean = stripMarksFromHtml(html);
    const result = await reviewDraft({ fileName: name, html: clean });
    if ("error" in result) {
      const found = markIssues(clean);
      return { html: found.html, issues: found.issues, passport: buildPassport(stripHtml(clean)), score: scoreOf(found.issues), error: result.error };
    }
    return {
      html: markQuotes(clean, result.review.issues),
      issues: result.review.issues,
      passport: result.review.passport,
      score: result.review.score,
      error: "",
    };
  }

  function applyInspection(inspected: { html: string; issues: Issue[]; passport: DraftPassport; score: number; error: string }, name: string) {
    resetHints();
    scheduleHints(800);
    setHtml(inspected.html);
    setIssues(inspected.issues);
    setPassport(inspected.passport);
    setScore(inspected.score);
    setFilter("all");
    setActive(null);
    setFileName(name);
    setReady(true);
    setError(inspected.error);
  }

  async function rescan() {
    const root = sheets.current;
    if (!root || busy) return;
    const clean = root.cloneNode(true) as HTMLElement;
    clean.querySelectorAll("mark[data-issue]").forEach((mark) => mark.replaceWith(mark.textContent ?? ""));
    setBusy(true);
    setLoadingNote("ИИ анализирует структуру по ГОСТу...");
    const inspected = await inspectDraft(pagesMarkup(clean), fileName);
    setPages(splitPages(inspected.html, contentHeight(paper), paper.width, paper.left, paper.right, fontPx));
    setIssues(inspected.issues);
    setPassport(inspected.passport);
    setScore(inspected.score);
    setError(inspected.error);
    setBusy(false);
    setLoadingNote("");
  }

  function focusIssue(id: string, scrollIntoView = true) {
    setActive(id);
    if (scrollIntoView) setPane("doc");
    const reveal = () => {
      const root = sheets.current;
      const mark = root?.querySelector(`[data-issue="${CSS.escape(id)}"]`);
      if (!(mark instanceof HTMLElement)) return;
      root?.querySelectorAll("mark[data-active]").forEach((item) => item.removeAttribute("data-active"));
      mark.dataset.active = "true";
      if (scrollIntoView) mark.scrollIntoView({ block: "center", behavior: "smooth" });
      const range = document.createRange();
      range.selectNodeContents(mark);
      const selection = window.getSelection();
      selection?.removeAllRanges();
      selection?.addRange(range);
    };
    if (scrollIntoView) requestAnimationFrame(() => requestAnimationFrame(reveal));
    else reveal();
  }

  function dismiss(id: string, apply: boolean) {
    const issue = issues.find((item) => item.id === id);
    if (apply && (issue?.suggestion == null || issue.suggestion === issue.quote)) {
      focusIssue(id);
      return;
    }
    const mark = sheets.current?.querySelector(`[data-issue="${CSS.escape(id)}"]`);
    if (mark && apply && issue?.suggestion != null) mark.textContent = issue.suggestion;
    if (mark?.parentNode) mark.replaceWith(mark.textContent ?? "");
    setActive((current) => current === id ? null : current);
    const next = issues.filter((item) => item.id !== id);
    setIssues(next);
    setScore(scoreOf(next));
  }

  function showDiff(id: string) {
    const issue = issues.find((item) => item.id === id);
    if (!issue) return;
    setDiffIssue(issue);
    focusIssue(id);
  }

  function format(command: "bold" | "italic" | "underline") {
    const selection = window.getSelection();
    const anchor = selection?.anchorNode;
    const host = anchor instanceof Element ? anchor : anchor?.parentElement;
    const editor = host?.closest(".draft-page");
    if (!(editor instanceof HTMLElement)) return;
    const range = selection && selection.rangeCount > 0 ? selection.getRangeAt(0) : null;
    editor.focus();
    if (range && editor.contains(range.commonAncestorContainer)) {
      selection?.removeAllRanges();
      selection?.addRange(range);
    }
    document.execCommand(command);
  }

  const presentKinds = kindMeta.filter((item) => issues.some((issue) => issue.kind === item.id));
  const shown = issues.filter((issue) => filter === "all" || issue.kind === filter).slice(0, 40);
  const hidden = issues.filter((issue) => filter === "all" || issue.kind === filter).length - shown.length;
  const verdict = score >= 85 ? "✅ Готово к согласованию" : "⚠️ Требуется доработка";

  return (
    <div
      onDragOver={(event) => { event.preventDefault(); setDragging(true); }}
      onDragLeave={() => setDragging(false)}
      onDrop={(event) => { event.preventDefault(); setDragging(false); const file = event.dataTransfer.files[0]; if (file) void open(file); }}
      className="relative flex min-h-0 flex-1 flex-col gap-3 overflow-hidden min-[1000px]:flex-row min-[1000px]:gap-4"
    >
      <div className="flex shrink-0 gap-1 rounded-[12px] border border-[#dfe8f2] bg-[#f1f5fa] p-1 min-[1000px]:hidden">
        <button type="button" aria-pressed={pane === "doc"} onClick={() => setPane("doc")} className={`min-w-0 flex-1 rounded-[8px] px-3 py-2 text-[13px] leading-5 ${pane === "doc" ? "bg-white font-bold text-[var(--brand)] shadow-[0_1px_3px_rgba(17,45,72,0.09)]" : "font-semibold text-[#4f647a]"}`}>Документ</button>
        <button type="button" aria-pressed={pane === "help"} onClick={() => setPane("help")} className={`min-w-0 flex-1 rounded-[8px] px-3 py-2 text-[13px] leading-5 ${pane === "help" ? "bg-white font-bold text-[var(--brand)] shadow-[0_1px_3px_rgba(17,45,72,0.09)]" : "font-semibold text-[#4f647a]"}`}>Помощник{ready && issues.length > 0 ? ` · ${issues.length}` : ""}</button>
      </div>
      {loadingNote ? (
        <div className="pointer-events-none absolute inset-0 z-30 flex items-center justify-center px-4">
          <div className="w-full max-w-[560px] rounded-[16px] border border-[var(--brand-soft-strong)] bg-white/95 px-4 py-3 shadow-[0_14px_30px_rgba(11,31,51,0.18)] backdrop-blur-[2px]">
            <div className="flex items-center gap-3">
              <span aria-hidden className="size-4 shrink-0 animate-spin rounded-full border-2 border-[var(--brand)] border-r-transparent" />
              <p className="text-[14px] leading-5 font-semibold text-[#16324d]">{loadingNote}</p>
              <span className="ml-auto flex items-center gap-1">
                <span className="size-1.5 animate-pulse rounded-full bg-[var(--brand)]" />
                <span className="size-1.5 animate-pulse rounded-full bg-[var(--brand)] [animation-delay:140ms]" />
                <span className="size-1.5 animate-pulse rounded-full bg-[var(--brand)] [animation-delay:280ms]" />
              </span>
            </div>
            <div className="mt-2 h-1.5 overflow-hidden rounded-full bg-[#e7edf5]">
              <span className="block h-full w-[45%] animate-pulse rounded-full bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)]" />
            </div>
          </div>
        </div>
      ) : null}
      <section className={`${pane === "doc" ? "flex" : "hidden"} min-h-0 min-w-0 flex-1 flex-col overflow-hidden rounded-[24px] border bg-white shadow-[0_1px_2px_rgba(17,45,72,0.04),0_3px_10px_rgba(17,45,72,0.06)] min-[1000px]:flex ${dragging ? "border-[var(--brand)]" : "border-[#dfe8f2]"}`}>
        <div className="flex flex-wrap items-center gap-2 border-b border-[#dfe8f2] px-3 py-2.5">
          {ready ? (
            <>
              <FormatButton label="Жирный" onClick={() => format("bold")}><span className="font-extrabold">Ж</span></FormatButton>
              <FormatButton label="Курсив" onClick={() => format("italic")}><span className="italic">К</span></FormatButton>
              <FormatButton label="Подчёркнутый" onClick={() => format("underline")}><span className="underline">Ч</span></FormatButton>
              <p className="min-w-0 flex-1 truncate text-[13px] leading-5 font-semibold text-[#4f647a]">{fileName}</p>
              {pages.length > 0 ? <span className="rounded-full bg-[var(--brand-soft)] px-2.5 py-1 text-[12px] leading-4 font-bold text-[var(--brand)]">Стр. {sheetIndex + 1} из {pages.length}</span> : null}
              <button type="button" onClick={() => void download()} disabled={busy} title="Скачать документ в формате .docx" className="h-9 rounded-[12px] border border-[#dfe8f2] bg-white px-3 text-[13px] leading-5 font-semibold text-[#16324d] transition duration-200 ease-out hover:bg-[#f1f5fa] disabled:opacity-40">Скачать</button>
              <button type="button" onClick={() => void persist()} className="h-9 rounded-[12px] border border-[#dfe8f2] bg-white px-3 text-[13px] leading-5 font-semibold text-[#16324d] transition duration-200 ease-out hover:bg-[#f1f5fa]">Сохранить</button>
              <button type="button" onClick={() => void removeDraft()} className="h-9 rounded-[12px] px-2 text-[13px] leading-5 font-semibold text-[#9b2c2c] transition duration-200 ease-out hover:bg-[#f8ecec]">Удалить</button>
              {savedNote ? <span className="text-[12px] leading-4 font-semibold text-[#0f7a62]">{savedNote}</span> : null}
            </>
          ) : <p className="min-w-0 flex-1 text-[14px] leading-5 font-bold">Документ</p>}
          <button type="button" onClick={() => input.current?.click()} className="h-9 rounded-[12px] border border-[#dfe8f2] bg-white px-3 text-[13px] leading-5 font-semibold text-[var(--brand)] transition duration-200 ease-out hover:bg-[var(--brand-soft)]">{ready ? "Загрузить проект" : "Загрузить проект"}</button>
          <input ref={input} type="file" accept=".docx,.pdf,application/pdf,application/vnd.openxmlformats-officedocument.wordprocessingml.document" className="sr-only" onChange={(event) => { const file = event.target.files?.[0]; if (file) void open(file); event.target.value = ""; }} />
        </div>
        {error ? <p className="px-4 pt-3 text-[13px] leading-[18px] font-medium text-[#9b2c2c]">{error}</p> : null}
        {!ready ? (
          <div className="m-3 grid flex-1 gap-3 min-[1280px]:grid-cols-[1.02fr_0.98fr]">
            <button type="button" disabled={busy} onClick={() => input.current?.click()} className="flex cursor-pointer flex-col items-center justify-center gap-3 rounded-[18px] border border-dashed border-[#ccd9e6] bg-[#f8fbff] px-6 py-12 text-center transition duration-200 ease-out hover:border-[var(--brand)] hover:bg-[var(--brand-mist)] disabled:cursor-wait">
              <span className="flex size-11 items-center justify-center rounded-[12px] bg-[var(--brand-soft)]">
                <img src="/documents/nav-doc.svg" width={20} height={20} alt="" className="max-w-none" />
              </span>
              <span>
                <span className="block text-[16px] leading-6 font-bold">{busy ? "Открываю документ…" : "Загрузить проект"}</span>
                <span className="mt-1 block max-w-[360px] text-[13px] leading-5 font-medium text-[#5d6f82]">.docx или .pdf до 20 МБ. После загрузки документ откроется в формате листа A4.</span>
              </span>
            </button>
            <div className="rounded-[18px] border border-[#dfe8f2] bg-white p-4">
              <p className="text-[13px] leading-5 font-bold text-[#16324d]">Набросал суть своими словами</p>
              <textarea value={rawText} onChange={(event) => setRawText(event.target.value)} className="mt-2 h-40 w-full resize-none rounded-[12px] border border-[#dfe8f2] bg-[#fbfdff] px-3 py-2 text-[14px] leading-5 outline-none focus:border-[var(--brand)] focus:shadow-[0_0_0_3px_var(--brand-ring)]" placeholder="Выделить школам 2 млн рублей на ремонт к 1 сентября" />
              <button type="button" disabled={busy} onClick={() => void openRawText()} className="mt-3 h-10 rounded-[12px] border border-[var(--brand-border)] bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] px-4 text-[13px] leading-5 font-semibold text-white disabled:cursor-wait disabled:opacity-70">Запустить проверку</button>
            </div>
          </div>
        ) : (
          <div ref={scroll} onScroll={trackSheet} className="draft-scroll min-h-0 flex-1 overflow-y-scroll overscroll-contain bg-[#eef3f8] px-4 py-4">
            <div ref={sheets} className="flex flex-col">
              {pages.map((_, index) => (
                <article key={index} className="mx-auto mb-8" style={{ width: paper.width * scale }}>
                  <div style={{ height: paper.height * scale }}>
                  <div className="bg-white text-[#0b1f33] shadow-[0_8px_24px_rgba(16,41,68,0.12)]" style={{ width: paper.width, height: paper.height, transform: `scale(${scale})`, transformOrigin: "top left" }}>
                    <div className="draft-sheet box-border overflow-hidden" style={{ height: paper.top, padding: `8px ${paper.right}px 0 ${paper.left}px`, fontSize: fontPx }} dangerouslySetInnerHTML={{ __html: header }} />
                    <div
                      ref={(element) => { pageRefs.current[index] = element; }}
                      role="textbox"
                      aria-multiline="true"
                      aria-label={`Текст документа, страница ${index + 1}`}
                      contentEditable
                      suppressContentEditableWarning
                      onInput={() => { reflowIfNeeded(); scheduleHints(); }}
                      style={{ height: contentHeight(paper), padding: `0 ${paper.right}px 0 ${paper.left}px`, fontSize: fontPx }}
                      className="draft-page draft-sheet box-border overflow-hidden outline-none"
                    />
                    <div className="draft-sheet box-border overflow-hidden" style={{ height: paper.bottom, padding: `0 ${paper.right}px 8px ${paper.left}px`, fontSize: fontPx }} dangerouslySetInnerHTML={{ __html: footer }} />
                  </div>
                  </div>
                  <p className="py-2 text-center text-[12px] leading-4 font-semibold text-[#4f647a]">Страница {index + 1} из {pages.length}</p>
                </article>
              ))}
            </div>
          </div>
        )}
      </section>
      <aside className={`${pane === "help" ? "flex" : "hidden"} min-h-0 min-w-0 flex-1 flex-col overflow-hidden rounded-[24px] border border-[#dfe8f2] bg-white shadow-[0_1px_2px_rgba(17,45,72,0.04),0_3px_10px_rgba(17,45,72,0.06)] min-[1000px]:flex min-[1000px]:h-full min-[1000px]:w-[390px] min-[1000px]:flex-none min-[1000px]:shrink-0`}>
        <div className="draft-side min-h-0 flex-1 overflow-y-scroll overscroll-contain">
        <div className="border-b border-[#dfe8f2] px-4 py-3.5">
          <h2 className="text-[18px] leading-6 font-extrabold tracking-[-0.3px]">Панель ИИ-помощника</h2>
          <div className="mt-3 grid grid-cols-[80px_1fr] items-center gap-3 rounded-[14px] border border-[#dfe8f2] bg-[#f8fbff] p-3">
            <div className="grid size-20 place-items-center rounded-full" style={{ background: `conic-gradient(var(--brand) ${score * 3.6}deg, #dfe8f2 0deg)` }}>
              <div className="grid size-[62px] place-items-center rounded-full bg-white text-[17px] font-extrabold text-[#16324d]">{score}</div>
            </div>
            <div>
              <p className="text-[13px] leading-5 font-bold text-[#16324d]">Оценка готовности</p>
              <p className="text-[13px] leading-5 font-medium text-[#4f647a]">{verdict}</p>
            </div>
          </div>
          <div className="mt-3 overflow-hidden rounded-[14px] border border-[#dfe8f2] bg-[#f8fbff]">
            <p className="px-3 py-2 text-[13px] leading-5 font-bold text-[#16324d]">Цифровой паспорт</p>
            <dl className="border-t border-[#dfe8f2] bg-white">
              <PassportRow label="Тип" value={passport.type} />
              <PassportRow label="Бюджет" value={passport.budget} />
              <PassportRow label="Сроки" value={passport.dates} />
              <PassportRow label="Действует" value={passport.validity} />
            </dl>
            <p className="truncate border-t border-[#dfe8f2] px-3 py-2 text-[12px] leading-4 font-medium text-[#4f647a]" title={passport.summary}>{passport.summary}</p>
          </div>
        </div>
        <section aria-label="Умный Т9" className="border-b border-[#dfe8f2]">
          <div className="flex items-start gap-2 px-4 pt-2.5 pb-2">
            <div className="min-w-0 flex-1">
              <h3 className="text-[16px] leading-6 font-extrabold tracking-[-0.2px]">Умный Т9</h3>
              <p className="text-[12px] leading-4 font-medium text-[#5d6f82]">Подсказки на лету{t9 && hintBusy ? " · ищу похожее…" : ""}</p>
            </div>
            <div className="flex shrink-0 gap-1 rounded-[12px] border border-[#dfe8f2] bg-[#f1f5fa] p-1">
              <FilterChipToggle pressed={t9} onClick={() => toggleT9(true)} label="Включен (Т9)" />
              <FilterChipToggle pressed={!t9} onClick={() => toggleT9(false)} label="Выключен" />
            </div>
          </div>
          {!t9 ? (
            <p className="px-4 pb-3 text-[13px] leading-5 font-medium text-[#5d6f82]">Подсказки выключены. Документ не уходит на поиск во время набора.</p>
          ) : !ready ? (
            <p className="px-4 pb-3 text-[13px] leading-5 font-medium text-[#5d6f82]">Откройте проект и пишите: справа появятся похожие акты своего архива и практика других регионов.</p>
          ) : (
            <div>
              {hintNote ? <p className="px-4 pb-2 text-[13px] leading-[18px] font-medium text-[#9b2c2c]">{hintNote}</p> : null}
              {inserted ? <p className="px-4 pb-2 text-[12px] leading-4 font-semibold text-[#0f7a62]">{inserted}</p> : null}
              {hints?.localDuplicates.map((item) => {
                const key = `local:${item.file}:${item.page}`;
                return (
                  <article key={key} className="flex gap-3 border-t border-[#dfe8f2] px-4 py-3">
                    <span className="mt-0.5 h-4 w-[3px] shrink-0 rounded-full bg-[#c4a15a]" />
                    <div className="min-w-0 flex-1">
                      <p className="text-[12px] leading-4 font-bold text-[#8a5a12]">Внутренний дубль · {Math.round(item.similarity * 100)}%</p>
                      <p className="mt-1.5 text-[14px] leading-5 font-bold text-[#16324d]">Похожий акт уже издавался в регионе</p>
                      <p className="mt-1 truncate text-[12px] leading-4 font-semibold text-[#4f647a]" title={item.file}>{item.file}, стр. {item.page}</p>
                      <p className={`mt-1 text-[13px] leading-5 font-medium text-[#4f647a] ${snippet === key ? "" : "line-clamp-3"}`}>«{item.text}»</p>
                      <div className="mt-2.5 flex flex-wrap items-center gap-1.5">
                        <button type="button" onClick={() => setSnippet(snippet === key ? null : key)} className="h-8 rounded-[10px] bg-[var(--brand-soft)] px-2.5 text-[12px] leading-4 font-bold text-[var(--brand)] transition duration-200 ease-out hover:bg-[var(--brand-soft-strong)]">{snippet === key ? "Свернуть" : "Посмотреть вырезку"}</button>
                        <a href={archiveFileHref(item.file, item.page)} target="_blank" rel="noreferrer" className="flex h-8 items-center rounded-[10px] border border-[#dfe8f2] bg-white px-2.5 text-[12px] leading-4 font-semibold text-[#0b1f33] transition duration-200 ease-out hover:bg-[#f1f5fa]">Открыть в архиве</a>
                      </div>
                    </div>
                  </article>
                );
              })}
              {hints?.regionalPractices.map((item) => {
                const key = `regional:${item.file}:${item.page}`;
                return (
                  <article key={key} className="flex gap-3 border-t border-[#dfe8f2] px-4 py-3">
                    <span className="mt-0.5 h-4 w-[3px] shrink-0 rounded-full bg-[var(--brand)]" />
                    <div className="min-w-0 flex-1">
                      <p className="flex items-center gap-1.5 text-[12px] leading-4 font-bold text-[var(--brand)]">
                        Практика других регионов
                        <span className="rounded-full bg-[var(--brand-soft)] px-1.5 py-0.5 text-[10px] leading-3 font-extrabold tracking-[0.4px]">БЕТА</span>
                      </p>
                      <p className="mt-1.5 text-[14px] leading-5 font-bold text-[#16324d]">
                        Похожее решение найдено {item.where || `в регионе ${item.region}`}
                        <span className="font-semibold text-[#4f647a]"> ({actLabel(item)}, стр. {item.page})</span>
                      </p>
                      {snippet === key ? (
                        <div className="mt-2 rounded-[12px] border border-[#dfe8f2] bg-[#f8fbff] p-3">
                          {item.title ? <p className="text-[12px] leading-4 font-bold text-[#16324d]">{item.title}</p> : null}
                          <p className="draft-sheet mt-1.5 text-[14px] leading-5 text-[#0b1f33]">{item.text}</p>
                          <p className="mt-2 text-[12px] leading-4 font-medium text-[#5d6f82]">
                            {item.topic ? `${item.topic} · ` : ""}схожесть {Math.round(item.similarity * 100)}%
                            {item.source ? <> · <a href={item.source} target="_blank" rel="noreferrer" className="font-semibold text-[var(--brand)] hover:underline">источник</a></> : null}
                          </p>
                        </div>
                      ) : (
                        <p className="mt-1 line-clamp-3 text-[13px] leading-5 font-medium text-[#4f647a]">«{item.text}»</p>
                      )}
                      <div className="mt-2.5 flex flex-wrap items-center gap-1.5">
                        <button type="button" onClick={() => setSnippet(snippet === key ? null : key)} className="h-8 rounded-[10px] bg-[var(--brand-soft)] px-2.5 text-[12px] leading-4 font-bold text-[var(--brand)] transition duration-200 ease-out hover:bg-[var(--brand-soft-strong)]">{snippet === key ? "Свернуть" : "Посмотреть вырезку"}</button>
                        <button type="button" onMouseDown={(event) => event.preventDefault()} onClick={() => void adaptAndInsert(item)} disabled={adapting != null} className="h-8 rounded-[10px] border border-[#dfe8f2] bg-white px-2.5 text-[12px] leading-4 font-semibold text-[#0b1f33] transition duration-200 ease-out hover:bg-[#f1f5fa] disabled:cursor-wait disabled:opacity-60">{adapting === item.file ? "Адаптирую…" : "Адаптировать и вставить"}</button>
                      </div>
                    </div>
                  </article>
                );
              })}
              {hints && !hintNote && hints.localDuplicates.length + hints.regionalPractices.length === 0 ? (
                <p className="px-4 pb-3 text-[13px] leading-5 font-medium text-[#5d6f82]">{hintStatusText(hints.status)}</p>
              ) : null}
              {!hints && !hintNote ? <p className="px-4 pb-3 text-[13px] leading-5 font-medium text-[#5d6f82]">Пишите в документе: через полсекунды после паузы здесь появятся похожие фрагменты.</p> : null}
            </div>
          )}
        </section>
        <div className="flex items-center gap-2 border-b border-[#dfe8f2] px-4 py-2.5">
          <h3 className="text-[16px] leading-6 font-extrabold tracking-[-0.2px]">Карточки замечаний</h3>
          {ready ? <span className="text-[13px] leading-5 font-bold text-[#5d6f82]">{issues.length}</span> : null}
          <button type="button" onClick={() => void rescan()} disabled={!ready || busy} className="ml-auto h-8 rounded-[10px] px-2.5 text-[13px] leading-5 font-semibold text-[var(--brand)] transition duration-200 ease-out hover:bg-[var(--brand-soft)] disabled:cursor-not-allowed disabled:opacity-40">Проверить</button>
        </div>
        {ready && presentKinds.length > 1 ? (
          <div className="border-b border-[#dfe8f2] px-3 py-2.5">
            <div className="flex flex-wrap gap-1 rounded-[12px] border border-[#dfe8f2] bg-[#f1f5fa] p-1">
              <FilterChip pressed={filter === "all"} onClick={() => setFilter("all")} label="Все" count={issues.length} />
              {presentKinds.map((item) => (
                <FilterChip key={item.id} pressed={filter === item.id} onClick={() => setFilter(item.id)} label={item.label} count={issues.filter((issue) => issue.kind === item.id).length} />
              ))}
            </div>
          </div>
        ) : null}
        <div>
          {!ready ? (
            <p className="px-4 py-4 text-[13px] leading-5 font-medium text-[#5d6f82]">Здесь появятся орфография, лишние пробелы и ссылки без номера.</p>
          ) : shown.length === 0 ? (
            <p className="px-4 py-4 text-[13px] leading-5 font-medium text-[#5d6f82]">Замечаний нет.</p>
          ) : shown.map((issue) => {
            const tone = kindTone(issue.kind);
            const replacement = issue.suggestion != null && issue.suggestion !== issue.quote ? (issue.suggestion === "" ? "убрать" : visibleQuote(issue.suggestion)) : "";
            return (
              <article key={issue.id} onMouseEnter={() => focusIssue(issue.id, false)} className={`flex gap-3 border-b border-[#dfe8f2] px-4 py-3 last:border-b-0 ${active === issue.id ? "bg-[#f8fbff]" : "bg-white"}`}>
                <span className={`mt-0.5 h-4 w-[3px] shrink-0 rounded-full ${tone.rail}`} />
                <div className="min-w-0 flex-1">
                  <p className={`text-[12px] leading-4 font-bold ${tone.ink}`}>{tone.label}</p>
                  <p className="mt-1.5 text-[15px] leading-5 font-bold break-words">
                    <span className={`rounded-[4px] px-1 ${tone.mark}`}>{visibleQuote(issue.quote)}</span>
                    {replacement ? <span className="font-semibold text-[#0b1f33]"> → {replacement}</span> : null}
                  </p>
                  <p className="mt-1 text-[13px] leading-5 font-medium text-[#4f647a]">{issue.note}</p>
                  <div className="mt-2.5 flex flex-wrap items-center gap-1.5">
                    <button type="button" onClick={() => focusIssue(issue.id)} className="h-8 rounded-[10px] bg-[var(--brand-soft)] px-2.5 text-[12px] leading-4 font-bold text-[var(--brand)] transition duration-200 ease-out hover:bg-[var(--brand-soft-strong)]">К ошибке</button>
                    {issue.suggestion != null ? <button type="button" onClick={() => showDiff(issue.id)} className="h-8 rounded-[10px] border border-[#dfe8f2] bg-white px-2.5 text-[12px] leading-4 font-semibold text-[#0b1f33] transition duration-200 ease-out hover:bg-[#f1f5fa]">⚡ Исправить в 1 клик</button> : null}
                    <button type="button" onClick={() => dismiss(issue.id, false)} className="h-8 rounded-[10px] px-2 text-[12px] leading-4 font-semibold text-[#5d6f82] transition duration-200 ease-out hover:bg-[#f1f5fa]">Оставить</button>
                  </div>
                </div>
              </article>
            );
          })}
          {hidden > 0 ? <p className="px-4 py-3 text-[12px] leading-4 font-medium text-[#5d6f82]">Ещё {hidden}. Исправьте эти и нажмите «Проверить».</p> : null}
        </div>
        </div>
      </aside>
      {diffIssue ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[#0b1f33]/45 p-4">
          <div className="w-full max-w-[640px] rounded-[18px] border border-[#dfe8f2] bg-white p-4 shadow-[0_14px_34px_rgba(11,31,51,0.35)]">
            <p className="text-[16px] leading-6 font-extrabold text-[#16324d]">Сравнение правки</p>
            <div className="mt-3 grid gap-2 min-[760px]:grid-cols-2">
              <div className="rounded-[12px] border border-[#f1d0d0] bg-[#fff6f6] p-3">
                <p className="text-[12px] leading-4 font-bold text-[#9b2c2c]">Было</p>
                <p className="mt-1 text-[14px] leading-5 font-medium text-[#0b1f33]">{visibleQuote(diffIssue.quote)}</p>
              </div>
              <div className="rounded-[12px] border border-[#d7eadf] bg-[#f4fbf7] p-3">
                <p className="text-[12px] leading-4 font-bold text-[#0f7a62]">Стало</p>
                <p className="mt-1 text-[14px] leading-5 font-medium text-[#0b1f33]">{diffIssue.suggestion ? visibleQuote(diffIssue.suggestion) : "—"}</p>
              </div>
            </div>
            <div className="mt-3 flex flex-wrap justify-end gap-2">
              <button type="button" onClick={() => setDiffIssue(null)} className="h-9 rounded-[10px] px-3 text-[13px] leading-5 font-semibold text-[#5d6f82] hover:bg-[#f1f5fa]">Отмена</button>
              <button type="button" onClick={() => { dismiss(diffIssue.id, true); setDiffIssue(null); }} className="h-9 rounded-[10px] border border-[#dfe8f2] bg-white px-3 text-[13px] leading-5 font-semibold text-[#16324d] hover:bg-[#f1f5fa]">Применить</button>
            </div>
          </div>
        </div>
      ) : null}
      <style>{`
        .draft-sheet { font-family: "Times New Roman", Times, serif; line-height: 1.15; white-space: pre-wrap; tab-size: 4; overflow-wrap: anywhere; }
        .draft-sheet p { margin: 0; }
        .draft-sheet table { width: 100%; border-collapse: collapse; }
        .draft-sheet td { border: 1px solid #b7c6d6; padding: 2px 6px; vertical-align: top; }
        .draft-sheet table.sign td { border: none; padding: 0; }
        .draft-sheet img { max-width: 100%; height: auto; }
        .draft-sheet p[style*="text-align:center"] > img,
        .draft-sheet p[style*="text-align: center"] > img { display: block; margin-left: auto; margin-right: auto; }
        .draft-page mark[data-issue] { border-radius: 3px; color: inherit; }
        .draft-page mark[data-kind="critical"] { background: #f3c5c5; }
        .draft-page mark[data-kind="spelling"] { background: #f6d4d4; }
        .draft-page mark[data-kind="space"] { background: #f3e6b8; }
        .draft-page mark[data-kind="reference"] { background: color-mix(in srgb, var(--brand) 22%, #fff); }
        .draft-page mark[data-active="true"] { outline: 2px solid var(--brand); outline-offset: 1px; }
        .draft-page .t9-inserted { border-radius: 3px; animation: t9-inserted 1.8s ease-out both; }
        @keyframes t9-inserted {
          0% { opacity: 0; background: color-mix(in srgb, var(--brand) 30%, #fff); }
          20% { opacity: 1; background: color-mix(in srgb, var(--brand) 22%, #fff); }
          100% { opacity: 1; background: transparent; }
        }
        @media (prefers-reduced-motion: reduce) { .draft-page .t9-inserted { animation: none; } }
        .draft-scroll { scrollbar-gutter: stable; scrollbar-width: auto; scrollbar-color: #6d849c #eef3f8; }
        .draft-scroll::-webkit-scrollbar { width: 14px; }
        .draft-scroll::-webkit-scrollbar-track { background: #d5e0ea; }
        .draft-scroll::-webkit-scrollbar-thumb { background: #35597a; border: 3px solid #d5e0ea; border-radius: 8px; }
        .draft-side { scrollbar-gutter: stable; scrollbar-width: auto; scrollbar-color: #6d849c #ffffff; }
        .draft-side::-webkit-scrollbar { width: 12px; }
        .draft-side::-webkit-scrollbar-track { background: #ffffff; }
        .draft-side::-webkit-scrollbar-thumb { background: #9ab0c5; border: 3px solid #ffffff; border-radius: 8px; }
      `}</style>
    </div>
  );
}

function FormatButton({ label, onClick, children }: { label: string; onClick: () => void; children: ReactNode }) {
  return (
    <button type="button" aria-label={label} title={label} onMouseDown={(event) => event.preventDefault()} onClick={onClick} className="flex size-9 items-center justify-center rounded-[10px] border border-[#dfe8f2] bg-white text-[14px] leading-5 text-[#0b1f33] transition duration-200 ease-out hover:bg-[var(--brand-soft)] hover:text-[var(--brand)]">
      {children}
    </button>
  );
}

function FilterChip({ label, count, pressed, onClick }: { label: string; count: number; pressed: boolean; onClick: () => void }) {
  return (
    <button type="button" aria-pressed={pressed} onClick={onClick} className={`rounded-[8px] px-2 py-1.5 text-[12px] leading-4 ${pressed ? "bg-white font-bold text-[var(--brand)] shadow-[0_1px_3px_rgba(17,45,72,0.09)]" : "font-semibold text-[#4f647a]"}`}>{label} {count}</button>
  );
}

function FilterChipToggle({ label, pressed, onClick }: { label: string; pressed: boolean; onClick: () => void }) {
  return (
    <button type="button" aria-pressed={pressed} onClick={onClick} className={`rounded-[8px] px-2 py-1.5 text-[12px] leading-4 ${pressed ? "bg-white font-bold text-[var(--brand)] shadow-[0_1px_3px_rgba(17,45,72,0.09)]" : "font-semibold text-[#4f647a]"}`}>{label}</button>
  );
}

function hintStatusText(status: Hints["status"]) {
  if (status === "warming") return "Модель подсказок загружается, следующая пауза в наборе даст результат.";
  if (status === "unavailable" || status === "model_unavailable") return "Подсказки временно недоступны.";
  return "Похожих актов не найдено. Пишите дальше.";
}

function actLabel(item: RegionalPractice) {
  const kind = item.kind.split(" ")[0] || "Акт";
  return [kind, item.number ? `№ ${item.number}` : "", item.date ? `от ${item.date}` : ""].filter(Boolean).join(" ");
}

function archiveFileHref(file: string, page: number) {
  const path = `/archive-file/${encodeURIComponent(file)}`;
  return page > 0 ? `${path}#page=${page}` : path;
}

function pageOf(node: Node) {
  const element = node instanceof Element ? node : node.parentElement;
  return element?.closest<HTMLElement>(".draft-page") ?? null;
}

function textBeforeCaret(root: HTMLElement, caretRange: Range | null) {
  const pages = [...root.querySelectorAll<HTMLElement>(".draft-page")];
  if (pages.length === 0) return "";
  const range = document.createRange();
  range.setStart(pages[0], 0);
  if (caretRange && caretRange.startContainer.isConnected && pageOf(caretRange.startContainer)) range.setEnd(caretRange.startContainer, caretRange.startOffset);
  else range.setEndAfter(pages[pages.length - 1].lastChild ?? pages[pages.length - 1]);
  const box = document.createElement("div");
  box.append(range.cloneContents());
  box.querySelectorAll(".draft-sheet:not(.draft-page)").forEach((node) => node.remove());
  box.querySelectorAll("p, div, li, tr, br, h1, h2, h3, h4").forEach((node) => node.after(" "));
  return (box.textContent ?? "").replace(/\s+/g, " ").trim();
}

function PassportRow({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex items-baseline gap-3 border-b border-[#eef3f8] px-3 py-1.5 last:border-b-0">
      <dt className="w-[76px] shrink-0 text-[12px] leading-4 font-medium text-[#5d6f82]">{label}</dt>
      <dd className="min-w-0 flex-1 truncate text-[12px] leading-4 font-semibold text-[#16324d]" title={value}>{value}</dd>
    </div>
  );
}

function kindTone(kind: Kind) {
  if (kind === "critical") return { label: "Критичная ошибка", rail: "bg-[#9b1d1d]", ink: "text-[#9b1d1d]", mark: "bg-[#f3c5c5]" };
  if (kind === "spelling") return { label: "Орфография", rail: "bg-[#9b2c2c]", ink: "text-[#9b2c2c]", mark: "bg-[#f6d4d4]" };
  if (kind === "space") return { label: "Пробелы", rail: "bg-[#c4a15a]", ink: "text-[#8a5a12]", mark: "bg-[#f3e6b8]" };
  return { label: "Ссылки", rail: "bg-[var(--brand)]", ink: "text-[var(--brand)]", mark: "bg-[var(--brand-soft)]" };
}

function visibleQuote(value: string) {
  const shown = value.replaceAll(" ", "·").replaceAll("\t", "→");
  return shown.trim() ? shown : "пробел";
}

function textToHtml(value: string) {
  const lines = value.split(/\r?\n/).map((line) => line.trimEnd());
  return lines.map((line) => `<p>${line ? escapeHtml(line) : "<br>"}</p>`).join("");
}

function stripHtml(value: string) {
  const root = document.createElement("div");
  root.innerHTML = value;
  return root.textContent ?? "";
}

function buildPassport(text: string) {
  const lower = text.toLowerCase();
  const type = /приказ|распоряжение|постановление|служебн(?:ая|ой)\s+записк/i.exec(text)?.[0] ?? "Не определён";
  const money = [...text.matchAll(/\d[\d\s]{1,15}(?:[.,]\d{1,2})?\s*(?:руб\.?|₽)/gi)].map((item) => item[0]);
  const dates = [...new Set([...text.matchAll(/\d{1,2}\.\d{1,2}\.\d{2,4}|\d{1,2}\s+(?:января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря)\s+\d{4}/gi)].map((item) => item[0]))];
  const validity = /до\s+\d{1,2}\.\d{1,2}\.\d{2,4}|срок(?:ом)?\s+до\s+\d{1,2}\.\d{1,2}\.\d{2,4}|бессрочно/gi.exec(lower)?.[0] ?? "Не указан";
  const summary = text.replace(/\s+/g, " ").trim().slice(0, 140) || "Добавьте текст черновика, чтобы получить выжимку.";
  const typeLabel = type === "Не определён" ? type : type.charAt(0).toUpperCase() + type.slice(1);
  return {
    type: typeLabel,
    budget: money[0]?.replace(/\s+/g, " ").trim() ?? "Не найден",
    dates: dates.slice(0, 2).join(" — ") || "Не найдены",
    validity,
    summary: summary.length < (text.replace(/\s+/g, " ").trim().length) ? `${summary}…` : summary,
  };
}

function contentHeight(paper: Paper) {
  return Math.max(160, paper.height - paper.top - paper.bottom);
}

function pagesMarkup(root: ParentNode) {
  return [...root.querySelectorAll<HTMLElement>(".draft-page")].map((sheet) => sheet.innerHTML).join('<div data-page-break="true"></div>');
}

function splitPages(html: string, height: number, width: number, left: number, right: number, fontPx: number) {
  const sandbox = document.createElement("div");
  sandbox.className = "draft-page draft-sheet";
  sandbox.style.cssText = `position:fixed;left:-12000px;top:0;width:${Math.max(width, 240)}px;padding:0 ${right}px 0 ${left}px;box-sizing:border-box;visibility:hidden;font-size:${fontPx}px;`;
  document.body.append(sandbox);
  const source = document.createElement("div");
  source.innerHTML = html.trim() ? html : "<p><br></p>";
  const result: string[] = [];
  const state = { page: document.createElement("div") };
  sandbox.append(state.page);
  const commit = () => {
    if (!state.page.childNodes.length) return;
    result.push(state.page.innerHTML);
    state.page.remove();
    state.page = document.createElement("div");
    sandbox.append(state.page);
  };
  for (const node of [...source.childNodes]) {
    if (!(node instanceof HTMLElement)) continue;
    if (node.dataset.pageBreak === "true") {
      commit();
      continue;
    }
    if (node instanceof HTMLTableElement) {
      placeTable(state, node, height, sandbox, commit);
      continue;
    }
    state.page.append(node);
    if (sandbox.scrollHeight <= height) continue;
    state.page.removeChild(node);
    commit();
    pourBlock(state, node, height, sandbox, commit);
  }
  if (state.page.childNodes.length) result.push(state.page.innerHTML);
  else if (result.length === 0) result.push("<p><br></p>");
  sandbox.remove();
  return result;
}

function placeTable(state: { page: HTMLElement }, table: HTMLTableElement, height: number, sandbox: HTMLElement, commit: () => void) {
  const rows = [...table.rows];
  let current = table.cloneNode(false) as HTMLTableElement;
  state.page.append(current);
  for (const row of rows) {
    current.append(row);
    if (sandbox.scrollHeight <= height) continue;
    current.removeChild(row);
    if (!current.rows.length) {
      current.append(row);
      continue;
    }
    commit();
    current = table.cloneNode(false) as HTMLTableElement;
    state.page.append(current);
    current.append(row);
  }
  if (!current.rows.length) current.remove();
}

function pourBlock(state: { page: HTMLElement }, block: HTMLElement, height: number, sandbox: HTMLElement, commit: () => void) {
  const pieces = piecesOf(block);
  if (pieces.length === 0) {
    state.page.append(block);
    return;
  }
  let target = block.cloneNode(false) as HTMLElement;
  state.page.append(target);
  for (const piece of pieces) {
    target.append(piece);
    if (sandbox.scrollHeight <= height) continue;
    target.removeChild(piece);
    if (!target.hasChildNodes()) {
      target.append(piece);
      continue;
    }
    commit();
    target = block.cloneNode(false) as HTMLElement;
    state.page.append(target);
    target.append(piece);
  }
  if (!target.hasChildNodes()) target.remove();
}

function piecesOf(element: HTMLElement) {
  const pieces: Node[] = [];
  const visit = (node: Node, wrap: (node: Node) => Node) => {
    if (node.nodeType === Node.TEXT_NODE) {
      for (const part of (node.textContent ?? "").split(/(\s+)/)) {
        if (part) pieces.push(wrap(document.createTextNode(part)));
      }
      return;
    }
    if (!(node instanceof HTMLElement)) return;
    if (node.localName === "br" || node.localName === "img") {
      pieces.push(wrap(node.cloneNode(true)));
      return;
    }
    for (const child of [...node.childNodes]) {
      visit(child, (inner) => {
        const clone = node.cloneNode(false) as HTMLElement;
        clone.append(inner);
        return wrap(clone);
      });
    }
  };
  for (const child of [...element.childNodes]) visit(child, (node) => node);
  return pieces;
}

function caretOffset(root: HTMLElement) {
  const selection = window.getSelection();
  if (!selection || selection.rangeCount === 0) return null;
  const range = selection.getRangeAt(0);
  const host = [...root.querySelectorAll<HTMLElement>(".draft-page")].find((sheet) => sheet.contains(range.startContainer));
  if (!host) return null;
  let offset = 0;
  for (const sheet of root.querySelectorAll<HTMLElement>(".draft-page")) {
    if (sheet === host) break;
    offset += sheet.textContent?.length ?? 0;
  }
  const before = range.cloneRange();
  before.selectNodeContents(host);
  before.setEnd(range.startContainer, range.startOffset);
  return offset + before.toString().length;
}

function restoreCaret(root: HTMLElement, offset: number) {
  const selection = window.getSelection();
  if (!selection) return;
  let left = offset;
  for (const sheet of root.querySelectorAll<HTMLElement>(".draft-page")) {
    const walker = document.createTreeWalker(sheet, NodeFilter.SHOW_TEXT);
    let current = walker.nextNode();
    while (current) {
      const length = current.textContent?.length ?? 0;
      if (left <= length) {
        const range = document.createRange();
        range.setStart(current, left);
        range.collapse(true);
        selection.removeAllRanges();
        selection.addRange(range);
        if (current.parentElement instanceof HTMLElement) current.parentElement.scrollIntoView({ block: "nearest" });
        return;
      }
      left -= length;
      current = walker.nextNode();
    }
  }
}

const relNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
const drawingNs = "http://schemas.openxmlformats.org/drawingml/2006/main";

type Level = { start: number; format: string; text: string; suff: string };
type Defaults = { before: number; after: number; sizePx: number };
type DocContext = { numbering: Map<string, Level[]>; counters: Map<string, number[]>; images: Map<string, string>; defaults: Defaults; breaks: boolean };

function wordAttr(element: Element | undefined | null, name: string) {
  if (!element) return "";
  return element.getAttributeNS(word, name) ?? element.getAttribute(`w:${name}`) ?? "";
}

function childBy(element: Element | undefined | null, name: string) {
  if (!element) return undefined;
  return [...element.children].find((child) => child.localName === name);
}

function twips(value: string) {
  const number = Number(value);
  return Number.isFinite(number) ? Math.round(number * 96 / 1440) : 0;
}

function parseXml(xml: string) {
  return new DOMParser().parseFromString(xml, "application/xml");
}

function takeMeta(html: string) {
  const match = html.match(/<!--lint-meta ([^>]*?)-->\s*$/);
  if (!match || match.index == null) return { html, paper: defaultPaper, fontPx: 16, header: "", footer: "" };
  try {
    const data = JSON.parse(decodeURIComponent(match[1])) as { paper?: Paper; fontPx?: number; header?: string; footer?: string };
    return { html: html.slice(0, match.index), paper: data.paper ?? defaultPaper, fontPx: data.fontPx || 16, header: data.header ?? "", footer: data.footer ?? "" };
  } catch {
    return { html, paper: defaultPaper, fontPx: 16, header: "", footer: "" };
  }
}

async function readDocx(zip: JSZip) {
  const xml = await zip.file("word/document.xml")?.async("string");
  if (!xml) return null;
  const body = parseXml(xml).getElementsByTagNameNS(word, "body")[0];
  if (!body) return null;
  const stylesXml = await zip.file("word/styles.xml")?.async("string");
  const numberingXml = await zip.file("word/numbering.xml")?.async("string");
  const relsXml = await zip.file("word/_rels/document.xml.rels")?.async("string");
  const defaults = readDefaults(stylesXml);
  const numbering = readNumbering(numberingXml);
  const rels = readRels(relsXml);
  const images = await readImages(zip, rels);
  const paper = readPaper(body);
  const sect = [...body.getElementsByTagNameNS(word, "sectPr")].at(-1);
  const header = await readStory(zip, rels, sect, "headerReference", images, defaults);
  const footer = await readStory(zip, rels, sect, "footerReference", images, defaults);
  const html = renderChildren(body, { numbering, counters: new Map(), images, defaults, breaks: true });
  return { html, paper, fontPx: defaults.sizePx, header, footer };
}

function readRels(xml: string | undefined) {
  const map = new Map<string, { path: string; type: string }>();
  if (!xml) return map;
  for (const rel of [...parseXml(xml).getElementsByTagName("Relationship")]) {
    const id = rel.getAttribute("Id") ?? "";
    const target = rel.getAttribute("Target") ?? "";
    const type = rel.getAttribute("Type") ?? "";
    if (!id || !target) continue;
    const clean = decodeURIComponent(target).replace(/^\/+/, "");
    map.set(id, { path: clean.startsWith("word/") ? clean : `word/${clean}`, type });
  }
  return map;
}

async function readImages(zip: JSZip, rels: Map<string, { path: string; type: string }>) {
  const images = new Map<string, string>();
  for (const [id, rel] of rels) {
    if (!rel.type.endsWith("/image")) continue;
    const file = zip.file(rel.path);
    if (!file) continue;
    const ext = rel.path.split(".").pop()?.toLowerCase();
    const mime = ext === "jpg" || ext === "jpeg" ? "image/jpeg" : ext === "gif" ? "image/gif" : "image/png";
    images.set(id, `data:${mime};base64,${await file.async("base64")}`);
  }
  return images;
}

async function readStory(zip: JSZip, rels: Map<string, { path: string; type: string }>, sect: Element | undefined, name: string, images: Map<string, string>, defaults: Defaults) {
  if (!sect) return "";
  const refs = [...sect.getElementsByTagNameNS(word, name)];
  const ref = refs.find((item) => wordAttr(item, "type") === "default") ?? refs[0];
  const id = ref?.getAttributeNS(relNs, "id") ?? ref?.getAttribute("r:id") ?? "";
  const target = rels.get(id);
  if (!target) return "";
  const xml = await zip.file(target.path)?.async("string");
  if (!xml) return "";
  return renderChildren(parseXml(xml).documentElement, { numbering: new Map(), counters: new Map(), images, defaults, breaks: false });
}

function readPaper(body: Element): Paper {
  const sect = [...body.getElementsByTagNameNS(word, "sectPr")].at(-1);
  const size = childBy(sect, "pgSz");
  const mar = childBy(sect, "pgMar");
  let width = twips(wordAttr(size, "w")) || defaultPaper.width;
  let height = twips(wordAttr(size, "h")) || defaultPaper.height;
  if (wordAttr(size, "orient") === "landscape" && width < height) [width, height] = [height, width];
  const paper = {
    width: Math.max(width, 320),
    height: Math.max(height, 320),
    top: twips(wordAttr(mar, "top")) || defaultPaper.top,
    right: twips(wordAttr(mar, "right")) || defaultPaper.right,
    bottom: twips(wordAttr(mar, "bottom")) || defaultPaper.bottom,
    left: twips(wordAttr(mar, "left")) || defaultPaper.left,
  };
  if (paper.top + paper.bottom > paper.height - 160) {
    paper.top = 48;
    paper.bottom = 48;
  }
  if (paper.left + paper.right > paper.width - 160) {
    paper.left = 48;
    paper.right = 48;
  }
  return paper;
}

function readDefaults(xml: string | undefined): Defaults {
  const defaults = { before: 0, after: 0, sizePx: 16 };
  if (!xml) return defaults;
  const doc = parseXml(xml);
  const spacing = childBy(doc.getElementsByTagNameNS(word, "pPrDefault")[0], "spacing") ?? doc.getElementsByTagNameNS(word, "pPrDefault")[0]?.getElementsByTagNameNS(word, "spacing")[0];
  const size = doc.getElementsByTagNameNS(word, "rPrDefault")[0]?.getElementsByTagNameNS(word, "sz")[0];
  if (spacing) {
    defaults.before = twips(wordAttr(spacing, "before"));
    defaults.after = twips(wordAttr(spacing, "after"));
  }
  const halfPoints = Number(wordAttr(size, "val"));
  if (halfPoints > 0) defaults.sizePx = Math.max(10, Math.round(halfPoints / 2 * 96 / 72));
  return defaults;
}

function readNumbering(xml: string | undefined) {
  const result = new Map<string, Level[]>();
  if (!xml) return result;
  const doc = parseXml(xml);
  const abstracts = new Map<string, Level[]>();
  for (const abs of [...doc.getElementsByTagNameNS(word, "abstractNum")]) {
    const levels: Level[] = [];
    for (const lvl of [...abs.children].filter((child) => child.localName === "lvl")) {
      levels[Number(wordAttr(lvl, "ilvl")) || 0] = {
        start: Number(wordAttr(childBy(lvl, "start"), "val")) || 1,
        format: wordAttr(childBy(lvl, "numFmt"), "val") || "decimal",
        text: wordAttr(childBy(lvl, "lvlText"), "val") || "%1.",
        suff: wordAttr(childBy(lvl, "suff"), "val") || "tab",
      };
    }
    abstracts.set(wordAttr(abs, "abstractNumId"), levels);
  }
  for (const num of [...doc.getElementsByTagNameNS(word, "num")]) {
    const levels = (abstracts.get(wordAttr(childBy(num, "abstractNumId"), "val")) ?? []).map((level) => ({ ...level }));
    for (const over of [...num.children].filter((child) => child.localName === "lvlOverride")) {
      const index = Number(wordAttr(over, "ilvl")) || 0;
      const start = wordAttr(childBy(over, "startOverride"), "val");
      if (levels[index] && start) levels[index] = { ...levels[index], start: Number(start) || 1 };
    }
    result.set(wordAttr(num, "numId"), levels);
  }
  return result;
}

function renderChildren(root: Element, ctx: DocContext) {
  let html = "";
  for (const child of [...root.children]) {
    if (child.localName === "sectPr") continue;
    if (child.localName === "p") html += renderParagraph(child, ctx);
    else if (child.localName === "tbl") html += renderTable(child, ctx);
    else if (child.localName === "sdt") {
      const content = childBy(child, "sdtContent");
      if (content) html += renderChildren(content, ctx);
    }
  }
  return html;
}

function renderParagraph(paragraph: Element, ctx: DocContext) {
  const pPr = childBy(paragraph, "pPr");
  const style = paragraphStyle(pPr, ctx.defaults);
  const label = listLabel(pPr, ctx);
  const segments = [""];
  let leadBreak = false;
  const add = (value: string) => { segments[segments.length - 1] += value; };
  const pageBreak = () => {
    if (!ctx.breaks) return;
    if (!segments[segments.length - 1]) leadBreak = segments.length === 1;
    else segments.push("");
  };
  const visit = (element: Element) => {
    for (const child of [...element.children]) {
      if (child.localName === "r") appendRun(child, add, pageBreak, ctx);
      else if (child.localName === "hyperlink" || child.localName === "ins" || child.localName === "smartTag" || child.localName === "sdtContent") visit(child);
      else if (child.localName === "sdt") {
        const content = childBy(child, "sdtContent");
        if (content) visit(content);
      }
    }
  };
  visit(paragraph);
  let html = leadBreak ? `<div data-page-break="true"></div>` : "";
  segments.forEach((part, index) => {
    if (!part && index > 0) return;
    if (index > 0) html += `<div data-page-break="true"></div>`;
    html += `<p style="${style}">${(index === 0 ? label : "") + part || "<br>"}</p>`;
  });
  for (const box of [...paragraph.getElementsByTagNameNS(word, "txbxContent")]) {
    if (!unusedFallback(box)) html += renderChildren(box, ctx);
  }
  return html;
}

function unusedFallback(element: Element) {
  let current: Element | null = element;
  let fallback: Element | null = null;
  while (current) {
    if (current.localName === "Fallback") fallback = current;
    if (current.localName === "AlternateContent" && fallback) {
      const choice = [...current.children].find((child) => child.localName === "Choice");
      return !!choice && choice.getElementsByTagNameNS(word, "t").length > 0;
    }
    current = current.parentElement;
  }
  return false;
}

function appendRun(run: Element, add: (value: string) => void, pageBreak: () => void, ctx: DocContext) {
  for (const child of [...run.children]) {
    if (child.localName === "lastRenderedPageBreak" || (child.localName === "br" && wordAttr(child, "type") === "page")) {
      pageBreak();
      continue;
    }
    if (child.localName === "br" || child.localName === "cr") {
      add("<br>");
      continue;
    }
    if (child.localName === "tab") {
      add("\t");
      continue;
    }
    if (child.localName === "t") {
      add(wrapRun(escapeHtml(child.textContent ?? ""), run));
      continue;
    }
    if (child.localName === "drawing" || child.localName === "pict" || child.localName === "object") {
      const image = imageHtml(child, ctx.images);
      if (image) add(image);
    }
  }
}

function imageHtml(node: Element, images: Map<string, string>) {
  const blip = node.getElementsByTagNameNS(drawingNs, "blip")[0];
  const id = blip?.getAttributeNS(relNs, "embed") ?? blip?.getAttribute("r:embed") ?? "";
  const src = images.get(id);
  return src ? `<img src="${src}" alt="" style="max-width:100%;height:auto">` : "";
}

function wrapRun(html: string, run: Element) {
  if (!html) return "";
  const props = childBy(run, "rPr");
  const on = (name: string) => {
    const node = props ? childBy(props, name) : undefined;
    const value = wordAttr(node, "val");
    return !!node && value !== "0" && value !== "false" && value !== "off";
  };
  if (on("b") || on("bCs")) html = `<strong>${html}</strong>`;
  if (on("i") || on("iCs")) html = `<em>${html}</em>`;
  if (on("u")) html = `<span style="text-decoration:underline">${html}</span>`;
  const vert = wordAttr(childBy(props, "vertAlign"), "val");
  if (vert === "superscript") html = `<sup>${html}</sup>`;
  if (vert === "subscript") html = `<sub>${html}</sub>`;
  return html;
}

function paragraphStyle(pPr: Element | undefined, defaults: Defaults) {
  const align = wordAttr(childBy(pPr, "jc"), "val");
  const textAlign = align === "center" || align === "right" || align === "both" ? (align === "both" ? "justify" : align) : "left";
  const spacing = childBy(pPr, "spacing");
  const before = spacing ? twips(wordAttr(spacing, "before")) : defaults.before;
  const after = spacing ? twips(wordAttr(spacing, "after")) : defaults.after;
  const line = spacing ? Number(wordAttr(spacing, "line")) : 0;
  const rule = spacing ? wordAttr(spacing, "lineRule") : "";
  const indent = childBy(pPr, "ind");
  const left = twips(wordAttr(indent, "left"));
  const hanging = twips(wordAttr(indent, "hanging"));
  const first = twips(wordAttr(indent, "firstLine"));
  const parts = [`text-align:${textAlign}`];
  if (before) parts.push(`margin-top:${before}px`);
  if (after) parts.push(`margin-bottom:${after}px`);
  if (line > 0 && rule !== "exact" && rule !== "atLeast") parts.push(`line-height:${(line / 240).toFixed(2)}`);
  if (left) parts.push(`padding-left:${left}px`);
  if (hanging) parts.push(`text-indent:-${hanging}px`);
  else if (first) parts.push(`text-indent:${first}px`);
  return parts.join(";");
}

function listLabel(pPr: Element | undefined, ctx: DocContext) {
  const numPr = childBy(pPr, "numPr");
  if (!numPr) return "";
  const numId = wordAttr(childBy(numPr, "numId"), "val");
  if (!numId || numId === "0") return "";
  const ilvl = Number(wordAttr(childBy(numPr, "ilvl"), "val")) || 0;
  const levels = ctx.numbering.get(numId);
  const level = levels?.[ilvl] ?? { start: 1, format: "decimal", text: "%1.", suff: "tab" };
  const counts = ctx.counters.get(numId) ?? [];
  while (counts.length <= ilvl) counts.push(0);
  for (let index = ilvl + 1; index < counts.length; index += 1) counts[index] = 0;
  counts[ilvl] = counts[ilvl] > 0 ? counts[ilvl] + 1 : level.start;
  ctx.counters.set(numId, counts);
  const label = level.format === "bullet" ? level.text : level.text.replace(/%(\d)/g, (_, n) => formatCount(levels?.[Number(n) - 1]?.format ?? level.format, counts[Number(n) - 1] || 0));
  const gap = level.suff === "nothing" ? "" : level.suff === "space" ? " " : "\t";
  return escapeHtml(`${label}${gap}`);
}

function formatCount(format: string, value: number) {
  if (value <= 0 || format === "none" || format === "bullet") return "";
  if (format === "lowerLetter" || format === "upperLetter") {
    const base = format === "upperLetter" ? 65 : 97;
    let n = value;
    let out = "";
    while (n > 0) {
      n -= 1;
      out = String.fromCharCode(base + (n % 26)) + out;
      n = Math.floor(n / 26);
    }
    return out;
  }
  if (format === "lowerRoman" || format === "upperRoman") {
    const roman = toRoman(value);
    return format === "lowerRoman" ? roman.toLowerCase() : roman;
  }
  if (format === "russianLower" || format === "russianUpper") {
    const alphabet = "абвгдежзиклмнопрстуфхцчшщэюя";
    const letter = alphabet[(value - 1) % alphabet.length] ?? String(value);
    return format === "russianUpper" ? letter.toUpperCase() : letter;
  }
  return String(value);
}

function toRoman(value: number) {
  const pairs: [number, string][] = [[1000, "M"], [900, "CM"], [500, "D"], [400, "CD"], [100, "C"], [90, "XC"], [50, "L"], [40, "XL"], [10, "X"], [9, "IX"], [5, "V"], [4, "IV"], [1, "I"]];
  let n = value;
  let out = "";
  for (const [step, glyph] of pairs) while (n >= step) { out += glyph; n -= step; }
  return out;
}

function renderTable(table: Element, ctx: DocContext) {
  const rows = [...table.children].filter((child) => child.localName === "tr").map((row) => {
    const cells = [...row.children].filter((child) => child.localName === "tc").map((cell) => {
      const span = Number(wordAttr(childBy(childBy(cell, "tcPr"), "gridSpan"), "val")) || 1;
      return `<td${span > 1 ? ` colspan="${span}"` : ""}>${renderChildren(cell, ctx) || "<br>"}</td>`;
    }).join("");
    return `<tr>${cells}</tr>`;
  }).join("");
  return `<table><tbody>${rows}</tbody></table>`;
}

function whole(value: string) {
  return new RegExp(`(?<![${letter}])${value}(?![${letter}])`, "gi");
}

function escapeHtml(value: string) {
  return value.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;");
}

function scoreOf(list: Issue[]) {
  const critical = list.filter((item) => item.kind === "critical").length;
  return Math.max(0, Math.min(100, 100 - critical * 20 - (list.length - critical) * 10));
}

function stripMarksFromHtml(html: string) {
  const root = document.createElement("div");
  root.innerHTML = html;
  root.querySelectorAll("mark[data-issue]").forEach((mark) => mark.replaceWith(mark.textContent ?? ""));
  return root.innerHTML;
}

function markQuotes(html: string, issues: Issue[]) {
  const root = document.createElement("div");
  root.innerHTML = html;
  const pending = issues.filter((item) => item.quote);
  const placed = new Set<string>();
  for (const textNode of walkText(root)) {
    const value = textNode.nodeValue ?? "";
    const hits: { start: number; end: number; issue: Issue }[] = [];
    for (const issue of pending) {
      if (!issue.quote || placed.has(issue.id)) continue;
      const start = value.indexOf(issue.quote);
      if (start < 0) continue;
      if (hits.some((item) => start < item.end && start + issue.quote.length > item.start)) continue;
      hits.push({ start, end: start + issue.quote.length, issue });
      placed.add(issue.id);
    }
    if (hits.length === 0) continue;
    hits.sort((a, b) => a.start - b.start);
    const fragment = document.createDocumentFragment();
    let cursor = 0;
    for (const hit of hits) {
      if (hit.start > cursor) fragment.append(value.slice(cursor, hit.start));
      const mark = document.createElement("mark");
      mark.dataset.issue = hit.issue.id;
      mark.dataset.kind = hit.issue.kind;
      mark.textContent = hit.issue.quote;
      fragment.append(mark);
      cursor = hit.end;
    }
    if (cursor < value.length) fragment.append(value.slice(cursor));
    textNode.parentNode?.replaceChild(fragment, textNode);
  }
  return root.innerHTML;
}

function markIssues(html: string) {
  const root = document.createElement("div");
  root.innerHTML = html;
  const issues: Issue[] = [];
  const texts = [...walkText(root)];
  for (const textNode of texts) {
    const value = textNode.nodeValue ?? "";
    const matches = findMatches(value);
    if (matches.length === 0) continue;
    const fragment = document.createDocumentFragment();
    let cursor = 0;
    for (const match of matches) {
      if (match.start > cursor) fragment.append(value.slice(cursor, match.start));
      const mark = document.createElement("mark");
      mark.dataset.issue = match.id;
      mark.dataset.kind = match.kind;
      mark.textContent = match.quote;
      fragment.append(mark);
      issues.push(match);
      cursor = match.end;
    }
    if (cursor < value.length) fragment.append(value.slice(cursor));
    textNode.parentNode?.replaceChild(fragment, textNode);
  }
  return { html: root.innerHTML, issues };
}

function walkText(root: HTMLElement) {
  const nodes: Text[] = [];
  const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
  let current = walker.nextNode();
  while (current) {
    nodes.push(current as Text);
    current = walker.nextNode();
  }
  return nodes;
}

function findMatches(value: string) {
  const rules: { kind: Kind; pattern: RegExp; note: string; suggestion: (quote: string) => string | null }[] = [
    { kind: "critical", pattern: /(?:утвердить|утверждаю|приказываю)[\s\S]{0,120}контроль\s+за\s+исполнением[\s\S]{0,20}(?:оставляю|возложить|возлагаю)/gi, note: "Проверьте формулировку пункта о контроле исполнения.", suggestion: () => null },
    { kind: "critical", pattern: /утративш[а-яё]*\s+силу/gi, note: "Есть ссылка на акт, который мог утратить силу.", suggestion: () => null },
    { kind: "critical", pattern: /(?:сумм[аы]|финансировани[ея]|стоимост[ьи])[^\d]{0,25}(\d[\d\s.,]*)[^\d]{0,60}(\d[\d\s.,]*)/gi, note: "В одной формулировке встречаются разные суммы. Сверьте расчёты.", suggestion: () => null },
    { kind: "spelling", pattern: whole("статьей"), note: "Нужна буква ё: «статьёй».", suggestion: (quote) => quote.replace(/статьей/i, "статьёй") },
    { kind: "spelling", pattern: whole("еще"), note: "В служебном тексте лучше «ещё».", suggestion: () => "ещё" },
    { kind: "spelling", pattern: new RegExp(`(?<![${letter}])агенств(?!т)`, "gi"), note: "Похоже на опечатку: «агентство».", suggestion: (quote) => quote.replace(/агенств/i, "агентств") },
    { kind: "spelling", pattern: whole("колличество"), note: "Опечатка: «количество».", suggestion: () => "количество" },
    { kind: "spelling", pattern: whole("следущий"), note: "Опечатка: «следующий».", suggestion: () => "следующий" },
    { kind: "spelling", pattern: whole("будующее"), note: "Опечатка: «будущее».", suggestion: () => "будущее" },
    { kind: "spelling", pattern: whole("расчитать"), note: "Опечатка: «рассчитать».", suggestion: () => "рассчитать" },
    { kind: "spelling", pattern: whole("вообщем"), note: "Нужно писать «в общем».", suggestion: () => "в общем" },
    { kind: "spelling", pattern: /в течении/gi, note: "О времени пишут «в течение».", suggestion: () => "в течение" },
    { kind: "spelling", pattern: /из за/gi, note: "Пишется через дефис: «из-за».", suggestion: () => "из-за" },
    { kind: "spelling", pattern: new RegExp(`(?<![${letter}])([${letter}]{3,})\\s+\\1(?![${letter}])`, "gi"), note: "Слово повторяется подряд.", suggestion: (quote) => quote.split(/\s+/)[0] ?? quote },
    { kind: "space", pattern: / {2,}|\t+/g, note: "Лишний пробел.", suggestion: () => " " },
    { kind: "space", pattern: / +(?=[,.;:!?»])/g, note: "Пробел перед знаком препинания.", suggestion: () => "" },
    { kind: "space", pattern: /(?<=[«(]) +/g, note: "Пробел после открывающей скобки или кавычки.", suggestion: () => "" },
    { kind: "reference", pattern: /№\s*(?!\d)/g, note: "У ссылки нет номера.", suggestion: () => null },
    { kind: "reference", pattern: new RegExp(`(?<![${letter}.])(?:п|ст|ч)\\.\\s*(?!\\d)`, "gi"), note: "После сокращения нет номера пункта, части или статьи.", suggestion: () => null },
    { kind: "reference", pattern: new RegExp(`(?<![${letter}])приложени(?:е|я|ю|и)(?![${letter}])(?!\\s+к\\b|\\s*№\\s*\\d|\\s+\\d)`, "gi"), note: "У приложения не указан номер.", suggestion: () => null },
    { kind: "reference", pattern: /_{2,}/g, note: "В ссылке оставлено пустое место.", suggestion: () => null },
    { kind: "reference", pattern: /https?:\/\/(?![\w.-]+\.[a-zа-я]{2,})\S*/gi, note: "Ссылка выглядит неполной.", suggestion: () => null },
    { kind: "reference", pattern: /утративш[а-яё]*/gi, note: "Возможная ссылка на акт, который уже не действует.", suggestion: () => null },
    { kind: "reference", pattern: new RegExp(String.raw`\d{1,2}\s+(?:${months})\s+(?:19\d{2}|200\d|201[0-4])`, "gi"), note: "Дата раньше 2015 года. Проверьте, что документ ещё действует.", suggestion: () => null },
  ];
  const found: Match[] = [];
  for (const rule of rules) {
    for (const match of value.matchAll(rule.pattern)) {
      const quote = match[0];
      if (!quote) continue;
      const start = match.index ?? 0;
      found.push({ id: crypto.randomUUID(), kind: rule.kind, quote, suggestion: rule.suggestion(quote), note: rule.note, start, end: start + quote.length });
    }
  }
  found.sort((a, b) => a.start - b.start);
  const kept: Match[] = [];
  for (const match of found) {
    if (kept.some((item) => match.start < item.end && match.end > item.start)) continue;
    kept.push(match);
  }
  return kept;
}
