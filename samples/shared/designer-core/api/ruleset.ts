export type RuleSetRow = {
  Code?: string;
  code?: string;
  Name?: string;
  name?: string;
};

export async function getRuleSetList() {
  return { Entity: [] as RuleSetRow[] };
}
