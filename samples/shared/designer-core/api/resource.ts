/** Demo stub: resource / org APIs used by designer dialogs. */

export type UserRow = {
  UserId?: string;
  userId?: string;
  UserName?: string;
  userName?: string;
  Account?: string;
  account?: string;
};

export type RoleRow = {
  RoleId?: string;
  roleId?: string;
  RoleName?: string;
  roleName?: string;
  RoleCode?: string;
  roleCode?: string;
};

export type FormRow = {
  FormId?: string;
  formId?: string;
  FormName?: string;
  formName?: string;
  FormCode?: string;
  formCode?: string;
};

const DEMO_USERS: UserRow[] = [
  { UserId: 'demo-alice', UserName: 'Alice', Account: 'demo-alice' },
  { UserId: 'demo-bob', UserName: 'Bob', Account: 'demo-bob' },
  { UserId: 'demo-carol', UserName: 'Carol', Account: 'demo-carol' },
];

export function unwrapList<T = unknown>(data: unknown): T[] {
  if (Array.isArray(data)) return data as T[];
  const d = data as any;
  if (Array.isArray(d?.Entity)) return d.Entity as T[];
  if (Array.isArray(d?.entity)) return d.entity as T[];
  if (Array.isArray(d?.Data)) return d.Data as T[];
  if (Array.isArray(d?.data)) return d.data as T[];
  if (Array.isArray(d?.Items)) return d.Items as T[];
  if (Array.isArray(d?.items)) return d.items as T[];
  return [];
}

export async function getUserAll() {
  return { Entity: DEMO_USERS };
}

export async function getRoleAll() {
  return { Entity: [] as RoleRow[] };
}

export async function getFormAll() {
  return { Entity: [] as FormRow[] };
}
