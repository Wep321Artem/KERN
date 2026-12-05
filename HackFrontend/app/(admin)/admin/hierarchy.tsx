"use client";

import { useCallback, useEffect, useMemo, useRef, useState, type DragEvent, type ReactNode } from "react";
import {
  Background,
  MarkerType,
  MiniMap,
  Panel,
  ReactFlow,
  ReactFlowProvider,
  useReactFlow,
  type Connection,
} from "@xyflow/react";
import "@xyflow/react/dist/style.css";
import { HomeLink } from "../../home-link";
import { loadRoute, saveRoute } from "./route-api";
import { edgeTypes, nodeTypes } from "./route-flow";
import {
  buildTrail,
  documentPaths,
  edgeColor,
  edgeKindLabel,
  initialRoles,
  inspectGraph,
  kindLabel,
  kindRail,
  kindSurface,
  layoutNodes,
  promoteStart,
  reaches,
  clearStoredGraph,
  readGraph,
  restoreGraph,
  routePayload,
  sampleGraph,
  type EdgeData,
  type EdgeKind,
  type Finding,
  type PaletteRole,
  type RoleEdge,
  type RoleKind,
  type RoleNode,
  type Snapshot,
} from "./route-model";

export function Hierarchy() {
  return (
    <ReactFlowProvider>
      <Board />
    </ReactFlowProvider>
  );
}

function Board() {
  const { screenToFlowPosition, fitView, zoomIn, zoomOut, setCenter } = useReactFlow();
  const [roles, setRoles] = useState<PaletteRole[]>(initialRoles);
  const [nodes, setNodes] = useState<RoleNode[]>([]);
  const [edges, setEdges] = useState<RoleEdge[]>([]);
  const [adding, setAdding] = useState(false);
  const [draft, setDraft] = useState("");
  const [draftKind, setDraftKind] = useState<RoleKind>("unit");
  const [saved, setSaved] = useState(false);
  const [saveError, setSaveError] = useState("");
  const [report, setReport] = useState<Finding[] | null>(null);
  const [query, setQuery] = useState("");
  const [demoOn, setDemoOn] = useState(false);
  const [playing, setPlaying] = useState(false);
  const [step, setStep] = useState(0);
  const [, setTick] = useState(0);
  const past = useRef<Snapshot[]>([]);
  const future = useRef<Snapshot[]>([]);
  const present = useRef<Snapshot>({ nodes, edges });
  const loaded = useRef(false);
  const framed = useRef(false);
  present.current = { nodes, edges };

  const commit = useCallback((next: Snapshot) => {
    past.current.push(present.current);
    if (past.current.length > 40) past.current.shift();
    future.current = [];
    setNodes(next.nodes);
    setEdges(next.edges);
    setSaved(false);
    setTick((value) => value + 1);
  }, []);

  useEffect(() => {
    let cancel = false;
    async function open() {
      const result = await loadRoute();
      if (cancel) return;
      loaded.current = true;
      if ("graph" in result) {
        applyGraph(result.graph);
        setSaved(true);
        clearStoredGraph();
        return;
      }
      if ("empty" in result) {
        const stored = readGraph();
        const starts = stored?.nodes.filter((node) => node.data.start).length ?? 0;
        if (stored && stored.nodes.length > 0 && starts === 1) {
          const migrated = await saveRoute(routePayload(stored.roles, stored.nodes, stored.edges));
          if (cancel) return;
          if ("ok" in migrated) {
            applyGraph(stored);
            setSaved(true);
            clearStoredGraph();
            return;
          }
        }
        return;
      }
      setSaveError(result.error);
    }
    void open();
    return () => { cancel = true; };
  }, []);

  function applyGraph(graph: NonNullable<ReturnType<typeof restoreGraph>>) {
    setRoles(graph.roles.length > 0 ? graph.roles : initialRoles);
    setNodes(graph.nodes);
    setEdges(graph.edges);
  }

  const undo = useCallback(() => {
    const previous = past.current.pop();
    if (!previous) return;
    future.current.push(present.current);
    setNodes(previous.nodes);
    setEdges(previous.edges);
    setSaved(false);
    setTick((value) => value + 1);
  }, []);

  const redo = useCallback(() => {
    const next = future.current.pop();
    if (!next) return;
    past.current.push(present.current);
    setNodes(next.nodes);
    setEdges(next.edges);
    setSaved(false);
    setTick((value) => value + 1);
  }, []);

  const graphKey = `${nodes.map((node) => `${node.id}:${node.data.start}`).join("|")}#${edges.map((edge) => `${edge.id}:${edge.source}:${edge.target}:${edge.data?.kind}`).join("|")}`;
  const trail = useMemo(() => buildTrail(nodes, edges, "success"), [graphKey]);
  useEffect(() => {
    setStep(0);
    setPlaying(false);
    setDemoOn(false);
  }, [graphKey]);

  useEffect(() => {
    if (framed.current || nodes.length === 0) return;
    const reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const frame = requestAnimationFrame(() => {
      framed.current = true;
      fitView({ padding: 0.55, maxZoom: 0.72, duration: reduce ? 0 : 220 });
    });
    return () => cancelAnimationFrame(frame);
  }, [nodes.length, fitView]);

  useEffect(() => {
    if (!playing) return;
    if (step >= trail.length - 1) {
      setPlaying(false);
      return;
    }
    const reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const current = trail[step];
    const previous = step > 0 ? trail[step - 1] : undefined;
    const moving = Boolean(previous && current && previous.nodeId !== current.nodeId);
    const delay = reduce ? 350 : moving ? 1500 : 450;
    const timer = window.setTimeout(() => setStep((value) => value + 1), delay);
    return () => window.clearTimeout(timer);
  }, [playing, step, trail]);

  const used = useMemo(() => new Set(nodes.map((node) => node.data.roleId)), [nodes]);
  const onNodesChange = useCallback((changes: { applyTo: (items: RoleNode[]) => RoleNode[] }) => {
    setNodes((current) => changes.applyTo(current));
  }, []);
  const onEdgesChange = useCallback((changes: { applyTo: (items: RoleEdge[]) => RoleEdge[] }) => {
    setEdges((current) => changes.applyTo(current));
  }, []);

  const dragStart = useRef<Snapshot | null>(null);
  const isValidConnection = useCallback((connection: Connection | RoleEdge) => {
    const source = connection.source;
    const target = connection.target;
    if (!source || !target || source === target) return false;
    return !present.current.edges.some((edge) => edge.source === source && edge.target === target);
  }, []);

  const onConnect = useCallback((connection: Connection) => {
    if (!connection.source || !connection.target || !isValidConnection(connection)) return;
    const cycle = reaches(connection.target, connection.source, present.current.edges);
    const kind: EdgeKind = cycle ? "return" : "pass";
    const edge: RoleEdge = {
      id: `edge-${connection.source}-${connection.target}-${crypto.randomUUID().slice(0, 4)}`,
      source: connection.source,
      target: connection.target,
      type: "route",
      data: { kind, condition: cycle ? "На доработку" : "" },
    };
    commit({ nodes: present.current.nodes, edges: [...present.current.edges, edge] });
  }, [commit, isValidConnection]);

  const onDrop = useCallback((event: DragEvent) => {
    event.preventDefault();
    const raw = event.dataTransfer.getData("application/gosdok-role");
    if (!raw) return;
    const role = JSON.parse(raw) as PaletteRole;
    if (present.current.nodes.some((node) => node.data.roleId === role.id)) return;
    const position = screenToFlowPosition({ x: event.clientX, y: event.clientY });
    const node: RoleNode = {
      id: `role-${role.id}`,
      type: "role",
      position,
      data: { roleId: role.id, name: role.name, color: kindRail[role.kind], start: present.current.nodes.length === 0, kind: role.kind, note: role.note },
    };
    commit({ nodes: [...present.current.nodes, node], edges: present.current.edges });
  }, [commit, screenToFlowPosition]);

  const removeIds = useCallback((nodeIds: string[], edgeIds: string[]) => {
    if (nodeIds.length + edgeIds.length === 0) return;
    const dropNodes = new Set(nodeIds);
    const nextEdges = present.current.edges.filter((edge) => !edgeIds.includes(edge.id) && !dropNodes.has(edge.source) && !dropNodes.has(edge.target));
    const nextNodes = promoteStart(present.current.nodes.filter((node) => !dropNodes.has(node.id)), nextEdges);
    commit({ nodes: nextNodes, edges: nextEdges });
  }, [commit]);

  const removeSelected = useCallback(() => {
    const nodeIds = present.current.nodes.filter((node) => node.selected).map((node) => node.id);
    const edgeIds = present.current.edges.filter((edge) => edge.selected).map((edge) => edge.id);
    removeIds(nodeIds, edgeIds);
  }, [removeIds]);

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      const meta = event.metaKey || event.ctrlKey;
      if (meta && event.key.toLowerCase() === "z") {
        event.preventDefault();
        if (event.shiftKey) redo();
        else undo();
        return;
      }
      if (event.key !== "Delete" && event.key !== "Backspace") return;
      const target = event.target as HTMLElement;
      if (target.tagName === "INPUT" || target.tagName === "TEXTAREA" || target.isContentEditable) return;
      event.preventDefault();
      removeSelected();
    }
    document.addEventListener("keydown", onKey);
    return () => document.removeEventListener("keydown", onKey);
  }, [redo, removeSelected, undo]);

  const selectedNode = nodes.find((node) => node.selected);
  const selectedEdge = edges.find((edge) => edge.selected);
  const activeStep = demoOn ? trail[Math.min(step, Math.max(trail.length - 1, 0))] : undefined;
  const previousStep = demoOn && step > 0 ? trail[step - 1] : undefined;
  const liveEdgeId = activeStep && previousStep && activeStep.nodeId !== previousStep.nodeId
    ? edges.find((edge) => edge.source === previousStep.nodeId && edge.target === activeStep.nodeId)?.id
    : undefined;
  const visited = new Set(demoOn ? trail.slice(0, step + 1).map((item) => item.nodeId) : []);
  const viewNodes = nodes.map((node) => ({
    ...node,
    data: {
      ...node.data,
      phase: !demoOn ? "idle" as const : node.id === activeStep?.nodeId ? "active" as const : visited.has(node.id) ? "done" as const : "idle" as const,
    },
  }));
  const viewEdges = edges.map((edge) => {
    const kind = edge.data?.kind ?? "pass";
    const condition = edge.data?.condition ?? "";
    const color = edgeColor(kind, condition);
    return {
      ...edge,
      data: { kind, condition, live: edge.id === liveEdgeId },
      markerEnd: { type: MarkerType.ArrowClosed, width: 16, height: 16, color },
    };
  });

  const matches = query.trim() ? nodes.filter((node) => node.data.name.toLowerCase().includes(query.trim().toLowerCase())) : [];
  const paths = useMemo(() => documentPaths(nodes, edges), [nodes, edges]);
  const roleName = draft.trim();
  const duplicate = roleName.length > 0 && roles.some((role) => role.name.toLowerCase() === roleName.toLowerCase());
  const roleIssue = !roleName ? "Введите название." : roleName.length > 40 ? "Название должно быть не длиннее 40 символов." : duplicate ? "Такая роль уже есть." : "";

  function patchNode(id: string, patch: Partial<RoleNode["data"]>) {
    commit({
      nodes: present.current.nodes.map((node) => node.id === id ? { ...node, data: { ...node.data, ...patch, color: patch.kind ? kindRail[patch.kind] : node.data.color } } : node),
      edges: present.current.edges,
    });
  }
  function patchEdge(id: string, patch: Partial<EdgeData>) {
    commit({
      nodes: present.current.nodes,
      edges: present.current.edges.map((edge) => edge.id === id ? { ...edge, data: { kind: edge.data?.kind ?? "pass", condition: edge.data?.condition ?? "", ...patch } } : edge),
    });
  }
  function selectNode(id: string) {
    setNodes((current) => current.map((node) => ({ ...node, selected: node.id === id })));
    setEdges((current) => current.map((edge) => ({ ...edge, selected: false })));
    const node = nodes.find((item) => item.id === id);
    if (node) setCenter(node.position.x, node.position.y, { zoom: 1.05, duration: 280 });
  }
  function selectEdge(id: string) {
    setEdges((current) => current.map((edge) => ({ ...edge, selected: edge.id === id })));
    setNodes((current) => current.map((node) => ({ ...node, selected: false })));
  }
  async function save() {
    setSaveError("");
    const result = await saveRoute(routePayload(roles, nodes, edges));
    if ("error" in result) {
      setSaveError(result.error);
      setSaved(false);
      return;
    }
    clearStoredGraph();
    setSaved(true);
  }
  function addRole() {
    if (roleIssue) return;
    setRoles((current) => [...current, { id: crypto.randomUUID(), name: roleName, kind: draftKind, note: "" }]);
    setAdding(false);
    setDraft("");
    setSaved(false);
  }

  return (
    <div className="flex min-h-0 flex-1 flex-col gap-3">
      <div className="flex flex-wrap items-start gap-3">
        <HomeLink />
        <div className="min-w-0 flex-1">
          <h1 className="text-[22px] leading-7 font-extrabold tracking-[-0.4px]">Иерархия документооборота</h1>
          <p className="mt-0.5 text-[13px] leading-5 font-medium text-[#4f647a]">Определите структуру учреждения и правила передачи документов между ответственными лицами.</p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <span className={`rounded-full px-2.5 py-1 text-[12px] leading-4 font-bold ${saved ? "bg-[#e7f4ef] text-[#0f7a62]" : "bg-[#f8f1dc] text-[#8a5a12]"}`}>{saved ? "Сохранено" : "Не сохранено"}</span>
          <button type="button" onClick={() => void save()} className="h-9 rounded-[12px] border border-[#dfe8f2] bg-white px-3 text-[13px] leading-5 font-semibold text-[#16324d] transition duration-200 hover:bg-[#f1f5fa]">Сохранить</button>
          {saveError ? <p className="w-full text-[12px] leading-4 font-medium text-[#9b2c2c] min-[720px]:w-auto">{saveError}</p> : null}
          <button type="button" onClick={() => setReport(inspectGraph(nodes, edges))} className="h-9 rounded-[12px] bg-[var(--brand-soft)] px-3 text-[13px] leading-5 font-bold text-[var(--brand)] transition duration-200 hover:bg-[var(--brand-soft-strong)]">Проверить схему</button>
        </div>
      </div>
      <div className="flex min-h-[640px] flex-1 overflow-hidden rounded-[22px] border border-[#dfe8f2] bg-white shadow-[0_3px_10px_rgba(16,41,68,0.05)]">
        <aside className="hidden w-[232px] shrink-0 flex-col gap-3 border-r border-[#dfe8f2] p-3 min-[900px]:flex">
          <div className="flex items-center justify-between gap-2">
            <h2 className="text-[15px] leading-5 font-extrabold">Роли</h2>
            <button type="button" aria-label="Добавить роль" onClick={() => setAdding(true)} className="flex size-8 items-center justify-center rounded-[10px] text-[var(--brand)] transition duration-200 hover:bg-[var(--brand-soft)]"><PlusIcon /></button>
          </div>
          <ul className="flex min-h-0 flex-1 flex-col gap-1.5 overflow-y-auto">
            {roles.filter((role) => !used.has(role.id)).map((role) => (
              <li key={role.id}>
                <div draggable onDragStart={(event) => { event.dataTransfer.setData("application/gosdok-role", JSON.stringify(role)); event.dataTransfer.effectAllowed = "move"; }} className="flex cursor-grab items-center gap-2 rounded-[12px] border px-2 py-2 active:cursor-grabbing" style={{ background: kindSurface[role.kind].bg, borderColor: kindSurface[role.kind].border }}>
                  <span className="h-8 w-[4px] shrink-0 rounded-full" style={{ background: kindRail[role.kind] }} />
                  <span className="min-w-0">
                    <span className="block truncate text-[13px] leading-4 font-bold">{role.name}</span>
                    <span className="block truncate text-[11px] leading-4 font-medium text-[#5d6f82]">{kindLabel[role.kind]}</span>
                  </span>
                </div>
              </li>
            ))}
          </ul>
          {used.size === roles.length ? <p className="text-[12px] leading-4 font-medium text-[#5d6f82]">Все роли уже на холсте.</p> : null}
        </aside>
        <div className="flex min-w-0 flex-1 flex-col">
          <div className="flex flex-wrap items-center gap-1 border-b border-[#dfe8f2] px-2 py-1.5">
            <ToolButton label="Отменить" disabled={past.current.length === 0} onClick={undo}><UndoIcon /></ToolButton>
            <ToolButton label="Повторить" disabled={future.current.length === 0} onClick={redo}><RedoIcon /></ToolButton>
            <ToolButton label="Уменьшить" disabled={false} onClick={() => zoomOut({ duration: 180 })}><span className="text-[16px] leading-none">−</span></ToolButton>
            <ToolButton label="Увеличить" disabled={false} onClick={() => zoomIn({ duration: 180 })}><span className="text-[16px] leading-none">+</span></ToolButton>
            <ToolButton label="Показать всё" disabled={nodes.length === 0} onClick={() => fitView({ padding: 0.2, duration: 250 })}><FitIcon /></ToolButton>
            <ToolButton label="Выровнять схему" disabled={nodes.length === 0} onClick={() => commit({ nodes: layoutNodes(nodes, edges), edges })}><AlignIcon /></ToolButton>
            <span className="mx-1 hidden h-6 w-px bg-[#dfe8f2] min-[720px]:block" />
            <ToolButton label="Убрать выбранное" disabled={!selectedNode && !selectedEdge} onClick={removeSelected}><TrashIcon /></ToolButton>
            <div className="relative min-w-[140px] flex-1">
              <input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Найти должность" className="h-8 w-full rounded-[10px] border border-[#dfe8f2] bg-[#f8fbff] px-2.5 text-[13px] font-medium outline-none focus:border-[var(--brand)]" />
              {query.trim() && matches.length > 0 ? (
                <ul className="absolute top-9 z-20 w-full overflow-hidden rounded-[12px] border border-[#dfe8f2] bg-white shadow-[0_8px_20px_rgba(16,41,68,0.08)]">
                  {matches.slice(0, 6).map((node) => (
                    <li key={node.id}><button type="button" onClick={() => { selectNode(node.id); setQuery(""); }} className="block w-full px-3 py-2 text-left text-[13px] font-semibold hover:bg-[var(--brand-soft)]">{node.data.name}</button></li>
                  ))}
                </ul>
              ) : null}
            </div>
            <button type="button" onClick={() => commit(sampleGraph(roles))} className="h-8 rounded-[10px] px-2.5 text-[12px] leading-4 font-bold text-[#16324d] hover:bg-[#f1f5fa]">Пример</button>
            <button type="button" aria-pressed={demoOn} onClick={() => { if (demoOn) { setDemoOn(false); setPlaying(false); setStep(0); return; } setStep(0); setDemoOn(true); setPlaying(true); }} className={`h-8 rounded-[10px] px-2.5 text-[12px] leading-4 font-bold ${demoOn ? "bg-[var(--brand)] text-white" : "text-[var(--brand)] hover:bg-[var(--brand-soft)]"}`}>Запуск</button>
          </div>
          <div className="relative min-h-[480px] flex-1 bg-[#f7f9fc]">
            <ReactFlow
              className="h-full w-full"
              nodes={viewNodes}
              edges={viewEdges}
              onNodesChange={onNodesChange}
              onEdgesChange={onEdgesChange}
              onConnect={onConnect}
              isValidConnection={isValidConnection}
              onDragOver={(event) => { event.preventDefault(); event.dataTransfer.dropEffect = "move"; }}
              onDrop={onDrop}
              onNodeDragStart={() => { dragStart.current = present.current; }}
              onNodeDragStop={() => {
                if (!dragStart.current) return;
                past.current.push(dragStart.current);
                future.current = [];
                dragStart.current = null;
                setSaved(false);
                setTick((value) => value + 1);
              }}
              nodeTypes={nodeTypes}
              edgeTypes={edgeTypes}
              nodeOrigin={[0.5, 0.5]}
              fitView
              fitViewOptions={{ padding: 0.55, maxZoom: 0.72 }}
              deleteKeyCode={null}
              selectionOnDrag={false}
              panOnScroll
              multiSelectionKeyCode="Shift"
            >
              <Background gap={22} size={1.2} color="#d5e1ee" />
              <MiniMap position="top-left" pannable zoomable maskColor="rgba(247,249,252,0.72)" nodeStrokeWidth={2} style={{ width: 132, height: 88 }} className="!m-3 !overflow-hidden !rounded-[12px] !border !border-[#dfe8f2] !bg-white !shadow-none" />
              {nodes.length === 0 ? <Panel position="top-center"><p className="mt-16 rounded-[16px] border border-[#dfe8f2] bg-white px-5 py-4 text-center text-[14px] leading-[21px] font-medium text-[#4f647a]">Перетащите роль слева на холст</p></Panel> : null}
            </ReactFlow>
            {report ? (
              <div className="absolute top-3 right-3 z-20 w-[min(320px,calc(100%-24px))] rounded-[16px] border border-[#dfe8f2] bg-white p-3 shadow-[0_10px_28px_rgba(16,41,68,0.1)]">
                <div className="mb-2 flex items-center justify-between">
                  <p className="text-[14px] leading-5 font-extrabold">Проверка схемы</p>
                  <button type="button" onClick={() => setReport(null)} className="text-[12px] font-semibold text-[#5d6f82]">Закрыть</button>
                </div>
                <ul className="flex max-h-64 flex-col gap-1 overflow-y-auto">
                  {report.map((item, index) => (
                    <li key={`${item.text}-${index}`}>
                      <button type="button" onClick={() => { if (item.nodeId) selectNode(item.nodeId); if (item.edgeId) selectEdge(item.edgeId); }} className="flex w-full gap-2 rounded-[10px] px-2 py-1.5 text-left hover:bg-[#f4f7fb]">
                        <span className={`mt-1 size-1.5 shrink-0 rounded-full ${item.level === "error" ? "bg-[#9b3a3a]" : item.level === "warn" ? "bg-[#b86e00]" : "bg-[#0f7a62]"}`} />
                        <span className="text-[12px] leading-4 font-medium text-[#16324d]">{item.level === "error" ? "Ошибка. " : item.level === "warn" ? "Предупреждение. " : ""}{item.text}</span>
                      </button>
                    </li>
                  ))}
                </ul>
              </div>
            ) : null}
          </div>
          <p className="border-t border-[#dfe8f2] px-4 py-2.5 text-[12px] leading-4 font-semibold text-[#4f647a]">{nodes.length} ролей · {edges.length} связей{paths[0] ? ` · ${paths[0]}` : nodes.length > 0 ? " · соедините роли от нижней точки к верхней" : ""}</p>
        </div>
        <aside className={`motion-reduce:transition-none hidden shrink-0 overflow-hidden border-l border-[#dfe8f2] bg-[#f5f8fc] transition-[width] duration-200 min-[1100px]:block ${selectedNode || selectedEdge ? "w-[300px]" : "w-0 border-l-0"}`}>
          <div className="flex h-full w-[300px] flex-col gap-3 overflow-y-auto p-3.5">
            {selectedNode ? <NodeInspector node={selectedNode} nodes={nodes} edges={edges} onChange={(patch) => patchNode(selectedNode.id, patch)} onDelete={() => { if (window.confirm(`Удалить «${selectedNode.data.name}»?`)) removeIds([selectedNode.id], []); }} /> : null}
            {selectedEdge ? <EdgeInspector edge={selectedEdge} nodes={nodes} onChange={(patch) => patchEdge(selectedEdge.id, patch)} onDelete={() => { if (window.confirm("Удалить эту связь?")) removeIds([], [selectedEdge.id]); }} /> : null}
          </div>
        </aside>
      </div>
      {adding ? <RoleDialog draft={draft} kind={draftKind} issue={roleIssue} onDraft={setDraft} onKind={setDraftKind} onClose={() => { setAdding(false); setDraft(""); }} onCreate={addRole} /> : null}
    </div>
  );
}

function NodeInspector({ node, nodes, edges, onChange, onDelete }: { node: RoleNode; nodes: RoleNode[]; edges: RoleEdge[]; onChange: (patch: Partial<RoleNode["data"]>) => void; onDelete: () => void }) {
  const nameOf = (id: string) => nodes.find((item) => item.id === id)?.data.name ?? "Роль";
  const incoming = edges.filter((edge) => edge.target === node.id);
  const outgoing = edges.filter((edge) => edge.source === node.id);
  const tone = (edge: RoleEdge) => edgeColor(edge.data?.kind ?? "pass", edge.data?.condition ?? "");
  return (
    <div className="flex h-full flex-col gap-3">
      <div className="rounded-[16px] px-3.5 py-3 text-white shadow-[0_6px_16px_rgba(16,41,68,0.08)]" style={{ background: node.data.color }}>
        <p className="text-[12px] leading-4 font-semibold text-white/75">{kindLabel[node.data.kind]}</p>
        <p className="mt-0.5 text-[18px] leading-6 font-extrabold tracking-[-0.3px]">{node.data.name || "Роль"}</p>
      </div>
      <div className="flex flex-col gap-3 rounded-[16px] border border-[#dfe8f2] bg-white p-3">
        <Field label="Название"><input value={node.data.name} maxLength={40} onChange={(event) => onChange({ name: event.target.value })} className={fieldClass} /></Field>
        <Field label="Тип">
          <select value={node.data.kind} onChange={(event) => onChange({ kind: event.target.value as RoleKind })} className={fieldClass}>
            {(Object.keys(kindLabel) as RoleKind[]).map((kind) => <option key={kind} value={kind}>{kindLabel[kind]}</option>)}
          </select>
        </Field>
        <Field label="Описание"><textarea value={node.data.note} maxLength={120} onChange={(event) => onChange({ note: event.target.value })} className={`${fieldClass} h-20 py-2`} /></Field>
        <label className="flex items-center gap-2 rounded-[12px] border border-[#dfe8f2] bg-[#f8fbff] px-3 py-2.5 text-[13px] font-semibold text-[#16324d]"><input type="checkbox" checked={node.data.start} onChange={(event) => onChange({ start: event.target.checked })} className="accent-[var(--brand)]" /> Начальная роль</label>
      </div>
      <LinkList title="Входящие" items={incoming.map((edge) => ({ key: edge.id, title: nameOf(edge.source), meta: edgeKindLabel[edge.data?.kind ?? "pass"], tone: tone(edge) }))} />
      <LinkList title="Исходящие" items={outgoing.map((edge) => ({ key: edge.id, title: nameOf(edge.target), meta: `${edgeKindLabel[edge.data?.kind ?? "pass"]}${edge.data?.condition ? ` · ${edge.data.condition}` : ""}`, tone: tone(edge) }))} />
      <button type="button" onClick={onDelete} className="mt-auto h-10 rounded-[12px] border border-[#f0d4d4] bg-white text-[13px] font-semibold text-[#9b2c2c] transition duration-200 hover:bg-[#f8ecec]">Удалить роль</button>
    </div>
  );
}

function EdgeInspector({ edge, nodes, onChange, onDelete }: { edge: RoleEdge; nodes: RoleNode[]; onChange: (patch: Partial<EdgeData>) => void; onDelete: () => void }) {
  const nameOf = (id: string) => nodes.find((item) => item.id === id)?.data.name ?? "Роль";
  const color = edgeColor(edge.data?.kind ?? "pass", edge.data?.condition ?? "");
  return (
    <div className="flex h-full flex-col gap-3">
      <div className="rounded-[16px] border border-[#dfe8f2] bg-white p-3.5 shadow-[0_6px_16px_rgba(16,41,68,0.05)]">
        <p className="text-[12px] leading-4 font-semibold text-[#5d6f82]">Связь</p>
        <p className="mt-1 text-[16px] leading-6 font-extrabold tracking-[-0.3px] text-[#0b1f33]">{nameOf(edge.source)}</p>
        <p className="my-1 text-[12px] leading-4 font-bold" style={{ color }}>↓ {edgeKindLabel[edge.data?.kind ?? "pass"]}</p>
        <p className="text-[16px] leading-6 font-extrabold tracking-[-0.3px] text-[#0b1f33]">{nameOf(edge.target)}</p>
      </div>
      <div className="flex flex-col gap-3 rounded-[16px] border border-[#dfe8f2] bg-white p-3">
        <Field label="Тип перехода">
          <select value={edge.data?.kind ?? "pass"} onChange={(event) => onChange({ kind: event.target.value as EdgeKind })} className={fieldClass}>
            {(Object.keys(edgeKindLabel) as EdgeKind[]).map((kind) => <option key={kind} value={kind}>{edgeKindLabel[kind]}</option>)}
          </select>
        </Field>
        <Field label="Условие"><input value={edge.data?.condition ?? ""} maxLength={48} placeholder="Например, проверка пройдена" onChange={(event) => onChange({ condition: event.target.value })} className={fieldClass} /></Field>
      </div>
      <button type="button" onClick={onDelete} className="mt-auto h-10 rounded-[12px] border border-[#f0d4d4] bg-white text-[13px] font-semibold text-[#9b2c2c] transition duration-200 hover:bg-[#f8ecec]">Удалить связь</button>
    </div>
  );
}

function Field({ label, children }: { label: string; children: ReactNode }) {
  return <label className="flex flex-col gap-1 text-[12px] leading-4 font-semibold text-[#16324d]">{label}{children}</label>;
}
function LinkList({ title, items }: { title: string; items: { key: string; title: string; meta: string; tone: string }[] }) {
  return (
    <section>
      <h3 className="mb-1.5 text-[12px] leading-4 font-bold text-[#5d6f82]">{title}</h3>
      {items.length === 0 ? <p className="rounded-[12px] border border-dashed border-[#d5e0ec] bg-white px-3 py-2 text-[13px] font-medium text-[#5d6f82]">Нет</p> : (
        <ul className="flex flex-col gap-1.5">
          {items.map((item) => (
            <li key={item.key} className="rounded-[12px] border border-[#dfe8f2] bg-white px-2.5 py-2">
              <span className="flex items-center gap-2">
                <span className="size-1.5 shrink-0 rounded-full" style={{ background: item.tone }} />
                <span className="truncate text-[13px] leading-4 font-bold text-[#0b1f33]">{item.title}</span>
              </span>
              <span className="mt-0.5 block pl-3.5 text-[12px] leading-4 font-medium text-[#5d6f82]">{item.meta}</span>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}

const fieldClass = "h-10 w-full rounded-[10px] border border-[#ccd9e6] bg-[#fbfdff] px-2.5 text-[13px] font-medium text-[#0b1f33] outline-none focus:border-[var(--brand)]";

function RoleDialog({ draft, kind, issue, onDraft, onKind, onClose, onCreate }: { draft: string; kind: RoleKind; issue: string; onDraft: (value: string) => void; onKind: (kind: RoleKind) => void; onClose: () => void; onCreate: () => void }) {
  const panel = useRef<HTMLFormElement>(null);
  useEffect(() => {
    panel.current?.querySelector("input")?.focus();
    function onKey(event: KeyboardEvent) { if (event.key === "Escape") onClose(); }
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
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-[rgba(11,31,51,0.45)] px-4 py-8" onClick={onClose}>
      <form ref={panel} role="dialog" aria-modal="true" aria-labelledby="role-title" onClick={(event) => event.stopPropagation()} onSubmit={(event) => { event.preventDefault(); onCreate(); }} className="flex w-full max-w-[420px] flex-col gap-4 rounded-[24px] border border-[#dfe8f2] bg-white p-6 shadow-[0_12px_40px_rgba(11,31,51,0.18)]">
        <div className="flex items-start justify-between gap-3">
          <h2 id="role-title" className="text-[22px] leading-7 font-extrabold tracking-[-0.4px]">Новая роль</h2>
          <button type="button" aria-label="Закрыть" onClick={onClose} className="flex size-8 items-center justify-center rounded-[10px] bg-[#f1f5fa]"><img src="/documents/toast-close.svg" width={16} height={16} alt="" className="max-w-none" /></button>
        </div>
        <Field label="Название"><input value={draft} maxLength={40} placeholder="Например, референт" onChange={(event) => onDraft(event.target.value)} className={fieldClass} /></Field>
        <Field label="Тип">
          <select value={kind} onChange={(event) => onKind(event.target.value as RoleKind)} className={fieldClass}>
            {(Object.keys(kindLabel) as RoleKind[]).map((item) => <option key={item} value={item}>{kindLabel[item]}</option>)}
          </select>
        </Field>
        {issue && draft ? <p className="text-[12px] leading-4 font-medium text-[#9b2c2c]">{issue}</p> : null}
        <div className="flex justify-end gap-2">
          <button type="button" onClick={onClose} className="h-11 rounded-[12px] border border-[#dfe8f2] px-4 text-[14px] font-semibold text-[#4f647a]">Отмена</button>
          <button type="submit" disabled={!!issue} className="h-11 rounded-[12px] bg-gradient-to-r from-[var(--brand-deep)] to-[var(--brand)] px-4 text-[14px] font-semibold text-white disabled:opacity-60">Создать</button>
        </div>
      </form>
    </div>
  );
}

function ToolButton({ label, disabled, onClick, children }: { label: string; disabled: boolean; onClick: () => void; children: ReactNode }) {
  return <button type="button" aria-label={label} title={label} disabled={disabled} onClick={onClick} className="flex size-8 items-center justify-center rounded-[10px] text-[#4f647a] enabled:hover:bg-[var(--brand-soft)] enabled:hover:text-[var(--brand)] disabled:opacity-35">{children}</button>;
}
function PlusIcon() {
  return <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true"><path d="M8 3.2v9.6M3.2 8h9.6" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" /></svg>;
}
function UndoIcon() {
  return <svg width="16" height="16" viewBox="0 0 18 18" fill="none" aria-hidden="true"><path d="M4 7.5H11.2a3.3 3.3 0 1 1 0 6.6H9" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" /><path d="M6.4 4.8 3.5 7.5 6.4 10.2" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" /></svg>;
}
function RedoIcon() {
  return <svg width="16" height="16" viewBox="0 0 18 18" fill="none" aria-hidden="true"><path d="M14 7.5H6.8a3.3 3.3 0 1 0 0 6.6H9" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" /><path d="M11.6 4.8 14.5 7.5 11.6 10.2" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" /></svg>;
}
function FitIcon() {
  return <svg width="16" height="16" viewBox="0 0 18 18" fill="none" aria-hidden="true"><path d="M3.5 7V4.2A.7.7 0 0 1 4.2 3.5H7M11 3.5h2.8a.7.7 0 0 1 .7.7V7M14.5 11v2.8a.7.7 0 0 1-.7.7H11M7 14.5H4.2a.7.7 0 0 1-.7-.7V11" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" /></svg>;
}
function AlignIcon() {
  return <svg width="16" height="16" viewBox="0 0 18 18" fill="none" aria-hidden="true"><path d="M4 4h10M4 9h6M4 14h10" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" /></svg>;
}
function TrashIcon() {
  return <svg width="16" height="16" viewBox="0 0 18 18" fill="none" aria-hidden="true"><path d="M4 5.5h10M7 5.4V4h4v1.4M6 5.5l.5 8h5l.5-8" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" /></svg>;
}
