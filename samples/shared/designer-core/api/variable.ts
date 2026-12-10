export type VariableRow = {
  Name?: string;
  name?: string;
  Value?: string;
  value?: string;
  Type?: string;
  type?: string;
};

export async function getVariableList(
  _processId: string,
  _version: string,
  _activityId: string
) {
  return { Entity: [] as VariableRow[], Status: 0 };
}

export async function saveVariableList(_activityId: string, rows: VariableRow[]) {
  return { ok: true, rows };
}
