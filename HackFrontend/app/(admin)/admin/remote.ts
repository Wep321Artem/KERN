import "server-only";
import { api, apiOrigin, readError } from "../../backend";
import type { Assignment, Department, Org, Position, Snapshot } from "./model";
import { StructureError } from "./store";

type ApiUser = { id: number; email?: string; lastName?: string };
type ApiAssignment = Assignment & { user?: ApiUser; releasedAt?: string };
type Branch = Department & { children?: Branch[]; positions?: (Position & { assignments?: ApiAssignment[] })[] };
type Tree = Org & { departments?: Branch[]; rootDepartments?: Branch[] };

async function request(path: string, method = "GET", body?: object) {
  let response: Response;
  try {
    response = await api(path, { method, body });
  } catch {
    throw new StructureError("Не удалось связаться с сервером.");
  }
  if (!response.ok) throw new StructureError(await readError(response, `API отклонил запрос (HTTP ${response.status}).`));
  if (response.status === 204) return null;
  const content = await response.text();
  return content ? JSON.parse(content) : null;
}

export async function remoteStructure(selected: number | null): Promise<Snapshot> {
  const organizations: Org[] = await request("/api/structure/organizations");
  const orgId = organizations.some(o => o.id === selected) ? selected : organizations[0]?.id;
  const data: Snapshot = { organizations, departments: [], positions: [], assignments: [], users: [] };
  if (!orgId) return data;
  const tree: Tree = await request(`/api/structure/organizations/${orgId}`);
  function visit(branch: Branch) {
    const { children = [], positions = [], ...department } = branch;
    data.departments.push(department);
    for (const { assignments = [], ...position } of positions) {
      data.positions.push(position);
      for (const a of assignments.filter(a => !a.releasedAt)) {
        data.assignments.push({ ...a, email: a.user?.lastName || a.user?.email || a.email || String(a.userId) });
      }
    }
    children.forEach(visit);
  }
  (tree.rootDepartments ?? tree.departments ?? []).forEach(visit);
  const directory = process.env.STRUCTURE_USERS_PATH;
  if (directory) {
    if (!directory.startsWith("/") || new URL(directory, apiOrigin).origin !== new URL(apiOrigin).origin)
      throw new StructureError("Справочник сотрудников должен находиться на сервере API.");
    const users: ApiUser[] = await request(directory);
    data.users = users.map(u => ({ id: u.id, email: u.lastName || u.email || String(u.id) }));
  }
  return data;
}

export async function remoteSave(form: FormData) {
  const org = Number(form.get("org"));
  const id = Number(form.get("id"));
  const name = String(form.get("name") ?? "").trim();
  const description = String(form.get("description") ?? "").trim();
  const sortOrder = Number(form.get("order"));
  const parent = Number(form.get("parent")) || null;
  const departmentId = Number(form.get("department"));
  const base = "/api/structure";
  let selected: number | null = org;
  switch (form.get("op")) {
    case "org-new": {
      const created = await request(base + "/organizations", "POST", { name, description });
      selected = created?.id ?? null;
      break;
    }
    case "org-edit": await request(base + "/organizations/" + org,"PUT",{ name, description, isActive: form.has("active") }); break;
    case "org-delete": await request(base + "/organizations/" + org,"DELETE"); selected = null; break;
    case "dep-new": await request(base + "/organizations/" + org + "/departments","POST",{ name, parentDepartmentId: parent, sortOrder }); break;
    case "dep-edit": await request(base + "/departments/" + id,"PUT",{ name, parentDepartmentId: parent, sortOrder }); break;
    case "dep-delete": await request(base + "/departments/" + id,"DELETE"); break;
    case "job-new": await request(base + "/departments/" + departmentId + "/positions","POST",{ title: name, parentPositionId: parent, sortOrder }); break;
    case "job-edit": await request(base + "/positions/" + id,"PUT",{ title: name, departmentId, parentPositionId: parent, sortOrder }); break;
    case "job-delete": await request(base + "/positions/" + id,"DELETE"); break;
    case "assign": await request(base + "/positions/" + id + "/assignments","POST",{ userId: Number(form.get("user")), isPrimary: form.has("primary") }); break;
    case "release": await request(base + "/assignments/" + id + "/release","POST"); break;
    default: throw new StructureError("Неизвестная операция.");
  }
  return selected;
}
