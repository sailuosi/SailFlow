import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpsolist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpSolist(para) { return request({ url: base + '/erp/so/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpSoById(id) { return request({ url: base + '/erp/so/qone/' + id, method: 'get' }); }
export function saveBizSaErpSoList(para) { return request({ url: base + '/erp/so/save', method: 'post', data: para }); }
export function removeBizSaErpSoByIds(para) { return request({ url: base + '/erp/so/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpSoLines(id) { return request({ url: base + '/erp/so/qlines/' + id, method: 'get' }); }
export function saveBizSaErpSoFull(para) { return request({ url: base + '/erp/so/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}
