import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpsrlist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpSrlist(para) { return request({ url: base + '/erp/sr/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpSrById(id) { return request({ url: base + '/erp/sr/qone/' + id, method: 'get' }); }
export function saveBizSaErpSrList(para) { return request({ url: base + '/erp/sr/save', method: 'post', data: para }); }
export function removeBizSaErpSrByIds(para) { return request({ url: base + '/erp/sr/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpSrLines(id) { return request({ url: base + '/erp/sr/qlines/' + id, method: 'get' }); }
export function saveBizSaErpSrFull(para) { return request({ url: base + '/erp/sr/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}
