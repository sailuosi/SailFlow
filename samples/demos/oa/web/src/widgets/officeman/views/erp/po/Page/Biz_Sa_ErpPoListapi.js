import request from '@/utils/requestAPI6.js';
const base = '/biz/saerppolist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpPolist(para) { return request({ url: base + '/erp/po/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpPoById(id) { return request({ url: base + '/erp/po/qone/' + id, method: 'get' }); }
export function saveBizSaErpPoList(para) { return request({ url: base + '/erp/po/save', method: 'post', data: para }); }
export function removeBizSaErpPoByIds(para) { return request({ url: base + '/erp/po/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpPoLines(id) { return request({ url: base + '/erp/po/qlines/' + id, method: 'get' }); }
export function saveBizSaErpPoFull(para) { return request({ url: base + '/erp/po/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}
