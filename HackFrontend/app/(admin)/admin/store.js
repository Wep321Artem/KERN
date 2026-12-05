import "server-only";
import { DatabaseSync } from "node:sqlite";

let connection;
function database() {
  if (connection) return connection;
  const db = new DatabaseSync(".data/accounts.sqlite");
  db.exec(`
    PRAGMA foreign_keys=ON;
    PRAGMA busy_timeout=5000;
    CREATE TABLE IF NOT EXISTS Organizations (
      id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL, description TEXT NOT NULL DEFAULT '',
      isActive INTEGER NOT NULL DEFAULT 1, createdAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
    );
    CREATE TABLE IF NOT EXISTS Departments (
      id INTEGER PRIMARY KEY AUTOINCREMENT, organizationId INTEGER NOT NULL REFERENCES Organizations,
      name TEXT NOT NULL, parentDepartmentId INTEGER REFERENCES Departments, sortOrder INTEGER NOT NULL
    );
    CREATE TABLE IF NOT EXISTS Positions (
      id INTEGER PRIMARY KEY AUTOINCREMENT, departmentId INTEGER NOT NULL REFERENCES Departments,
      title TEXT NOT NULL, parentPositionId INTEGER REFERENCES Positions, sortOrder INTEGER NOT NULL
    );
    CREATE TABLE IF NOT EXISTS StructureUsers (
      id INTEGER PRIMARY KEY AUTOINCREMENT, email TEXT UNIQUE NOT NULL REFERENCES accounts(email)
    );
    CREATE TABLE IF NOT EXISTS PositionAssignments (
      id INTEGER PRIMARY KEY AUTOINCREMENT, positionId INTEGER NOT NULL, userId INTEGER NOT NULL REFERENCES StructureUsers,
      isPrimary INTEGER NOT NULL, assignedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, releasedAt TEXT
    );
    CREATE UNIQUE INDEX IF NOT EXISTS open_assignment ON PositionAssignments(positionId,userId) WHERE releasedAt IS NULL;
    CREATE UNIQUE INDEX IF NOT EXISTS primary_assignment ON PositionAssignments(userId) WHERE releasedAt IS NULL AND isPrimary=1;
  `);
  connection = db;
  return db;
}

export function readStructure(orgId) {
  const db = database();
  db.exec("INSERT INTO StructureUsers(email) SELECT email FROM accounts WHERE true ON CONFLICT(email) DO NOTHING");
  const organizations = db.prepare("SELECT * FROM Organizations ORDER BY name,id").all();
  const id = orgId ?? organizations[0]?.id ?? 0;
  const departments = db.prepare("SELECT * FROM Departments WHERE organizationId=? ORDER BY sortOrder,name,id").all(id);
  const positions = db.prepare("SELECT p.* FROM Positions p JOIN Departments d ON d.id=p.departmentId WHERE d.organizationId=? ORDER BY p.sortOrder,p.title,p.id").all(id);
  const assignments = db.prepare(`SELECT a.id,a.positionId,a.userId,a.isPrimary,u.email FROM PositionAssignments a
    JOIN StructureUsers u ON u.id=a.userId JOIN Positions p ON p.id=a.positionId JOIN Departments d ON d.id=p.departmentId
    WHERE d.organizationId=? AND a.releasedAt IS NULL ORDER BY u.email`).all(id);
  // SQLite returns rows with a null prototype. React requires plain objects across the server boundary.
  const plain = rows => rows.map(row => ({ ...row }));
  return {
    organizations: plain(organizations), departments: plain(departments), positions: plain(positions),
    assignments: plain(assignments), users: plain(db.prepare("SELECT id,email FROM StructureUsers ORDER BY email").all())
  };
}

export class StructureError extends Error {}
function check(condition, message) {
  if (!condition) throw new StructureError(message);
}
function number(value) {
  const n = Number(value);
  check(Number.isSafeInteger(n), "Некорректное число.");
  return n;
}
function validateTree(orgId) {
  const { departments, positions } = readStructure(orgId);
  const deps = new Map(departments.map(d => [d.id,d]));
  const jobs = new Map(positions.map(p => [p.id,p]));
  function ancestors(node, map, field) {
    const seen = new Set();
    while (node) {
      check(!seen.has(node.id), "Подчинение образует цикл.");
      seen.add(node.id);
      if (node[field] === null) break;
      node = map.get(node[field]);
      check(node, "Родитель должен принадлежать этой организации.");
    }
    return seen;
  }
  for (const dep of departments) ancestors(dep,deps,"parentDepartmentId");
  for (const job of positions) {
    ancestors(job,jobs,"parentPositionId");
    const parent = jobs.get(job.parentPositionId);
    check(!parent || ancestors(deps.get(job.departmentId),deps,"parentDepartmentId").has(parent.departmentId),
      "Руководитель должен находиться в том же или вышестоящем подразделении.");
  }
}

export function mutateStructure(form) {
  const db = database();
  const op = form.get("op");
  const orgId = number(form.get("org"));
  const id = number(form.get("id"));
  const field = key => String(form.get(key) ?? "").trim();
  const parent = field("parent") ? number(field("parent")) : null;
  const order = number(form.get("order"));
  const name = field("name");
  let selected = orgId;
  db.exec("BEGIN IMMEDIATE");
  try {
    const org = db.prepare("SELECT * FROM Organizations WHERE id=?").get(orgId);
    if (op !== "org-new") check(org, "Организация не найдена.");
    const dep = key => db.prepare("SELECT * FROM Departments WHERE id=? AND organizationId=?").get(key,orgId);
    const job = key => db.prepare("SELECT p.* FROM Positions p JOIN Departments d ON d.id=p.departmentId WHERE p.id=? AND d.organizationId=?").get(key,orgId);
    if (["org-new","org-edit","dep-new","dep-edit","job-new","job-edit"].includes(op))
      check(name.length && name.length <= 300, "Введите название до 300 символов.");
    if (op === "org-new" || op === "org-edit") {
      const description = field("description");
      check(description.length <= 1000, "Описание должно быть до 1000 символов.");
      if (op === "org-new") selected = Number(db.prepare("INSERT INTO Organizations(name,description) VALUES (?,?)").run(name,description).lastInsertRowid);
      else db.prepare("UPDATE Organizations SET name=?,description=?,isActive=? WHERE id=?").run(name,description,Number(form.has("active")),orgId);
    } else if (op === "org-delete") {
      check(!db.prepare("SELECT 1 FROM Departments WHERE organizationId=?").get(orgId),"Сначала удалите подразделения.");
      db.prepare("DELETE FROM Organizations WHERE id=?").run(orgId);
      selected = null;
    } else if (op === "dep-new" || op === "dep-edit") {
      check(parent === null || dep(parent), "Некорректное вышестоящее подразделение.");
      if (op === "dep-new") {
        check(org.isActive, "Организация отключена.");
        db.prepare("INSERT INTO Departments(organizationId,name,parentDepartmentId,sortOrder) VALUES (?,?,?,?)").run(orgId,name,parent,order);
      } else {
        check(dep(id),"Подразделение не найдено.");
        db.prepare("UPDATE Departments SET name=?,parentDepartmentId=?,sortOrder=? WHERE id=?").run(name,parent,order,id);
      }
      validateTree(orgId);
    } else if (op === "job-new" || op === "job-edit") {
      const department = number(form.get("department"));
      check(dep(department) && (parent === null || job(parent)), "Некорректное подразделение или руководитель.");
      if (op === "job-new") db.prepare("INSERT INTO Positions(departmentId,title,parentPositionId,sortOrder) VALUES (?,?,?,?)").run(department,name,parent,order);
      else {
        check(job(id),"Должность не найдена.");
        db.prepare("UPDATE Positions SET departmentId=?,title=?,parentPositionId=?,sortOrder=? WHERE id=?").run(department,name,parent,order,id);
      }
      validateTree(orgId);
    } else if (op === "dep-delete") {
      check(dep(id),"Подразделение не найдено.");
      check(!db.prepare("SELECT 1 FROM Departments WHERE parentDepartmentId=? UNION ALL SELECT 1 FROM Positions WHERE departmentId=?").get(id,id),"Сначала удалите дочерние подразделения и должности.");
      db.prepare("DELETE FROM Departments WHERE id=?").run(id);
    } else if (op === "job-delete") {
      check(job(id),"Должность не найдена.");
      check(!db.prepare("SELECT 1 FROM Positions WHERE parentPositionId=? UNION ALL SELECT 1 FROM PositionAssignments WHERE positionId=? AND releasedAt IS NULL").get(id,id),"У должности есть подчинённые или действующие назначения.");
      db.prepare("DELETE FROM Positions WHERE id=?").run(id);
    } else if (op === "assign") {
      const user = number(form.get("user"));
      check(job(id) && db.prepare("SELECT 1 FROM StructureUsers WHERE id=?").get(user),"Выберите должность и сотрудника.");
      check(!db.prepare("SELECT 1 FROM PositionAssignments WHERE userId=? AND positionId=? AND releasedAt IS NULL").get(user,id),"Сотрудник уже назначен.");
      const primary = Number(form.has("primary"));
      if (primary) db.prepare("UPDATE PositionAssignments SET isPrimary=0 WHERE userId=? AND releasedAt IS NULL").run(user);
      db.prepare("INSERT INTO PositionAssignments(positionId,userId,isPrimary) VALUES (?,?,?)").run(id,user,primary);
    } else if (op === "release") {
      const assignment = db.prepare("SELECT positionId FROM PositionAssignments WHERE id=? AND releasedAt IS NULL").get(id);
      check(assignment && job(assignment.positionId),"Действующее назначение не найдено.");
      db.prepare("UPDATE PositionAssignments SET releasedAt=CURRENT_TIMESTAMP WHERE id=?").run(id);
    } else throw new StructureError("Неизвестная операция.");
    db.exec("COMMIT");
    return selected;
  } catch (error) {
    db.exec("ROLLBACK");
    throw error;
  }
}

