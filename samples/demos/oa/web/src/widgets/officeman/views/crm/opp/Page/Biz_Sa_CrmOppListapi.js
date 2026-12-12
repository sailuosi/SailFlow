import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmopplist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryBizSaCrmOpplist(para){ return request({ url: base+'/crm/opp/qlist', method:'post', data: para||{} }); }
export function queryBizSaCrmOppById(id){ return request({ url: base+'/crm/opp/qone/'+id, method:'get' }); }
export function saveBizSaCrmOppList(para){ return request({ url: base+'/crm/opp/save', method:'post', data: para }); }
export function removeBizSaCrmOppByIds(para){ return request({ url: base+'/crm/opp/rmbyids', method:'post', data: para }); }
