import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpcollectlist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpCollectlist(para) { return request({ url: base + '/erp/collect/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpCollectById(id) { return request({ url: base + '/erp/collect/qone/' + id, method: 'get' }); }
export function saveBizSaErpCollectList(para) { return request({ url: base + '/erp/collect/save', method: 'post', data: para }); }
export function removeBizSaErpCollectByIds(para) { return request({ url: base + '/erp/collect/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpCollectLines(id) { return request({ url: base + '/erp/collect/qlines/' + id, method: 'get' }); }
export function saveBizSaErpCollectFull(para) { return request({ url: base + '/erp/collect/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}

export function init(para) { return loadPageInit(para); }
export function qlist(para) { return queryBizSaErpCollectlist(para); }
export function qone(id) { return queryBizSaErpCollectById(id); }
export function save(para) { return saveBizSaErpCollectList(para); }
export function rmbyids(para) { return removeBizSaErpCollectByIds(para); }
export function submit(para) { return submitErpBill(para && para.formCode, para && para.billId); }
export function qlines(id) { return queryBizSaErpCollectLines(id); }
export function savefull(para) { return saveBizSaErpCollectFull(para); }
