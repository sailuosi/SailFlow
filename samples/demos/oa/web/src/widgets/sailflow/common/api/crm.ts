import request from '@/utils/requestAPI6.js';
import type { BizRow } from './bizDoc';

export const CRM_DEAL_LIST_PATH = '/crm/deal';
export const CRM_DEAL_DETAIL_PATH = '/crm/deal/detail';
export const CRM_RECEIPT_LIST_PATH = '/crm/receipt';
export const CRM_RECEIPT_DETAIL_PATH = '/crm/receipt/detail';

const post = (action: string, data?: unknown) =>
  request({ url: `/api/Crm/${action}`, method: 'post', data: data ?? {} });

export function listLeads() {
  return post('ListLeads');
}
export function saveLead(data: BizRow) {
  return post('SaveLead', data);
}
export function convertLead(leadId: string) {
  return post('ConvertLead', { LeadId: leadId });
}

export function listAccounts() {
  return post('ListAccounts');
}
export function listPool() {
  return post('ListPool');
}
export function saveAccount(data: BizRow) {
  return post('SaveAccount', data);
}
export function claimPool(accountId: string) {
  return post('ClaimPool', { AccountId: accountId });
}
export function releasePool(accountId: string) {
  return post('ReleasePool', { AccountId: accountId });
}

export function listContacts() {
  return post('ListContacts');
}
export function saveContact(data: BizRow) {
  return post('SaveContact', data);
}

export function listOpps() {
  return post('ListOpps');
}
export function saveOpp(data: BizRow) {
  return post('SaveOpp', data);
}
export function listStages() {
  return post('ListStages');
}
export function saveStage(data: BizRow) {
  return post('SaveStage', data);
}

export function listSkus() {
  return post('ListSkus');
}
export function saveSku(data: BizRow) {
  return post('SaveSku', data);
}

export function listFollows(bizId?: string) {
  return post('ListFollows', bizId ? { BizId: bizId } : {});
}
export function saveFollow(data: BizRow) {
  return post('SaveFollow', data);
}

export function listStats() {
  return post('ListStats');
}

export function listDeals() {
  return post('ListDeals');
}
export function getDeal(id: string) {
  return request({ url: `/api/Crm/GetDeal/${id}`, method: 'get' });
}
export function saveDeal(data: BizRow) {
  return post('SaveDeal', data);
}
export function deleteDeal(id: string) {
  return post('DeleteDeal', { Id: id });
}
export function listDealLines(dealId?: string) {
  return post('ListDealLines', dealId ? { DealId: dealId } : {});
}
export function saveDealLine(data: BizRow) {
  return post('SaveDealLine', data);
}
export function submitDeal(id: string) {
  return post('SubmitDeal', { Id: id });
}

/** StartBind Kit 启流后回写合同状态（不二次 Start） */
export function afterDealStartBind(data: {
  dealId: string;
  processInstanceId: string;
  processId?: string;
  processCode?: string;
  version?: string;
}) {
  return request({
    url: '/api/CrmForm/afterStartBind',
    method: 'post',
    data: {
      formCode: 'CrmDeal',
      billId: data.dealId,
      processInstanceId: data.processInstanceId,
      processId: data.processId,
      processCode: data.processCode,
      processKey: data.processCode,
      version: data.version
    }
  });
}

export function listReceipts() {
  return post('ListReceipts');
}
export function getReceipt(id: string) {
  return request({ url: `/api/Crm/GetReceipt/${id}`, method: 'get' });
}
export function saveReceipt(data: BizRow) {
  return post('SaveReceipt', data);
}
export function deleteReceipt(id: string) {
  return post('DeleteReceipt', { Id: id });
}
export function listPlans(dealId?: string) {
  return post('ListPlans', dealId ? { DealId: dealId } : {});
}
export function savePlan(data: BizRow) {
  return post('SavePlan', data);
}
export function submitReceipt(id: string) {
  return post('SubmitReceipt', { Id: id });
}

export const PAY_WAYS = [
  { value: 1, label: '现金' },
  { value: 2, label: '转账' },
  { value: 3, label: '支票' },
  { value: 4, label: '其它' }
];

export function payWayLabel(way?: number) {
  return PAY_WAYS.find((x) => x.value === Number(way))?.label || String(way ?? '');
}

export const FOLLOW_KINDS = [
  { value: 'lead', label: '线索' },
  { value: 'account', label: '客户' },
  { value: 'contact', label: '联系人' },
  { value: 'opp', label: '商机' },
  { value: 'deal', label: '合同' }
];
