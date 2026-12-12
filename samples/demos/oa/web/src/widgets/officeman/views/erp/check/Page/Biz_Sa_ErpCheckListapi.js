import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpchecklist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpChecklist(para) { return request({ url: base + '/erp/check/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpCheckById(id) { return request({ url: base + '/erp/check/qone/' + id, method: 'get' }); }
export function saveBizSaErpCheckList(para) { return request({ url: base + '/erp/check/save', method: 'post', data: para }); }
export function removeBizSaErpCheckByIds(para) { return request({ url: base + '/erp/check/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpCheckLines(id) { return request({ url: base + '/erp/check/qlines/' + id, method: 'get' }); }
export function saveBizSaErpCheckFull(para) { return request({ url: base + '/erp/check/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}
