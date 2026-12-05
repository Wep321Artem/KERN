"use client";

import { useEffect, useRef, useState, type ReactNode, type RefObject } from "react";
import { documentCheck, getDocument, type DocumentCard, type DocumentCheck } from "../documents";

const cardFields: { key: keyof DocumentCard; label: string }[] = [
  { key: "readingMethod", label: "Способ чтения" },
  { key: "fileForm", label: "Форма файла" },
  { key: "actLevel", label: "Уровень акта" },
  { key: "actType", label: "Вид акта" },
  { key: "headerAuthority", label: "Орган в шапке" },
  { key: "headerCheckNote", label: "Сверка шапки" },
  { key: "identicalFileHash", label: "Отметка файла" },
  { key: "firstPageSignature", label: "Подпись на первой странице" },
  { key: "instructionFragment", label: "Поручение" },
  { key: "compilerFragment", label: "Составитель" },
  { key: "departmentHeadMention", label: "Начальник отдела" },
  { key: "openingLines", label: "Первые строки" },
];

export function DocumentCardDialog({ id, onClose }: { id: number; onClose: () => void }) {
  const panel = useRef<HTMLDivElement>(null);
  const [card, setCard] = useState<DocumentCard | null>(null);
  const [check, setCheck] = useState<DocumentCheck | null>(null);
  const [error, setError] = useState("");
  const [fileError, setFileError] = useState("");
  useDialog(onClose, panel);

  useEffect(() => {
    let ignore = false;
    void (async () => {
      const [cardResult, checkResult] = await Promise.all([getDocument(id), documentCheck(id)]);
      if (ignore) return;
      if ("error" in cardResult) {
        setError(cardResult.error);
        return;
      }
      setCard(cardResult.card);
      if ("check" in checkResult) setCheck(checkResult.check);
    })();
    return () => {
      ignore = true;
    };
  }, [id]);

  function openPdf() {
    setFileError("");
    const tab = window.open(`/document-file/${id}`, "_blank", "noopener");
    if (!tab) setFileError("Разрешите открытие вкладки, чтобы посмотреть PDF.");
  }

  const shown = card ? cardFields.flatMap((field) => {
    const value = card[field.key];
    if (typeof value !== "string" || !value.trim()) return [];
    return [{ label: field.label, value: field.key === "readingMethod" && value === "upload" ? "Загрузка файла" : value }];
  }) : [];

  return (
    <DialogShell panel={panel} titleId="card-title" onClose={onClose} wide>
      <div className="flex items-start gap-3">
        <div className="min-w-0 flex-1">
          <p className="text-[12px] leading-[18px] font-bold tracking-[0.12px] text-[var(--brand)]">Карточка документа</p>
          <h2 id="card-title" className="mt-1 text-[24px] leading-[31px] font-extrabold tracking-[-0.45px]">{card?.fileName ?? "Документ"}</h2>
        </div>
        <CloseButton onClose={onClose} />
      </div>
      {error ? <p className="text-[14px] leading-5 font-medium text-[#9b2c2c]">{error}</p> : !card ? <p className="text-[14px] leading-5 font-medium text-[#5d6f82]">Загрузка карточки…</p> : (
        <>
          <div className="flex flex-wrap items-center gap-2 text-[13px] leading-5 font-semibold text-[#5d6f82]">
            <span className={`rounded-full px-2.5 py-1 ${card.status === "checked" ? "bg-[var(--brand-soft)] text-[var(--brand)]" : "bg-[#f1f5fa] text-[#5d6f82]"}`}>{card.status === "checked" ? "Проверен" : "На проверке"}</span>
            <span>{card.pdfPageCount} стр.</span>
            {card.createdAt ? <span>{new Date(card.createdAt).toLocaleString("ru-RU")}</span> : null}
          </div>
          {shown.length > 0 ? (
            <dl className="grid gap-3">
              {shown.map((field) => (
                <div key={field.label}>
                  <dt className="text-[12px] leading-[18px] font-bold text-[#5d6f82]">{field.label}</dt>
                  <dd className="mt-0.5 text-[14px] leading-5 font-medium whitespace-pre-wrap">{field.value}</dd>
                </div>
              ))}
            </dl>
          ) : <p className="text-[14px] leading-5 font-medium text-[#5d6f82]">Дополнительных маркеров нет.</p>}
          <div className="rounded-[16px] border border-[#dfe8f2] bg-[#f8fbff] px-4 py-3">
            <p className="text-[13px] leading-5 font-bold">Проверка комплекта</p>
            {check ? (
              <>
                {check.summary ? <p className="mt-1 text-[13px] leading-5 font-medium text-[#4f647a]">{check.summary}</p> : null}
                {check.findings.length > 0 ? <ul className="mt-2 flex flex-col gap-1">{check.findings.map((finding) => <li key={finding.id} className="text-[13px] leading-5 font-medium text-[#9b2c2c]">{finding.message}</li>)}</ul> : null}
              </>
            ) : <p className="mt-1 text-[13px] leading-5 font-medium text-[#4f647a]">Проверки пока нет.</p>}
          </div>
          {fileError ? <p className="text-[13px] leading-[18px] font-medium text-[#9b2c2c]">{fileError}</p> : null}
          <div className="flex flex-col-reverse gap-2 min-[480px]:flex-row min-[480px]:justify-end">
            <button type="button" onClick={onClose} className="h-12 rounded-[13px] border border-[#dfe8f2] bg-white px-4 text-[15px] leading-6 font-semibold text-[#4f647a]">Закрыть</button>
            <button type="button" onClick={openPdf} className="h-12 rounded-[13px] border border-[var(--brand-border)] bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] px-4 text-[15px] leading-6 font-semibold text-white shadow-[0_3px_5px_rgba(6,25,46,0.18)]">Открыть PDF</button>
          </div>
        </>
      )}
    </DialogShell>
  );
}

function DialogShell({ panel, titleId, onClose, wide, children }: { panel: RefObject<HTMLDivElement | null>; titleId: string; onClose: () => void; wide?: boolean; children: ReactNode }) {
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-[rgba(11,31,51,0.45)] px-4 py-8" onClick={onClose}>
      <div
        ref={panel}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        tabIndex={-1}
        onClick={(event) => event.stopPropagation()}
        className={`flex max-h-[min(760px,calc(100dvh-64px))] w-full flex-col gap-5 overflow-y-auto rounded-[24px] border border-[#dfe8f2] bg-white p-6 shadow-[0_12px_40px_rgba(11,31,51,0.18)] outline-none min-[480px]:p-7 ${wide ? "max-w-[640px]" : "max-w-[480px]"}`}
      >
        {children}
      </div>
    </div>
  );
}

function CloseButton({ onClose }: { onClose: () => void }) {
  return (
    <button type="button" aria-label="Закрыть" onClick={onClose} className="flex size-8 shrink-0 items-center justify-center rounded-[10px] bg-[#f1f5fa]">
      <img src="/documents/toast-close.svg" width={16} height={16} alt="" className="max-w-none" />
    </button>
  );
}

function useDialog(onClose: () => void, panel: RefObject<HTMLDivElement | null>) {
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
  }, [onClose, panel]);
}
