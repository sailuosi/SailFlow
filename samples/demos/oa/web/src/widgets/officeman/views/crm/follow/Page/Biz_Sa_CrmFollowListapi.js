import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmfollowlist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryBizSaCrmFollowlist(para){ return request({ url: base+'/crm/follow/qlist', method:'post', data: para||{} }); }
export function queryBizSaCrmFollowById(id){ return request({ url: base+'/crm/follow/qone/'+id, method:'get' }); }
export function saveBizSaCrmFollowList(para){ return request({ url: base+'/crm/follow/save', method:'post', data: para }); }
export function removeBizSaCrmFollowByIds(para){ return request({ url: base+'/crm/follow/rmbyids', method:'post', data: para }); }
