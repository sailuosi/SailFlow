import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpsoutlist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpSoutlist(para) { return request({ url: base + '/erp/sout/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpSoutById(id) { return request({ url: base + '/erp/sout/qone/' + id, method: 'get' }); }
export function saveBizSaErpSoutList(para) { return request({ url: base + '/erp/sout/save', method: 'post', data: para }); }
export function removeBizSaErpSoutByIds(para) { return request({ url: base + '/erp/sout/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpSoutLines(id) { return request({ url: base + '/erp/sout/qlines/' + id, method: 'get' }); }
export function saveBizSaErpSoutFull(para) { return request({ url: base + '/erp/sout/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}
