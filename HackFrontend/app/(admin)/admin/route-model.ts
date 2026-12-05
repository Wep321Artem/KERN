import type { Edge, Node } from "@xyflow/react";

export type RoleKind = "lead" | "admin" | "unit" | "assist";
export type EdgeKind = "pass" | "reject" | "return";

export type PaletteRole = { id: string; name: string; kind: RoleKind; note: string };
export type RoleData = {
  roleId: string;
  name: string;
  color: string;
  start: boolean;
  kind: RoleKind;
  note: string;
  phase?: "idle" | "active" | "done";
};
export type EdgeData = { kind: EdgeKind; condition: string; live?: boolean };
export type RoleNode = Node<RoleData, "role">;
export type RoleEdge = Edge<EdgeData, "route">;
export type Snapshot = { nodes: RoleNode[]; edges: RoleEdge[] };
export type Finding = { level: "error" | "warn" | "info"; text: string; nodeId?: string; edgeId?: string };
export type DemoScenario = "success" | "rework";
export type DemoStep = { nodeId: string; text: string };

export const storageKey = "lint-route-graph";

export const initialRoles: PaletteRole[] = [
  { id: "minister", name: "Министр", kind: "lead", note: "Высшее должностное лицо" },
  { id: "secretary", name: "Секретарь", kind: "admin", note: "Регистрация и передача" },
  { id: "department", name: "Начальник отдела", kind: "unit", note: "Руководитель подразделения" },
  { id: "official", name: "Чиновник", kind: "admin", note: "Согласование по компетенции" },
  { id: "specialist", name: "Специалист", kind: "unit", note: "Проверка и обработка документа" },
];

export const kindLabel: Record<RoleKind, string> = {
  lead: "Руководитель",
  admin: "Административная роль",
  unit: "Подразделение",
  assist: "Вспомогательная роль",
};

export const kindRail: Record<RoleKind, string> = {
  lead: "#0b1f33",
  admin: "#7154d8",
  unit: "#0f7a62",
  assist: "#5d6f82",
};

export const kindSurface: Record<RoleKind, { bg: string; border: string }> = {
  lead: { bg: "#e4edf8", border: "#b5c9e4" },
  admin: { bg: "#f1eaff", border: "#d2c2f6" },
  unit: { bg: "#e3f5ee", border: "#b5dfd0" },
  assist: { bg: "#eef2f6", border: "#d0dae4" },
};

export const edgeKindLabel: Record<EdgeKind, string> = {
  pass: "Передача",
  reject: "Замечания",
  return: "На доработку",
};

export function edgeColor(kind: EdgeKind, condition: string) {
  if (kind === "reject" || kind === "return") return "#9b3a3a";
  if (condition.trim()) return "#0f7a62";
  return "#5d6f82";
}

export function promoteStart(nodes: RoleNode[], edges: RoleEdge[]) {
  if (nodes.length === 0 || nodes.some((node) => node.data.start)) return nodes;
  const incoming = new Set(edges.map((edge) => edge.target));
  const startId = (nodes.find((node) => !incoming.has(node.id)) ?? nodes[0]).id;
  return nodes.map((node) => ({ ...node, data: { ...node.data, start: node.id === startId } }));
}

export function reaches(from: string, to: string, edges: RoleEdge[]) {
  const next = new Map<string, string[]>();
  edges.forEach((edge) => next.set(edge.source, [...(next.get(edge.source) ?? []), edge.target]));
  const stack = [from];
  const seen = new Set<string>();
  while (stack.length > 0) {
    const current = stack.pop()!;
    if (current === to) return true;
    if (seen.has(current)) continue;
    seen.add(current);
    (next.get(current) ?? []).forEach((item) => stack.push(item));
  }
  return false;
}

export function documentPaths(nodes: RoleNode[], edges: RoleEdge[]) {
  const name = new Map(nodes.map((node) => [node.id, node.data.name]));
  const next = new Map<string, string[]>();
  const incoming = new Set<string>();
  edges.forEach((edge) => {
    if ((edge.data?.kind ?? "pass") !== "pass") return;
    next.set(edge.source, [...(next.get(edge.source) ?? []), edge.target]);
    incoming.add(edge.target);
  });
  const lines: string[] = [];
  const walk = (id: string, path: string[], seen: Set<string>) => {
    if (seen.has(id)) return;
    const here = [...path, name.get(id) ?? ""];
    const children = next.get(id) ?? [];
    if (children.length === 0) {
      if (here.length > 1) lines.push(here.join(" → "));
      return;
    }
    const nextSeen = new Set(seen);
    nextSeen.add(id);
    children.forEach((child) => walk(child, here, nextSeen));
  };
  nodes.filter((node) => node.data.start || !incoming.has(node.id)).forEach((node) => walk(node.id, [], new Set()));
  return lines;
}

function passEdges(edges: RoleEdge[]) {
  return edges.filter((edge) => (edge.data?.kind ?? "pass") === "pass");
}

function hasCycle(edges: RoleEdge[]) {
  const next = new Map<string, string[]>();
  edges.forEach((edge) => next.set(edge.source, [...(next.get(edge.source) ?? []), edge.target]));
  const state = new Map<string, 0 | 1 | 2>();
  const visit = (id: string): boolean => {
    const mark = state.get(id) ?? 0;
    if (mark === 1) return true;
    if (mark === 2) return false;
    state.set(id, 1);
    if ((next.get(id) ?? []).some(visit)) return true;
    state.set(id, 2);
    return false;
  };
  return [...next.keys()].some((id) => visit(id));
}

export function inspectGraph(nodes: RoleNode[], edges: RoleEdge[]): Finding[] {
  if (nodes.length === 0) return [{ level: "info", text: "Схема пуста. Перетащите роль на холст." }];
  const findings: Finding[] = [];
  const starts = nodes.filter((node) => node.data.start);
  if (starts.length === 0) findings.push({ level: "error", text: "Нет начальной роли." });
  if (starts.length > 1) findings.push({ level: "warn", text: "Несколько начальных ролей. Оставьте одну." });
  const seen = new Set<string>();
  const stack = starts.map((node) => node.id);
  while (stack.length > 0) {
    const current = stack.pop()!;
    if (seen.has(current)) continue;
    seen.add(current);
    edges.filter((edge) => edge.source === current).forEach((edge) => stack.push(edge.target));
  }
  nodes.forEach((node) => {
    const incoming = edges.filter((edge) => edge.target === node.id);
    const outgoing = edges.filter((edge) => edge.source === node.id);
    if (nodes.length > 1 && incoming.length + outgoing.length === 0) {
      findings.push({ level: "warn", text: `«${node.data.name}» не связана со схемой.`, nodeId: node.id });
    } else if (starts.length > 0 && !seen.has(node.id)) {
      findings.push({ level: "warn", text: `«${node.data.name}» недостижима от начала.`, nodeId: node.id });
    }
    const openPass = outgoing.filter((edge) => (edge.data?.kind ?? "pass") === "pass" && !(edge.data?.condition ?? "").trim());
    if (openPass.length > 1) {
      findings.push({ level: "warn", text: `У «${node.data.name}» несколько передач без условия. Неясно, кому отдать документ.`, nodeId: node.id });
    }
  });
  edges.forEach((edge) => {
    const kind = edge.data?.kind ?? "pass";
    if ((kind === "reject" || kind === "return") && !(edge.data?.condition ?? "").trim()) {
      findings.push({ level: "warn", text: "Условный переход без подписи.", edgeId: edge.id });
    }
  });
  if (hasCycle(passEdges(edges))) {
    findings.push({ level: "error", text: "Обычные передачи образуют цикл. Возврат отметьте как доработку." });
  }
  if (edges.some((edge) => edge.data?.kind === "return" || edge.data?.kind === "reject")) {
    findings.push({ level: "info", text: "Есть ветка замечаний или возврат. Такой цикл допустим." });
  }
  if (findings.length === 0) findings.push({ level: "info", text: "Начало есть, роли достижимы, спорных передач нет." });
  return findings;
}

export function layoutNodes(nodes: RoleNode[], edges: RoleEdge[]) {
  const forward = passEdges(edges);
  const rank = new Map<string, number>();
  nodes.forEach((node) => {
    if (node.data.start || !forward.some((edge) => edge.target === node.id)) rank.set(node.id, 0);
  });
  for (let pass = 0; pass < nodes.length; pass += 1) {
    forward.forEach((edge) => {
      const source = rank.get(edge.source);
      if (source == null) return;
      rank.set(edge.target, Math.max(rank.get(edge.target) ?? 0, source + 1));
    });
  }
  nodes.forEach((node) => {
    if (!rank.has(node.id)) rank.set(node.id, 0);
  });
  const columns = new Map<number, string[]>();
  nodes.forEach((node) => {
    const row = rank.get(node.id) ?? 0;
    columns.set(row, [...(columns.get(row) ?? []), node.id]);
  });
  return nodes.map((node) => {
    const row = rank.get(node.id) ?? 0;
    const column = columns.get(row) ?? [node.id];
    const index = Math.max(0, column.indexOf(node.id));
    const span = Math.max(column.length - 1, 0) * 240;
    return { ...node, position: { x: index * 240 - span / 2, y: row * 168 } };
  });
}

export function buildTrail(nodes: RoleNode[], edges: RoleEdge[], scenario: DemoScenario): DemoStep[] {
  const start = nodes.find((node) => node.data.start) ?? nodes.find((node) => !edges.some((edge) => edge.target === node.id));
  if (!start) return [];
  const trail: DemoStep[] = [{ nodeId: start.id, text: "документ получен" }];
  let current = start.id;
  const seen = new Set<string>([current]);
  for (let step = 0; step < 8; step += 1) {
    const outgoing = edges.filter((edge) => edge.source === current);
    if (outgoing.length === 0) {
      trail.push({ nodeId: current, text: "маршрут завершён" });
      break;
    }
    const pass = outgoing.find((edge) => (edge.data?.kind ?? "pass") === "pass");
    const back = outgoing.find((edge) => edge.data?.kind === "reject" || edge.data?.kind === "return");
    const edge = (scenario === "rework" ? back : pass) ?? pass ?? outgoing[0];
    if (!edge || seen.has(`${current}>${edge.target}`)) break;
    seen.add(`${current}>${edge.target}`);
    const kind = edge.data?.kind ?? "pass";
    trail.push({ nodeId: current, text: kind === "pass" ? "проверка пройдена" : kind === "reject" ? "проверка не пройдена" : "возврат на доработку" });
    trail.push({ nodeId: edge.target, text: kind === "pass" ? "документ получен" : "документ возвращён" });
    if (kind !== "pass") break;
    current = edge.target;
  }
  return trail;
}

export function sampleGraph(roles: PaletteRole[]): Snapshot {
  const pick = (id: string, index: number) => roles.find((role) => role.id === id) ?? roles[index];
  const minister = pick("minister", 0);
  const department = pick("department", 2);
  const specialist = pick("specialist", 4);
  const secretary = pick("secretary", 1);
  if (!minister || !department || !specialist || !secretary) return { nodes: [], edges: [] };
  const node = (role: PaletteRole, x: number, y: number, start = false): RoleNode => ({
    id: `role-${role.id}`,
    type: "role",
    position: { x, y },
    data: { roleId: role.id, name: role.name, color: kindRail[role.kind], start, kind: role.kind, note: role.id === "secretary" ? "Ответственный исполнитель" : role.note },
  });
  return {
    nodes: [node(minister, 0, 0, true), node(department, 0, 190), node(specialist, -180, 390), node(secretary, 180, 390)],
    edges: [
      { id: "edge-sample-pass-1", source: `role-${minister.id}`, target: `role-${department.id}`, type: "route", data: { kind: "pass", condition: "Проверка пройдена" } },
      { id: "edge-sample-pass-2", source: `role-${department.id}`, target: `role-${specialist.id}`, type: "route", data: { kind: "pass", condition: "Согласовано" } },
      { id: "edge-sample-return", source: `role-${department.id}`, target: `role-${secretary.id}`, type: "route", data: { kind: "return", condition: "На доработку" } },
    ],
  };
}

export type RoutePayload = {
  roles: PaletteRole[];
  nodes: { id: string; type: "role"; position: { x: number; y: number }; data: Omit<RoleData, "color" | "phase"> }[];
  edges: { id: string; source: string; target: string; type: "route"; data: { kind: EdgeKind; condition: string } }[];
};

export function routePayload(roles: PaletteRole[], nodes: RoleNode[], edges: RoleEdge[]): RoutePayload {
  return {
    roles: roles.map((role) => ({ id: role.id, name: role.name, kind: role.kind, note: role.note })),
    nodes: nodes.map((node) => ({
      id: node.id,
      type: "role",
      position: { x: node.position.x, y: node.position.y },
      data: {
        roleId: node.data.roleId,
        name: node.data.name,
        start: node.data.start,
        kind: node.data.kind,
        note: node.data.note,
      },
    })),
    edges: edges.map((edge) => ({
      id: edge.id,
      source: edge.source,
      target: edge.target,
      type: "route",
      data: { kind: edge.data?.kind ?? "pass", condition: edge.data?.condition ?? "" },
    })),
  };
}

export function restoreGraph(data: { roles?: PaletteRole[]; nodes?: RoleNode[]; edges?: RoleEdge[] }): { roles: PaletteRole[]; nodes: RoleNode[]; edges: RoleEdge[] } | null {
  if (!Array.isArray(data.roles) || !Array.isArray(data.nodes) || !Array.isArray(data.edges)) return null;
  const roles = data.roles.filter((role) => role && typeof role.name === "string" && typeof role.id === "string");
  const nodes = data.nodes.map((node) => ({
    ...node,
    type: "role" as const,
    selected: false,
    data: {
      roleId: node.data?.roleId ?? node.id,
      name: node.data?.name ?? "Роль",
      color: kindRail[node.data?.kind] ?? node.data?.color ?? kindRail.unit,
      start: Boolean(node.data?.start),
      kind: node.data?.kind ?? "unit",
      note: node.data?.note ?? "",
    },
  }));
  const edges = data.edges.map((edge) => ({
    ...edge,
    type: "route" as const,
    selected: false,
    data: { kind: edge.data?.kind ?? "pass", condition: edge.data?.condition ?? "" },
  }));
  return { roles, nodes, edges };
}

export function clearStoredGraph() {
  if (typeof window === "undefined") return;
  localStorage.removeItem(storageKey);
}

export function readGraph(): { roles: PaletteRole[]; nodes: RoleNode[]; edges: RoleEdge[] } | null {
  if (typeof window === "undefined") return null;
  try {
    const raw = localStorage.getItem(storageKey);
    if (!raw) return null;
    return restoreGraph(JSON.parse(raw) as { roles?: PaletteRole[]; nodes?: RoleNode[]; edges?: RoleEdge[] });
  } catch {
    return null;
  }
}

export function writeGraph(roles: PaletteRole[], nodes: RoleNode[], edges: RoleEdge[]) {
  const cleanNodes = nodes.map((node) => ({ ...node, selected: false, data: { ...node.data, phase: undefined } }));
  const cleanEdges = edges.map((edge) => ({ ...edge, selected: false, data: { kind: edge.data?.kind ?? "pass", condition: edge.data?.condition ?? "" } }));
  localStorage.setItem(storageKey, JSON.stringify({ roles, nodes: cleanNodes, edges: cleanEdges }));
}
