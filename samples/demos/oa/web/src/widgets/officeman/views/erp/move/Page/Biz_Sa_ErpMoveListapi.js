import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpmovelist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpMovelist(para) { return request({ url: base + '/erp/move/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpMoveById(id) { return request({ url: base + '/erp/move/qone/' + id, method: 'get' }); }
export function saveBizSaErpMoveList(para) { return request({ url: base + '/erp/move/save', method: 'post', data: para }); }
export function removeBizSaErpMoveByIds(para) { return request({ url: base + '/erp/move/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpMoveLines(id) { return request({ url: base + '/erp/move/qlines/' + id, method: 'get' }); }
export function saveBizSaErpMoveFull(para) { return request({ url: base + '/erp/move/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}
