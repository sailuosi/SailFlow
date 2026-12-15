import request from '@/utils/requestAPI6.js';
import type { BizRow } from './bizDoc';

/** 演示主数据页；正式主数据/单据走 Biz_Sa_Erp* */
export const ERP_MASTERS_PATH = '/widgets/sailflow/common/views/mine/erp/ErpMastersPage';
export const ERP_PO_LIST_PATH = '/widgets/officeman/views/erp/po/Page/Biz_Sa_ErpPoList';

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
