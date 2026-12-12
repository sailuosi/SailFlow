import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpxmovelist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpXmovelist(para) { return request({ url: base + '/erp/xmove/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpXmoveById(id) { return request({ url: base + '/erp/xmove/qone/' + id, method: 'get' }); }
export function saveBizSaErpXmoveList(para) { return request({ url: base + '/erp/xmove/save', method: 'post', data: para }); }
export function removeBizSaErpXmoveByIds(para) { return request({ url: base + '/erp/xmove/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpXmoveLines(id) { return request({ url: base + '/erp/xmove/qlines/' + id, method: 'get' }); }
export function saveBizSaErpXmoveFull(para) { return request({ url: base + '/erp/xmove/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}

export function init(para) { return loadPageInit(para); }
export function qlist(para) { return queryBizSaErpXmovelist(para); }
export function qone(id) { return queryBizSaErpXmoveById(id); }
export function save(para) { return saveBizSaErpXmoveList(para); }
export function rmbyids(para) { return removeBizSaErpXmoveByIds(para); }
export function submit(para) { return submitErpBill(para && para.formCode, para && para.billId); }
export function qlines(id) { return queryBizSaErpXmoveLines(id); }
export function savefull(para) { return saveBizSaErpXmoveFull(para); }
