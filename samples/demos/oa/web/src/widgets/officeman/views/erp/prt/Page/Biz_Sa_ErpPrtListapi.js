import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpprtlist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpPrtlist(para) { return request({ url: base + '/erp/prt/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpPrtById(id) { return request({ url: base + '/erp/prt/qone/' + id, method: 'get' }); }
export function saveBizSaErpPrtList(para) { return request({ url: base + '/erp/prt/save', method: 'post', data: para }); }
export function removeBizSaErpPrtByIds(para) { return request({ url: base + '/erp/prt/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpPrtLines(id) { return request({ url: base + '/erp/prt/qlines/' + id, method: 'get' }); }
export function saveBizSaErpPrtFull(para) { return request({ url: base + '/erp/prt/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}

export function init(para) { return loadPageInit(para); }
export function qlist(para) { return queryBizSaErpPrtlist(para); }
export function qone(id) { return queryBizSaErpPrtById(id); }
export function save(para) { return saveBizSaErpPrtList(para); }
export function rmbyids(para) { return removeBizSaErpPrtByIds(para); }
export function submit(para) { return submitErpBill(para && para.formCode, para && para.billId); }
export function qlines(id) { return queryBizSaErpPrtLines(id); }
export function savefull(para) { return saveBizSaErpPrtFull(para); }
