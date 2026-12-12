import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpprlist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpPrlist(para) { return request({ url: base + '/erp/pr/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpPrById(id) { return request({ url: base + '/erp/pr/qone/' + id, method: 'get' }); }
export function saveBizSaErpPrList(para) { return request({ url: base + '/erp/pr/save', method: 'post', data: para }); }
export function removeBizSaErpPrByIds(para) { return request({ url: base + '/erp/pr/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpPrLines(id) { return request({ url: base + '/erp/pr/qlines/' + id, method: 'get' }); }
export function saveBizSaErpPrFull(para) { return request({ url: base + '/erp/pr/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}
