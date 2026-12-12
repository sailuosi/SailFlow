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

export const docStatusLabel: Record<number, string> = {
  0: '草稿',
  10: '审批中',
  20: '已通过',
  30: '已驳回',
  40: '已撤销',
};

export const kindTitles: Record<string, string> = {
  po: '采购订单',
  pin: '采购入库',
  prt: '采购退货',
  so: '销售订单',
  sout: '销售出库',
  srt: '销售退货',
  xin: '其它入库',
  xout: '其它出库',
  xmove: '调拨',
  xcheck: '盘点',
  pay: '付款单',
  collect: '收款单',
};

export function listKinds() {
  return req<{ ok: boolean; items: { kind: string; formCode: string; title: string }[] }>(
    '/api/oa/erp/kinds',
  );
}

export function loadMasters() {
  return req<{
    ok: boolean;
    vendors: any[];
    customers: any[];
    warehouses: any[];
    items: any[];
    accounts: any[];
  }>('/api/oa/erp/masters');
}

export function saveVendor(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/erp/vendors', { method: 'POST', body: JSON.stringify(body) });
}
export function saveCustomer(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/erp/customers', { method: 'POST', body: JSON.stringify(body) });
}
export function saveWarehouse(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/erp/warehouses', { method: 'POST', body: JSON.stringify(body) });
}
export function saveItem(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/erp/items', { method: 'POST', body: JSON.stringify(body) });
}
export function saveAccount(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/erp/accounts', { method: 'POST', body: JSON.stringify(body) });
}

export function listBills(kind: string, userId?: string) {
  const q = new URLSearchParams({ kind });
  if (userId) q.set('userId', userId);
  return req<{ ok: boolean; items: any[] }>(`/api/oa/erp/bills?${q}`);
}

export function getBill(id: string) {
  return req<{ ok: boolean; item: any }>(`/api/oa/erp/bills/${encodeURIComponent(id)}`);
}

export function saveBill(body: Record<string, unknown>) {
  return req<{ ok: boolean; item: any }>('/api/oa/erp/bills/save', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

export function submitBill(body: Record<string, unknown>) {
  return req<{ ok: boolean; message?: string; bizPK?: string; item?: any }>('/api/oa/erp/bills/submit', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}
