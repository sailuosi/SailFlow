import request from '@/utils/requestAPI6.js';
import type { BizRow } from './bizDoc';

export const ERP_BILL_LIST_PATH = '/erp/bills';
export const ERP_BILL_DETAIL_PATH = '/erp/bill/detail';
export const ERP_MASTERS_PATH = '/erp/masters';

export const ERP_KINDS: { Kind: string; Title: string; FormCode: string }[] = [
  { Kind: 'po', Title: '采购订单', FormCode: 'ErpPo' },
  { Kind: 'pin', Title: '采购入库', FormCode: 'ErpPin' },
  { Kind: 'prt', Title: '采购退货', FormCode: 'ErpPrt' },
  { Kind: 'so', Title: '销售订单', FormCode: 'ErpSo' },
  { Kind: 'sout', Title: '销售出库', FormCode: 'ErpSout' },
  { Kind: 'srt', Title: '销售退货', FormCode: 'ErpSrt' },
  { Kind: 'xin', Title: '其它入库', FormCode: 'ErpXin' },
  { Kind: 'xout', Title: '其它出库', FormCode: 'ErpXout' },
  { Kind: 'xmove', Title: '调拨', FormCode: 'ErpXmove' },
  { Kind: 'xcheck', Title: '盘点', FormCode: 'ErpXcheck' },
  { Kind: 'pay', Title: '付款单', FormCode: 'ErpPay' },
  { Kind: 'collect', Title: '收款单', FormCode: 'ErpCollect' }
];

export function erpKindTitle(kind?: string) {
  return ERP_KINDS.find((x) => x.Kind === String(kind || '').toLowerCase())?.Title || String(kind || '');
}

const post = (action: string, data?: unknown) =>
  request({ url: `/api/Erp/${action}`, method: 'post', data: data ?? {} });

export function erpMasters() {
  return post('Masters');
}
export function saveVendor(data: BizRow) {
  return post('SaveVendor', data);
}
export function deleteVendor(id: string) {
  return post('DeleteVendor', { Id: id });
}
export function saveCustomer(data: BizRow) {
  return post('SaveCustomer', data);
}
export function deleteCustomer(id: string) {
  return post('DeleteCustomer', { Id: id });
}
export function saveWarehouse(data: BizRow) {
  return post('SaveWarehouse', data);
}
export function deleteWarehouse(id: string) {
  return post('DeleteWarehouse', { Id: id });
}
export function saveItem(data: BizRow) {
  return post('SaveItem', data);
}
export function deleteItem(id: string) {
  return post('DeleteItem', { Id: id });
}
export function saveAccount(data: BizRow) {
  return post('SaveAccount', data);
}
export function deleteAccount(id: string) {
  return post('DeleteAccount', { Id: id });
}

export function erpKinds() {
  return post('Kinds');
}
export function listBills(kind: string) {
  return post('ListBills', { Kind: kind });
}
export function getBill(id: string) {
  return request({ url: `/api/Erp/GetBill/${id}`, method: 'get' });
}
export function saveBill(data: BizRow) {
  return post('SaveBill', data);
}
export function deleteBill(billId: string) {
  return post('DeleteBill', { BillId: billId });
}
export function listBillLines(billId?: string) {
  return post('ListBillLines', billId ? { BillId: billId } : {});
}
export function saveBillLine(data: BizRow) {
  return post('SaveBillLine', data);
}
export function submitBill(billId: string) {
  return post('SubmitBill', { BillId: billId });
}
