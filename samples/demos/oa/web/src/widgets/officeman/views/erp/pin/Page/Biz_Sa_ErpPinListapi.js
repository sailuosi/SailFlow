import request from '@/utils/requestAPI6.js';
const base = '/biz/saerppinlist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpPinlist(para) { return request({ url: base + '/erp/pin/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpPinById(id) { return request({ url: base + '/erp/pin/qone/' + id, method: 'get' }); }
export function saveBizSaErpPinList(para) { return request({ url: base + '/erp/pin/save', method: 'post', data: para }); }
export function removeBizSaErpPinByIds(para) { return request({ url: base + '/erp/pin/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpPinLines(id) { return request({ url: base + '/erp/pin/qlines/' + id, method: 'get' }); }
export function saveBizSaErpPinFull(para) { return request({ url: base + '/erp/pin/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}

export function init(para) { return loadPageInit(para); }
export function qlist(para) { return queryBizSaErpPinlist(para); }
export function qone(id) { return queryBizSaErpPinById(id); }
export function save(para) { return saveBizSaErpPinList(para); }
export function rmbyids(para) { return removeBizSaErpPinByIds(para); }
export function submit(para) { return submitErpBill(para && para.formCode, para && para.billId); }
export function qlines(id) { return queryBizSaErpPinLines(id); }
export function savefull(para) { return saveBizSaErpPinFull(para); }
