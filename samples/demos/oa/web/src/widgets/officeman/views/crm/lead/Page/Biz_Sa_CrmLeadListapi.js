import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmleadlist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryBizSaCrmLeadlist(para){ return request({ url: base+'/crm/lead/qlist', method:'post', data: para||{} }); }
export function queryBizSaCrmLeadById(id){ return request({ url: base+'/crm/lead/qone/'+id, method:'get' }); }
export function saveBizSaCrmLeadList(para){ return request({ url: base+'/crm/lead/save', method:'post', data: para }); }
export function removeBizSaCrmLeadByIds(para){ return request({ url: base+'/crm/lead/rmbyids', method:'post', data: para }); }
export function convertLead(para){ return request({ url: base+'/crm/lead/convert', method:'post', data: para||{} }); }
