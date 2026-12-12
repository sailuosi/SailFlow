import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmreceiptplanlist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryBizSaCrmReceiptPlanlist(para){ return request({ url: base+'/crm/plan/qlist', method:'post', data: para||{} }); }
export function queryBizSaCrmReceiptPlanById(id){ return request({ url: base+'/crm/plan/qone/'+id, method:'get' }); }
export function saveBizSaCrmReceiptPlanList(para){ return request({ url: base+'/crm/plan/save', method:'post', data: para }); }
export function removeBizSaCrmReceiptPlanByIds(para){ return request({ url: base+'/crm/plan/rmbyids', method:'post', data: para }); }
