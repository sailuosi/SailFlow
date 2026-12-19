import { request } from '../request';

const base = '/api/oa-access';

async function unwrapFlat<T>(pending: Promise<{ data: T; error: unknown }>): Promise<T> {
  const { data, error } = await pending;
  if (error) {
    const err = error as { message?: string; response?: { data?: { Msg?: string; msg?: string } } };
    throw new Error(err.response?.data?.Msg || err.response?.data?.msg || err.message || '请求失败');
  }
  return data;
}

export interface PermissionCatalogItem {
  Code: string;
  Title: string;
  MenuType: number;
  MenuName: string;
  MenuPath?: string | null;
  Sources: string[];
}

export function listPermissionCatalog() {
  return request<PermissionCatalogItem[]>({ url: `${base}/permissions`, method: 'get' });
}

export interface AccessPolicyRow {
  Id?: string;
  Code: string;
  Name?: string;
  Priority?: number;
  Action?: string;
  Status?: string;
  EffectiveFrom?: string | null;
  EffectiveTo?: string | null;
  ConditionGroupsJson?: string;
  Remark?: string | null;
}

export function listPolicies() {
  return request<AccessPolicyRow[]>({ url: `${base}/policies`, method: 'get' });
}

export function getPolicy(id: string) {
  return request<AccessPolicyRow>({ url: `${base}/policies/${id}`, method: 'get' });
}

export function createPolicy(data: AccessPolicyRow) {
  return request({ url: `${base}/policies`, method: 'post', data });
}

export function updatePolicy(id: string, data: AccessPolicyRow) {
  return request({ url: `${base}/policies/${id}`, method: 'put', data });
}

export function setPolicyAction(id: string, action: string) {
  return request({ url: `${base}/policies/${id}/action`, method: 'post', data: { action } });
}

export function setPolicyStatus(id: string, status: string) {
  return request({ url: `${base}/policies/${id}/status`, method: 'post', data: { status } });
}

export function deletePolicy(id: string) {
  return request({ url: `${base}/policies/${id}`, method: 'delete' });
}

export function trialPolicy(data: { policyId?: string; draft?: AccessPolicyRow; attributes?: Record<string, string> }) {
  return request({ url: `${base}/policies/trial`, method: 'post', data });
}

export interface ConstraintRuleRow {
  Id?: string;
  Code: string;
  Name?: string;
  RuleType?: string;
  ViolationMode?: string;
  Priority?: number;
  Status?: string;
  MaxCount?: number;
  Remark?: string | null;
  Items?: ConstraintRuleItemRow[];
}

export interface ConstraintRuleItemRow {
  Id?: string;
  GroupNo?: number;
  TargetKind?: string;
  TargetId?: string;
  TargetCode?: string;
}

export function listConstraints() {
  return request<ConstraintRuleRow[]>({ url: `${base}/constraints`, method: 'get' });
}

export function getConstraint(id: string) {
  return request<ConstraintRuleRow>({ url: `${base}/constraints/${id}`, method: 'get' });
}

export function createConstraint(data: ConstraintRuleRow) {
  return request({
    url: `${base}/constraints`,
    method: 'post',
    data: { rule: data, items: data.Items ?? [] }
  });
}

export function updateConstraint(id: string, data: ConstraintRuleRow) {
  return request({
    url: `${base}/constraints/${id}`,
    method: 'put',
    data: { rule: data, items: data.Items ?? [] }
  });
}

export function setConstraintStatus(id: string, status: string) {
  return request({ url: `${base}/constraints/${id}/status`, method: 'post', data: { status } });
}

export function deleteConstraint(id: string) {
  return request({ url: `${base}/constraints/${id}`, method: 'delete' });
}

export interface FieldSecurityRow {
  Id?: string;
  TargetKind: string;
  TargetId?: string;
  TargetCode?: string;
  EntityCode: string;
  FieldName: string;
  ReadStrategy?: string;
  Writable?: boolean;
  PartialKeepLeft?: number;
  PartialKeepRight?: number;
  RedactText?: string;
  Status?: string;
}

export function listFieldEntities() {
  return request<{ Code: string; Fields: string[] }[]>({ url: `${base}/fields/entities`, method: 'get' });
}

export function listFieldRules() {
  return request<FieldSecurityRow[]>({ url: `${base}/fields`, method: 'get' });
}

export function createFieldRule(data: FieldSecurityRow) {
  return request({ url: `${base}/fields`, method: 'post', data });
}

export function updateFieldRule(id: string, data: FieldSecurityRow) {
  return request({ url: `${base}/fields/${id}`, method: 'put', data });
}

export function deleteFieldRule(id: string) {
  return request({ url: `${base}/fields/${id}`, method: 'delete' });
}

export interface PermRequestRow {
  Id?: string;
  ApplicantId?: string;
  ApplicantName?: string;
  InitiatorId?: string;
  TargetKind?: string;
  TargetCode?: string;
  TargetId?: string;
  Reason?: string;
  ExpectedExpireAt?: string | null;
  DocStatus?: number;
  ConstraintRuleCode?: string | null;
  AppliedAt?: string | null;
  ProcInstId?: string | null;
  FlowProgress?: string | null;
  FlowStarted?: number | null;
  FlowNo?: string | null;
}

export function listPermRequests() {
  return unwrapFlat(request<PermRequestRow[]>({ url: `${base}/perm-requests`, method: 'get' }));
}

export function getPermRequest(id: string) {
  return unwrapFlat(request<PermRequestRow>({ url: `${base}/perm-requests/${id}`, method: 'get' }));
}

export function listPermRequestCandidates() {
  return unwrapFlat(
    request<{ duties: { id: string; code: string; name: string }[]; postTypes: { id: string; code: string; name: string }[] }>({
      url: `${base}/perm-requests/candidates`,
      method: 'get'
    })
  );
}

export function withdrawPermRequest(id: string) {
  return unwrapFlat(request({ url: `${base}/perm-requests/${id}/withdraw`, method: 'post' }));
}

export function savePermRequestDraft(data: {
  targetKind?: string;
  targetCode?: string;
  reason?: string;
}) {
  return unwrapFlat(request<PermRequestRow>({ url: `${base}/perm-requests/draft`, method: 'post', data }));
}
