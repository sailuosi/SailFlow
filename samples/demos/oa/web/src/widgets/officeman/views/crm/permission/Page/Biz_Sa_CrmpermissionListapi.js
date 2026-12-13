import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmpermissionlist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryList(para){ return request({ url: base+'/crm/permission/qlist', method:'post', data: para||{} }); }
export function queryById(id){ return request({ url: base+'/crm/permission/qone/'+id, method:'get' }); }
export function saveList(para){ return request({ url: base+'/crm/permission/save', method:'post', data: para }); }
export function removeByIds(para){ return request({ url: base+'/crm/permission/rmbyids', method:'post', data: para }); }
