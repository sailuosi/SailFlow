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
