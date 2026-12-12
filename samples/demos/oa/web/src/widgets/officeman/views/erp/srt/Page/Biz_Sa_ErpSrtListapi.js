import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpsrtlist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpSrtlist(para) { return request({ url: base + '/erp/srt/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpSrtById(id) { return request({ url: base + '/erp/srt/qone/' + id, method: 'get' }); }
export function saveBizSaErpSrtList(para) { return request({ url: base + '/erp/srt/save', method: 'post', data: para }); }
export function removeBizSaErpSrtByIds(para) { return request({ url: base + '/erp/srt/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpSrtLines(id) { return request({ url: base + '/erp/srt/qlines/' + id, method: 'get' }); }
export function saveBizSaErpSrtFull(para) { return request({ url: base + '/erp/srt/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}

export function init(para) { return loadPageInit(para); }
export function qlist(para) { return queryBizSaErpSrtlist(para); }
export function qone(id) { return queryBizSaErpSrtById(id); }
export function save(para) { return saveBizSaErpSrtList(para); }
export function rmbyids(para) { return removeBizSaErpSrtByIds(para); }
export function submit(para) { return submitErpBill(para && para.formCode, para && para.billId); }
export function qlines(id) { return queryBizSaErpSrtLines(id); }
export function savefull(para) { return saveBizSaErpSrtFull(para); }
