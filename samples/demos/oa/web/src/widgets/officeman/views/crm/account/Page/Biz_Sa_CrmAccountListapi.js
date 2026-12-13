import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmaccountlist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryBizSaCrmAccountlist(para){ return request({ url: base+'/crm/account/qlist', method:'post', data: para||{} }); }
export function queryBizSaCrmAccountById(id){ return request({ url: base+'/crm/account/qone/'+id, method:'get' }); }
export function saveBizSaCrmAccountList(para){ return request({ url: base+'/crm/account/save', method:'post', data: para }); }
export function removeBizSaCrmAccountByIds(para){ return request({ url: base+'/crm/account/rmbyids', method:'post', data: para }); }
export function claimAccount(para){ return request({ url: base+'/crm/account/claim', method:'post', data: para||{} }); }
export function releaseAccount(para){ return request({ url: base+'/crm/account/release', method:'post', data: para||{} }); }
export function lockAccount(para){ return request({ url: base+'/crm/account/lock', method:'post', data: para||{} }); }
export function transferAccount(para){ return request({ url: base+'/crm/account/transfer', method:'post', data: para||{} }); }
