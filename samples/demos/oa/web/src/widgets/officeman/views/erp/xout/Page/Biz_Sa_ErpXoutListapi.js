import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpxoutlist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpXoutlist(para) { return request({ url: base + '/erp/xout/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpXoutById(id) { return request({ url: base + '/erp/xout/qone/' + id, method: 'get' }); }
export function saveBizSaErpXoutList(para) { return request({ url: base + '/erp/xout/save', method: 'post', data: para }); }
export function removeBizSaErpXoutByIds(para) { return request({ url: base + '/erp/xout/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpXoutLines(id) { return request({ url: base + '/erp/xout/qlines/' + id, method: 'get' }); }
export function saveBizSaErpXoutFull(para) { return request({ url: base + '/erp/xout/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}

export function init(para) { return loadPageInit(para); }
export function qlist(para) { return queryBizSaErpXoutlist(para); }
export function qone(id) { return queryBizSaErpXoutById(id); }
export function save(para) { return saveBizSaErpXoutList(para); }
export function rmbyids(para) { return removeBizSaErpXoutByIds(para); }
export function submit(para) { return submitErpBill(para && para.formCode, para && para.billId); }
export function qlines(id) { return queryBizSaErpXoutLines(id); }
export function savefull(para) { return saveBizSaErpXoutFull(para); }
