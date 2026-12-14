import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmdeallist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryBizSaCrmDeallist(para){ return request({ url: base+'/crm/deal/qlist', method:'post', data: para||{} }); }
export function queryBizSaCrmDealById(id){ return request({ url: base+'/crm/deal/qone/'+id, method:'get' }); }
export function saveBizSaCrmDealList(para){ return request({ url: base+'/crm/deal/save', method:'post', data: para }); }
export function removeBizSaCrmDealByIds(para){ return request({ url: base+'/crm/deal/rmbyids', method:'post', data: para }); }
export function queryBizSaCrmDealLines(id){ return request({ url: base+'/crm/deal/qlines/'+id, method:'get' }); }
export function saveBizSaCrmDealFull(para){ return request({ url: base+'/crm/deal/savefull', method:'post', data: para }); }
/** @deprecated 合同提交已改走 StartBind（CrmDealStartDialog）；保留以免其它调用方断裂 */
export function submitCrmForm(formCode, billId){ return request({ url: '/api/CrmForm/submit', method:'post', data: { formCode, billId } }); }
