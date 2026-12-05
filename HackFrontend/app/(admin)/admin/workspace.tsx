"use client";

import { useState, useTransition } from "react";
import { loadOrganization, save } from "./actions";
import type { Department, Snapshot } from "./model";
import styles from "./workspace.module.css";

type View = "org-new" | "org-edit" | "dep-new" | "dep-edit" | "job-new" | "job-edit";

export function Workspace({ initial }: { initial: Snapshot }) {
  const [data, setData] = useState(initial);
  const [orgId, setOrg] = useState(initial.organizations[0]?.id ?? 0);
  const [view, setView] = useState<View>(orgId ? "org-edit" : "org-new");
  const [id, setId] = useState(0);
  const [message, setMessage] = useState("");
  const [busy, transition] = useTransition();
  const org = data.organizations.find(o => o.id === orgId);
  const department = data.departments.find(d => d.id === id);
  const position = data.positions.find(p => p.id === id);
  function open(next: View, key = 0) { setView(next); setId(key); setMessage(""); }
  function select(key: number) {
    transition(async () => {
      try { setData(await loadOrganization(key)); setOrg(key); open("org-edit"); }
      catch { setMessage("Не удалось загрузить организацию."); }
    });
  }
  function submit(op: string, fields = new FormData(), target = id) {
    if (op.endsWith("-delete") && !window.confirm("Удалить выбранный узел?")) return;
    fields.set("op",op); fields.set("org",String(orgId)); fields.set("id",String(target));
    transition(async () => {
      try {
        const result = await save(fields);
        if (!result.data) { setMessage(result.error ?? "Не удалось сохранить."); return; }
        setData(result.data); setOrg(result.id);
        if (op.endsWith("-new") || op.endsWith("-delete")) open(result.id ? "org-edit" : "org-new");
        setMessage("Сохранено.");
      } catch { setMessage("Не удалось сохранить изменения. Обновите страницу и повторите попытку."); }
    });
  }
  function tree(d: Department) {
    const children = data.departments.filter(item => item.parentDepartmentId === d.id);
    const jobs = data.positions.filter(p => p.departmentId === d.id);
    return <li key={d.id}>
      <button type="button" className={styles.node} aria-pressed={view === "dep-edit" && id === d.id} onClick={() => open("dep-edit",d.id)}>{d.name}</button>
      {jobs.length + children.length > 0 && <ul>{jobs.map(p => {
        const people = data.assignments.filter(a => a.positionId === p.id).sort((a, b) => Number(b.isPrimary) - Number(a.isPrimary));
        return <li key={'p'+p.id} className={styles.jobRow}>
          <button type="button" className={styles.job} aria-pressed={view === "job-edit" && id === p.id} onClick={() => open("job-edit",p.id)}>{p.title}</button>
          {people.length > 0 && <span className={styles.person}>{people.map(a => a.email).join(", ")}</span>}
        </li>;
      })}{children.map(tree)}</ul>}
    </li>;
  }
  const editing = view.endsWith("edit");
  const isOrg = view.startsWith("org");
  const isDep = view.startsWith("dep");
  const record = isOrg ? org : department;
  const title = { "org-new":"Новая организация","org-edit":"Организация","dep-new":"Новое подразделение","dep-edit":"Подразделение","job-new":"Новая должность","job-edit":"Должность" }[view];
  const tone = busy ? "busy" : message === "Сохранено." ? "ok" : message ? "error" : "idle";
  return <fieldset disabled={busy} className={styles.workspace}>
    <section className={styles.card}><h2>Организации</h2>
      <button type="button" className={styles.primary} onClick={() => open("org-new")}>Создать организацию</button>
      <ul className={styles.list}>{data.organizations.map(o => <li key={o.id}><button type="button" aria-pressed={o.id === orgId} onClick={() => select(o.id)}>{o.name}{o.isActive ? null : <span className={styles.badge}>отключена</span>}</button></li>)}</ul>
    </section>
    <section className={styles.card}><h2>Дерево организации</h2>{org ? <>
      <button type="button" className={styles.orgRoot} aria-pressed={view === "org-edit"} onClick={() => open("org-edit")}>{org.name}</button>
      {data.departments.length ? <ul className={styles.tree}>{data.departments.filter(d => d.parentDepartmentId === null).map(tree)}</ul> : <p className={styles.empty}>Подразделений пока нет.</p>}
    </> : <p className={styles.empty}>Создайте организацию.</p>}</section>
    <section className={styles.card}><h2>{title}</h2><div key={[orgId,view,id].join("-")}>
      {isOrg && editing && org && !org.isActive && <p className={styles.hint}>В отключённую структуру нельзя добавлять подразделения.</p>}
      <form onSubmit={e => { e.preventDefault(); submit(view,new FormData(e.currentTarget)); }}>
        <label>Название<input name="name" required maxLength={300} defaultValue={editing ? (isOrg || isDep ? record?.name : position?.title) : ""} /></label>
        {isOrg ? <>
          <label>Описание<textarea name="description" maxLength={1000} defaultValue={editing ? org?.description : ""} /></label>
          {editing && <label className={styles.check}><input type="checkbox" name="active" defaultChecked={!!org?.isActive} /> Активна</label>}
        </> : <>
          {!isDep && <label>Подразделение<select name="department" defaultValue={editing ? position?.departmentId : id}>
            {data.departments.map(d => <option key={d.id} value={d.id}>{d.name}</option>)}</select></label>}
          <label>{isDep ? "Вышестоящее подразделение" : "Вышестоящая должность"}
            <select name="parent" defaultValue={(isDep ? (editing ? department?.parentDepartmentId : id || null) : editing ? position?.parentPositionId : null) ?? ""}>
              <option value="">Нет</option>
              {isDep ? data.departments.filter(d => !editing || d.id !== id).map(d => <option key={d.id} value={d.id}>{d.name}</option>)
                : data.positions.filter(p => !editing || p.id !== id).map(p => <option key={p.id} value={p.id}>{p.title} · {data.departments.find(d => d.id === p.departmentId)?.name}</option>)}
            </select>
          </label>
          <label>Порядок<input name="order" type="number" step="1" required defaultValue={(editing ? (isDep ? department : position)?.sortOrder : 0) ?? 0} /></label>
        </>}
        <button className={styles.primary}>{editing ? "Сохранить" : "Создать"}</button>
      </form>
      {editing && <div className={styles.commands}>
        {(isOrg || isDep) && !!org?.isActive && <button type="button" className={styles.secondary} onClick={() => open("dep-new",isOrg ? 0 : id)}>Добавить подразделение</button>}
        {isDep && <button type="button" className={styles.secondary} onClick={() => open("job-new",id)}>Добавить должность</button>}
        <button type="button" className={styles.danger} onClick={() => submit(view.replace("edit","delete"))}>Удалить</button>
      </div>}
      {view === "job-edit" && <><h3>Назначения</h3>
        <ul className={styles.assign}>{data.assignments.filter(a => a.positionId === id).map(a => <li key={a.id}><span>{a.email} <span className={styles.role}>· {a.isPrimary ? "основное место" : "исполнение обязанностей"}</span></span> <button type="button" className={styles.release} onClick={() => submit("release",new FormData(),a.id)}>Снять</button></li>)}</ul>
        <form onSubmit={e => { e.preventDefault(); submit("assign",new FormData(e.currentTarget)); }}>
          <label>Сотрудник{data.users.length === 0 ? <input type="number" min="1" step="1" name="user" required placeholder="ID зарегистрированного сотрудника" /> : <select required name="user" defaultValue=""><option value="" disabled>Выберите сотрудника</option>
            {data.users.filter(u => !data.assignments.some(a => a.positionId === id && a.userId === u.id)).map(u => <option key={u.id} value={u.id}>{u.email}</option>)}
          </select>}</label>
          <label className={styles.check}><input type="checkbox" name="primary" /> Основное место</label><button className={styles.primary}>Назначить сотрудника</button>
        </form></>}
    </div><p role="status" className={styles.status} data-tone={tone}>{busy ? "Загрузка…" : message}</p></section>
  </fieldset>;
}

