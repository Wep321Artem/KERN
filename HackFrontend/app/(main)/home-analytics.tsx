"use client";

import { useCallback, useEffect, useState, type ReactNode } from "react";
import { downloadSheet } from "./sheet-xlsx";

type Bucket = { key: string; label: string; count: number };
type ActsReport = { year?: number; total: number; withoutDate: number; byMonth: Bucket[]; byType: Bucket[]; rows: ActRow[] };
type ActRow = { fileName: string; createdAt: string; actType: string | null; hasDate: boolean };
type DecisionsReport = { year?: number; total: number; byKind: Bucket[]; rows: DecisionRow[] };
type DecisionRow = { fileName: string; kind: string; label: string; text: string; createdAt: string };
type AmountsReport = { year?: number; total: number; byMonth: Bucket[]; rows: AmountRow[] };
type AmountRow = { fileName: string; createdAt: string; value: number; purpose: string | null };
type ActivityReport = { year?: number; total: number; byAction: Bucket[]; byUser: Bucket[]; rows: ActivityRow[] };
type ActivityRow = { userName: string; fileName: string; label: string; occurredAt: string };
type Load<T> = { status: "loading" } | { status: "ok"; data: T } | { status: "error"; error: string };

type Tab = "ministry" | "users";

const years = [2026, 2025, 2024, 2023, 2022, 2021, 2020, 2019, 2018];

export function HomeAnalytics() {
  const [tab, setTab] = useState<Tab>("ministry");
  const [year, setYear] = useState<number | "all">(2025);
  const [yearError, setYearError] = useState("");
  const [acts, setActs] = useState<Load<ActsReport>>({ status: "loading" });
  const [decisions, setDecisions] = useState<Load<DecisionsReport>>({ status: "loading" });
  const [amounts, setAmounts] = useState<Load<AmountsReport>>({ status: "loading" });
  const [activity, setActivity] = useState<Load<ActivityReport>>({ status: "loading" });

  const load = useCallback(async () => {
    setYearError("");
    setActs({ status: "loading" });
    setDecisions({ status: "loading" });
    setAmounts({ status: "loading" });
    setActivity({ status: "loading" });
    const query = year === "all" ? "" : `?year=${year}`;
    const [actsResult, decisionsResult, amountsResult, activityResult] = await Promise.all([
      loadReport<ActsReport>("acts", query),
      loadReport<DecisionsReport>("decisions", query),
      loadReport<AmountsReport>("amounts", query),
      loadReport<ActivityReport>("activity", query),
    ]);
    if (actsResult.auth || decisionsResult.auth || amountsResult.auth || activityResult.auth) {
      window.location.assign("/auth");
      return;
    }
    setYearError(actsResult.yearError || decisionsResult.yearError || amountsResult.yearError || activityResult.yearError || "");
    setActs(toLoad(actsResult));
    setDecisions(toLoad(decisionsResult));
    setAmounts(toLoad(amountsResult));
    setActivity(toLoad(activityResult));
  }, [year]);

  useEffect(() => {
    void load();
  }, [load]);

  const suffix = year === "all" ? "vse" : String(year);

  return (
    <div className="workspace-swap flex flex-col gap-[18px]">
      <div className="flex flex-col gap-3 min-[900px]:flex-row min-[900px]:items-end">
        <div className="min-w-0 flex-1">
          <h1 className="text-[clamp(36px,6vw,49px)] leading-[1.2] font-extrabold tracking-[-1.8px] min-[1100px]:leading-[59px]">Главная</h1>
          <p className="mt-1 text-[15px] leading-[22px] font-medium text-[#4f647a]">{tab === "ministry" ? "Что министерство сделало за год" : "Что сделали пользователи"}</p>
        </div>
        <label className="flex flex-col gap-1 text-[12px] font-semibold text-[#5d6f82]">
          Год
          <select value={year} onChange={(event) => setYear(event.target.value === "all" ? "all" : Number(event.target.value))} className="h-11 min-w-[140px] rounded-[12px] border border-[#dfe8f2] bg-white px-3 text-[14px] font-semibold text-[#16324d] outline-none focus:border-[var(--brand)]">
            <option value="all">Все годы</option>
            {years.map((item) => <option key={item} value={item}>{item}</option>)}
          </select>
        </label>
      </div>
      {yearError ? <p className="text-[14px] leading-5 font-medium text-[#9b2c2c]">{yearError}</p> : null}
      <div className="flex w-fit gap-1 rounded-[12px] border border-[#dfe8f2] bg-[#f1f5fa] p-1">
        <TabButton pressed={tab === "ministry"} onClick={() => setTab("ministry")} label="Министерство" />
        <TabButton pressed={tab === "users"} onClick={() => setTab("users")} label="Пользователи" />
      </div>

      {tab === "ministry" ? (
        <>
          <ReportCard title="Выпуск актов" hint={acts.status === "ok" ? `${acts.data.total} с датой в шапке` : undefined} state={acts} onRetry={() => void loadOne("acts", year, setActs, setYearError)}>
            {acts.status === "ok" ? (
              <>
                <div className="grid gap-4 min-[980px]:grid-cols-[1.4fr_0.8fr]">
                  <Bars title="По месяцам" items={acts.data.byMonth} empty={emptyYear(acts.data.total, acts.data.rows.length)} />
                  <Bars title="Тип акта" items={acts.data.byType} horizontal empty={acts.data.byType.every((item) => item.count === 0)} />
                </div>
                {acts.data.withoutDate > 0 ? <p className="text-[13px] leading-5 font-medium text-[#5d6f82]">Без даты в шапке: {acts.data.withoutDate}</p> : null}
                <DataTable
                  columns={["Документ", "Дата", "Тип", "Дата из шапки"]}
                  rows={acts.data.rows.map((row) => [row.fileName, formatDay(row.createdAt), row.actType?.trim() || "Тип не указан", row.hasDate ? "да" : "нет"])}
                  empty={emptyYear(acts.data.total, acts.data.rows.length)}
                  onExcel={() => void downloadSheet(`akty-${suffix}.xlsx`, ["Документ", "Дата", "Тип", "Дата из шапки"], acts.data.rows.map((row) => [row.fileName, parseUtc(row.createdAt), row.actType?.trim() || "Тип не указан", row.hasDate ? "да" : "нет"]))}
                />
              </>
            ) : null}
          </ReportCard>

          <ReportCard title="Пункты решений" hint={decisions.status === "ok" ? String(decisions.data.total) : undefined} state={decisions} onRetry={() => void loadOne("decisions", year, setDecisions, setYearError)}>
            {decisions.status === "ok" ? (
              <>
                <Bars title="Пункты решений" items={decisions.data.byKind} empty={emptyYear(decisions.data.total, decisions.data.rows.length)} />
                <DataTable
                  columns={["Документ", "Дата акта", "Решение", "Формулировка"]}
                  rows={decisions.data.rows.map((row) => [row.fileName, formatDay(row.createdAt), row.label, row.text])}
                  empty={emptyYear(decisions.data.total, decisions.data.rows.length)}
                  onExcel={() => void downloadSheet(`resheniya-${suffix}.xlsx`, ["Документ", "Дата акта", "Решение", "Формулировка"], decisions.data.rows.map((row) => [row.fileName, parseUtc(row.createdAt), row.label, row.text]))}
                />
              </>
            ) : null}
          </ReportCard>

          <ReportCard title="Какие суммы названы" state={amounts} onRetry={() => void loadOne("amounts", year, setAmounts, setYearError)}>
            {amounts.status === "ok" ? (
              <>
                <Bars title="Сколько сумм названо" items={amounts.data.byMonth} empty={emptyYear(amounts.data.total, amounts.data.rows.length)} />
                <DataTable
                  columns={["Документ", "Дата акта", "Сумма, руб."]}
                  rows={amounts.data.rows.map((row) => [row.fileName, formatDay(row.createdAt), formatRub(row.value)])}
                  empty={emptyYear(amounts.data.total, amounts.data.rows.length)}
                  onExcel={() => void downloadSheet(`summy-${suffix}.xlsx`, ["Документ", "Дата акта", "Сумма, руб."], amounts.data.rows.map((row) => [row.fileName, parseUtc(row.createdAt), row.value]))}
                />
              </>
            ) : null}
          </ReportCard>
        </>
      ) : (
        <ReportCard title="Действия пользователей" state={activity} onRetry={() => void loadOne("activity", year, setActivity, setYearError)}>
          {activity.status === "ok" ? (
            activity.data.rows.length === 0 ? (
              <p className="text-[14px] leading-5 font-medium text-[#5d6f82]">Пока никто не загружал и не правил документы.</p>
            ) : (
              <>
                <div className="grid gap-4 min-[980px]:grid-cols-2">
                  <Bars title="По типу действия" items={activity.data.byAction} />
                  <Bars title="По людям" items={activity.data.byUser} horizontal />
                </div>
                <DataTable
                  columns={["Кто", "Документ", "Действие", "Когда"]}
                  rows={activity.data.rows.map((row) => [row.userName, row.fileName, row.label, formatWhen(row.occurredAt)])}
                  empty={false}
                  onExcel={() => void downloadSheet(`deystviya-${suffix}.xlsx`, ["Кто", "Документ", "Действие", "Когда"], activity.data.rows.map((row) => [row.userName, row.fileName, row.label, parseUtc(row.occurredAt)]))}
                />
              </>
            )
          ) : null}
        </ReportCard>
      )}
    </div>
  );
}

function TabButton({ pressed, onClick, label }: { pressed: boolean; onClick: () => void; label: string }) {
  return (
    <button type="button" aria-pressed={pressed} onClick={onClick} className={`rounded-[8px] px-3 py-2.5 text-[14px] leading-5 ${pressed ? "bg-white font-bold text-[var(--brand)] shadow-[0_1px_3px_rgba(17,45,72,0.09)]" : "font-semibold text-[#4f647a]"}`}>{label}</button>
  );
}

function ReportCard<T>({ title, hint, state, onRetry, children }: { title: string; hint?: string; state: Load<T>; onRetry: () => void; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-4 overflow-hidden rounded-[22px] border border-[#dfe8f2] bg-white p-5 shadow-[0_3px_10px_rgba(16,41,68,0.05)]">
      <div className="flex flex-wrap items-center gap-2">
        <h2 className="min-w-0 flex-1 text-[24px] leading-[31px] font-extrabold tracking-[-0.45px]">{title}</h2>
        {hint ? <span className="rounded-full bg-[var(--brand-soft)] px-2.5 py-1 text-[12px] font-bold text-[var(--brand)]">{hint}</span> : null}
      </div>
      {state.status === "loading" ? <p className="text-[14px] leading-5 font-medium text-[#5d6f82]">Загружаем отчёт…</p> : null}
      {state.status === "error" ? (
        <div className="flex flex-wrap items-center gap-3">
          <p className="text-[14px] leading-5 font-medium text-[#9b2c2c]">{state.error}</p>
          <button type="button" onClick={onRetry} className="h-9 rounded-[10px] border border-[#dfe8f2] bg-white px-3 text-[13px] font-semibold text-[#16324d] hover:bg-[#f1f5fa]">Повторить</button>
        </div>
      ) : null}
      {children}
    </section>
  );
}

function Bars({ title, items, horizontal = false, empty = false }: { title: string; items: Bucket[]; horizontal?: boolean; empty?: boolean }) {
  const max = Math.max(1, ...items.map((item) => item.count));
  return (
    <div className="rounded-[14px] border border-[#e6edf5] bg-[#f8fbff] p-3">
      <p className="text-[13px] leading-5 font-bold text-[#16324d]">{title}</p>
      {empty || items.length === 0 ? <p className="mt-2 text-[13px] leading-5 font-medium text-[#5d6f82]">За этот год записей нет.</p> : (
        <div className={`mt-3 ${horizontal ? "flex flex-col gap-2" : "flex h-[180px] items-end gap-1.5"}`}>
          {items.map((item) => (
            <div key={item.key} className={horizontal ? "grid grid-cols-[minmax(0,1fr)_52px] items-center gap-2" : "flex min-w-0 flex-1 flex-col items-center gap-1"}>
              {horizontal ? (
                <>
                  <div>
                    <p className="truncate text-[12px] font-semibold text-[#16324d]" title={item.label}>{item.label}</p>
                    <div className="mt-1 h-2 overflow-hidden rounded-full bg-[#dfe8f2]">
                      <span className="block h-full rounded-full bg-[var(--brand)]" style={{ width: `${(item.count / max) * 100}%` }} />
                    </div>
                  </div>
                  <p className="text-right text-[12px] font-bold text-[#16324d]">{item.count}</p>
                </>
              ) : (
                <>
                  <div className="flex h-[140px] w-full items-end rounded-[6px] bg-[#e7edf5]">
                    <span className="w-full rounded-t-[6px] bg-[var(--brand)]" style={{ height: `${(item.count / max) * 100}%` }} title={`${item.label}: ${item.count}`} />
                  </div>
                  <p className="w-full truncate text-center text-[10px] font-semibold text-[#5d6f82]">{item.label}</p>
                </>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

function DataTable({ columns, rows, empty, onExcel }: { columns: string[]; rows: string[][]; empty: boolean; onExcel: () => void }) {
  return (
    <div className="flex flex-col gap-2">
      <div className="flex justify-end">
        <button type="button" onClick={onExcel} disabled={rows.length === 0} className="h-9 rounded-[10px] border border-[#dfe8f2] bg-white px-3 text-[13px] font-semibold text-[#16324d] hover:bg-[#f1f5fa] disabled:opacity-40">Скачать Excel</button>
      </div>
      <div className="max-h-[420px] overflow-auto rounded-[16px] border border-[#dfe8f2]">
        <table className="w-full min-w-[640px] border-collapse text-left">
          <thead className="sticky top-0 bg-[#f1f5fa]">
            <tr>
              {columns.map((column) => <th key={column} className="px-4 py-3 text-[13px] font-bold text-[#5d6f82]">{column}</th>)}
            </tr>
          </thead>
          <tbody>
            {empty || rows.length === 0 ? (
              <tr><td colSpan={columns.length} className="px-4 py-4 text-[14px] font-medium text-[#5d6f82]">За этот год записей нет.</td></tr>
            ) : rows.map((row, index) => (
              <tr key={index} className="border-t border-[#dfe8f2]">
                {row.map((cell, cellIndex) => <td key={cellIndex} className="px-4 py-3 text-[13px] leading-5 font-medium text-[#16324d]">{cell}</td>)}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

type Fetched<T> = { auth?: true; yearError?: string; load: Load<T> };

async function loadReport<T>(report: string, query: string): Promise<Fetched<T>> {
  try {
    const response = await fetch(`/api/analytics/reports/${report}${query}`, { cache: "no-store" });
    if (response.status === 401) return { auth: true, load: { status: "error", error: "Войдите в систему." } };
    const data = await response.json().catch(() => ({})) as T & { error?: string };
    if (response.status === 400) return { yearError: data.error || "Некорректный год.", load: { status: "error", error: data.error || "Некорректный год." } };
    if (!response.ok) return { load: { status: "error", error: data.error || "Не удалось загрузить отчёт" } };
    return { load: { status: "ok", data } };
  } catch {
    return { load: { status: "error", error: "Не удалось загрузить отчёт" } };
  }
}

async function loadOne<T>(report: string, year: number | "all", setState: (value: Load<T>) => void, setYearError: (value: string) => void) {
  setState({ status: "loading" });
  const result = await loadReport<T>(report, year === "all" ? "" : `?year=${year}`);
  if (result.auth) {
    window.location.assign("/auth");
    return;
  }
  if (result.yearError) setYearError(result.yearError);
  setState(result.load);
}

function toLoad<T>(result: Fetched<T>): Load<T> {
  return result.load;
}

function emptyYear(total: number, rows: number) {
  return total === 0 && rows === 0;
}

function parseUtc(value: string) {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date;
}

function formatDay(value: string) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat("ru-RU", { timeZone: "UTC", day: "2-digit", month: "2-digit", year: "numeric" }).format(date);
}

function formatWhen(value: string) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat("ru-RU", { timeZone: "UTC", day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" }).format(date);
}

function formatRub(value: number) {
  return `${new Intl.NumberFormat("ru-RU").format(value)} руб.`;
}
