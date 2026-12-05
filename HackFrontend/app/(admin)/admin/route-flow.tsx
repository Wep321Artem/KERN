import { useLayoutEffect, useState } from "react";
import { BaseEdge, EdgeLabelRenderer, Handle, Position, getSmoothStepPath, useEdges, type EdgeProps, type NodeProps } from "@xyflow/react";
import { edgeColor, kindLabel, kindSurface, type RoleEdge, type RoleNode } from "./route-model";

export function RoleNodeView({ id, data, selected }: NodeProps<RoleNode>) {
  const edges = useEdges<RoleEdge>();
  const incoming = edges.filter((edge) => edge.target === id).length;
  const outgoing = edges.filter((edge) => edge.source === id).length;
  const phase = data.phase ?? "idle";
  const surface = kindSurface[data.kind] ?? kindSurface.unit;
  return (
    <div className={`w-[210px] overflow-hidden rounded-[16px] border shadow-[0_8px_22px_rgba(16,41,68,0.08)] ${selected ? "ring-2 ring-[var(--brand-ring)]" : ""} ${phase === "done" ? "opacity-75" : ""} ${phase === "active" ? "ring-2 ring-[#0f7a62]" : ""}`} style={{ background: surface.bg, borderColor: surface.border }}>
      <Handle type="target" position={Position.Top} style={handleStyle} />
      <div className="flex items-center gap-2 px-3 py-2" style={{ background: data.color }}>
        <span className="min-w-0 flex-1 truncate text-[14px] leading-5 font-bold text-white">{data.name}</span>
        {phase === "active" ? <SheetMark light /> : null}
      </div>
      <div className="px-3 py-2">
        <span className="block truncate text-[12px] leading-4 font-semibold" style={{ color: data.color }}>{kindLabel[data.kind]}</span>
        {data.note ? <span className="mt-0.5 block truncate text-[11px] leading-4 font-medium text-[#4f647a]">{data.note}</span> : null}
        <span className="mt-1.5 flex items-center gap-2 text-[11px] leading-4 font-semibold text-[#4f647a]">
          {data.start ? <span className="text-[var(--brand)]">Начало</span> : null}
          <span>вх. {incoming}</span>
          <span>исх. {outgoing}</span>
        </span>
      </div>
      <Handle type="source" position={Position.Bottom} style={handleStyle} />
    </div>
  );
}

const handleStyle = { width: 9, height: 9, background: "#fff", border: "2px solid #7154d8" };

export function RouteEdge({ id, sourceX, sourceY, targetX, targetY, sourcePosition, targetPosition, data, markerEnd, style, selected }: EdgeProps<RoleEdge>) {
  const [path, labelX, labelY] = getSmoothStepPath({ sourceX, sourceY, targetX, targetY, sourcePosition, targetPosition, borderRadius: 14 });
  const kind = data?.kind ?? "pass";
  const condition = data?.condition?.trim() ?? "";
  const color = edgeColor(kind, condition);
  const live = Boolean(data?.live);
  return (
    <>
      <BaseEdge id={id} path={path} markerEnd={markerEnd} interactionWidth={18} style={{ ...style, stroke: color, strokeWidth: selected || live ? 2.2 : 1.5 }} />
      {live ? <TravelingSheet path={path} /> : null}
      {condition ? (
        <EdgeLabelRenderer>
          <div className="nodrag nopan pointer-events-none absolute max-w-[148px] truncate rounded-[8px] border border-[#dfe8f2] bg-white px-1.5 py-0.5 text-[11px] leading-4 font-semibold text-[#16324d]" style={{ transform: `translate(-50%, -50%) translate(${labelX}px, ${labelY}px)` }}>
            {condition}
          </div>
        </EdgeLabelRenderer>
      ) : null}
    </>
  );
}

function SheetMark({ light = false }: { light?: boolean }) {
  const ink = light ? "#fff" : "#7154d8";
  const paper = light ? "transparent" : "#fff";
  return (
    <svg width="14" height="16" viewBox="0 0 14 16" fill="none" aria-hidden="true" className="shrink-0">
      <path d="M2.2 1.2h6.2l3.4 3.3v9.3a1 1 0 0 1-1 1H2.2a1 1 0 0 1-1-1V2.2a1 1 0 0 1 1-1Z" fill={paper} stroke={ink} strokeWidth="1.2" />
      <path d="M8.2 1.4v2.8c0 .4.3.7.7.7h2.7" stroke={ink} strokeWidth="1.2" />
    </svg>
  );
}

function TravelingSheet({ path }: { path: string }) {
  const [shift, setShift] = useState("translate(-50%, -50%)");
  const [ready, setReady] = useState(false);
  useLayoutEffect(() => {
    const ns = "http://www.w3.org/2000/svg";
    const host = document.createElementNS(ns, "svg");
    const shape = document.createElementNS(ns, "path");
    shape.setAttribute("d", path);
    host.appendChild(shape);
    const length = shape.getTotalLength();
    const place = (distance: number) => {
      const at = shape.getPointAtLength(distance);
      setShift(`translate(-50%, -50%) translate(${at.x}px, ${at.y}px)`);
      setReady(true);
    };
    const reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (reduce || length === 0) {
      place(length);
      return;
    }
    const started = performance.now();
    const duration = 1400;
    let frame = 0;
    const tick = (now: number) => {
      const progress = Math.min(1, (now - started) / duration);
      const eased = 1 - (1 - progress) ** 3;
      place(length * eased);
      if (progress < 1) frame = requestAnimationFrame(tick);
    };
    place(0);
    frame = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(frame);
  }, [path]);
  return (
    <EdgeLabelRenderer>
      <div className="nodrag nopan pointer-events-none absolute left-0 top-0 z-10" style={{ transform: shift, opacity: ready ? 1 : 0 }}>
        <div className="route-sheet relative h-[34px] w-[26px] rounded-[3px] border-[1.5px] border-[#7154d8] bg-white shadow-[0_8px_16px_rgba(11,31,51,0.22)]">
          <span className="absolute top-0 right-0 h-[10px] w-[10px] border-b border-l border-[#7154d8] bg-[#efe8ff]" />
          <span className="absolute top-[15px] right-1 left-1 h-px bg-[#d9ccf6]" />
          <span className="absolute top-[19px] right-1 left-1 h-px bg-[#d9ccf6]" />
          <span className="absolute top-[23px] right-2 left-1 h-px bg-[#d9ccf6]" />
        </div>
      </div>
    </EdgeLabelRenderer>
  );
}

export const nodeTypes = { role: RoleNodeView };
export const edgeTypes = { route: RouteEdge };
