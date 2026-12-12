import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmcontactlist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryBizSaCrmContactlist(para){ return request({ url: base+'/crm/contact/qlist', method:'post', data: para||{} }); }
export function queryBizSaCrmContactById(id){ return request({ url: base+'/crm/contact/qone/'+id, method:'get' }); }
export function saveBizSaCrmContactList(para){ return request({ url: base+'/crm/contact/save', method:'post', data: para }); }
export function removeBizSaCrmContactByIds(para){ return request({ url: base+'/crm/contact/rmbyids', method:'post', data: para }); }
