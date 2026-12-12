import request from '@/utils/requestAPI6.js';
const base = '/biz/saerppaylist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpPaylist(para) { return request({ url: base + '/erp/pay/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpPayById(id) { return request({ url: base + '/erp/pay/qone/' + id, method: 'get' }); }
export function saveBizSaErpPayList(para) { return request({ url: base + '/erp/pay/save', method: 'post', data: para }); }
export function removeBizSaErpPayByIds(para) { return request({ url: base + '/erp/pay/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpPayLines(id) { return request({ url: base + '/erp/pay/qlines/' + id, method: 'get' }); }
export function saveBizSaErpPayFull(para) { return request({ url: base + '/erp/pay/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}

export function init(para) { return loadPageInit(para); }
export function qlist(para) { return queryBizSaErpPaylist(para); }
export function qone(id) { return queryBizSaErpPayById(id); }
export function save(para) { return saveBizSaErpPayList(para); }
export function rmbyids(para) { return removeBizSaErpPayByIds(para); }
export function submit(para) { return submitErpBill(para && para.formCode, para && para.billId); }
export function qlines(id) { return queryBizSaErpPayLines(id); }
export function savefull(para) { return saveBizSaErpPayFull(para); }
