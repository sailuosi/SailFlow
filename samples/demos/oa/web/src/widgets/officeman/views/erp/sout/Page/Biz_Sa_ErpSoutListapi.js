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

export function init(para) { return loadPageInit(para); }
export function qlist(para) { return queryBizSaErpSoutlist(para); }
export function qone(id) { return queryBizSaErpSoutById(id); }
export function save(para) { return saveBizSaErpSoutList(para); }
export function rmbyids(para) { return removeBizSaErpSoutByIds(para); }
export function submit(para) { return submitErpBill(para && para.formCode, para && para.billId); }
export function qlines(id) { return queryBizSaErpSoutLines(id); }
export function savefull(para) { return saveBizSaErpSoutFull(para); }
