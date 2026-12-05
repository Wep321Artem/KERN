export type Org = { id: number; name: string; description: string; isActive: number; createdAt: string };
export type Department = { id: number; organizationId: number; name: string; parentDepartmentId: number | null; sortOrder: number };
export type Position = { id: number; departmentId: number; title: string; parentPositionId: number | null; sortOrder: number };
export type Assignment = { id: number; positionId: number; userId: number; isPrimary: number; email: string };
export type Snapshot = { organizations: Org[]; departments: Department[]; positions: Position[]; assignments: Assignment[]; users: {id: number; email: string}[] };
