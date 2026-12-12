import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpxinlist';
export function loadPageInit(para) { return request({ url: base + '/init', method: 'post', data: para || {} }); }
export function queryBizSaErpXinlist(para) { return request({ url: base + '/erp/xin/qlist', method: 'post', data: para || {} }); }
export function queryBizSaErpXinById(id) { return request({ url: base + '/erp/xin/qone/' + id, method: 'get' }); }
export function saveBizSaErpXinList(para) { return request({ url: base + '/erp/xin/save', method: 'post', data: para }); }
export function removeBizSaErpXinByIds(para) { return request({ url: base + '/erp/xin/rmbyids', method: 'post', data: para }); }
export function queryBizSaErpXinLines(id) { return request({ url: base + '/erp/xin/qlines/' + id, method: 'get' }); }
export function saveBizSaErpXinFull(para) { return request({ url: base + '/erp/xin/savefull', method: 'post', data: para }); }
export function submitErpBill(formCode, billId) {
  return request({ url: '/api/ErpForm/submit', method: 'post', data: { formCode, billId } });
}
