import { useSession } from '../composables/useSession';

async function req<T>(url: string, init?: RequestInit): Promise<T> {
  const { headers } = useSession();
  const res = await fetch(url, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      ...headers(),
      ...(init?.headers || {}),
    },
  });
  const data = await res.json().catch(() => ({}));
  if (!res.ok || data?.ok === false) {
    throw new Error(data?.message || res.statusText || 'request failed');
  }
  return data as T;
}

export function listLeads() {
  return req<{ ok: boolean; items: any[] }>('/api/oa/crm/leads');
}
export function saveLead(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/crm/leads', { method: 'POST', body: JSON.stringify(body) });
}
export function listAccounts() {
  return req<{ ok: boolean; items: any[] }>('/api/oa/crm/accounts');
}
export function saveAccount(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/crm/accounts', { method: 'POST', body: JSON.stringify(body) });
}
export function listContacts() {
  return req<{ ok: boolean; items: any[] }>('/api/oa/crm/contacts');
}
export function saveContact(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/crm/contacts', { method: 'POST', body: JSON.stringify(body) });
}
export function listOpps() {
  return req<{ ok: boolean; items: any[] }>('/api/oa/crm/opps');
}
export function saveOpp(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/crm/opps', { method: 'POST', body: JSON.stringify(body) });
}
export function listDeals(userId?: string) {
  const q = userId ? `?userId=${encodeURIComponent(userId)}` : '';
  return req<{ ok: boolean; items: any[] }>(`/api/oa/crm/deals${q}`);
}
export function getDeal(id: string) {
  return req<{ ok: boolean; item: any }>(`/api/oa/crm/deals/${encodeURIComponent(id)}`);
}
export function saveDeal(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/crm/deals/save', { method: 'POST', body: JSON.stringify(body) });
}
export function submitDeal(body: Record<string, unknown>) {
  return req<{ ok: boolean; message?: string; bizPK?: string; item?: any }>('/api/oa/crm/deals/submit', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}
export function listReceipts(userId?: string) {
  const q = userId ? `?userId=${encodeURIComponent(userId)}` : '';
  return req<{ ok: boolean; items: any[] }>(`/api/oa/crm/receipts${q}`);
}
export function getReceipt(id: string) {
  return req<{ ok: boolean; item: any }>(`/api/oa/crm/receipts/${encodeURIComponent(id)}`);
}
export function saveReceipt(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/crm/receipts/save', { method: 'POST', body: JSON.stringify(body) });
}
export function submitReceipt(body: Record<string, unknown>) {
  return req<{ ok: boolean; message?: string; bizPK?: string; item?: any }>('/api/oa/crm/receipts/submit', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

export const docStatusLabel: Record<number, string> = {
  0: '草稿',
  10: '审批中',
  20: '已通过',
  30: '已驳回',
  40: '已撤销',
};
