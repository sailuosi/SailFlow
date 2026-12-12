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

export function init(para) { return loadPageInit(para); }
export function qlist(para) { return queryBizSaErpPolist(para); }
export function qone(id) { return queryBizSaErpPoById(id); }
export function save(para) { return saveBizSaErpPoList(para); }
export function rmbyids(para) { return removeBizSaErpPoByIds(para); }
export function submit(para) { return submitErpBill(para && para.formCode, para && para.billId); }
export function qlines(id) { return queryBizSaErpPoLines(id); }
export function savefull(para) { return saveBizSaErpPoFull(para); }
