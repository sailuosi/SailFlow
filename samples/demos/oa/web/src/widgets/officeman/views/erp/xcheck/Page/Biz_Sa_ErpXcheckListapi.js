import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpxchecklist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpXchecklist(para) { return request({ url: base + '/erp/xcheck/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpXcheckById(id) { return request({ url: base + '/erp/xcheck/qone/' + id, method: 'get' }); }
export function saveBizSaErpXcheckList(para) { return request({ url: base + '/erp/xcheck/save', method: 'post', data: para }); }
export function removeBizSaErpXcheckByIds(para) { return request({ url: base + '/erp/xcheck/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpXcheckLines(id) { return request({ url: base + '/erp/xcheck/qlines/' + id, method: 'get' }); }
export function saveBizSaErpXcheckFull(para) { return request({ url: base + '/erp/xcheck/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}

export function init(para) { return loadPageInit(para); }
export function qlist(para) { return queryBizSaErpXchecklist(para); }
export function qone(id) { return queryBizSaErpXcheckById(id); }
export function save(para) { return saveBizSaErpXcheckList(para); }
export function rmbyids(para) { return removeBizSaErpXcheckByIds(para); }
export function submit(para) { return submitErpBill(para && para.formCode, para && para.billId); }
export function qlines(id) { return queryBizSaErpXcheckLines(id); }
export function savefull(para) { return saveBizSaErpXcheckFull(para); }
