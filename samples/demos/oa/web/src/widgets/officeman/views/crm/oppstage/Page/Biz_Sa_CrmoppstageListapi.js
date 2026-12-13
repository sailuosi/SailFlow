import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmoppstagelist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryList(para){ return request({ url: base+'/crm/oppstage/qlist', method:'post', data: para||{} }); }
export function queryById(id){ return request({ url: base+'/crm/oppstage/qone/'+id, method:'get' }); }
export function saveList(para){ return request({ url: base+'/crm/oppstage/save', method:'post', data: para }); }
export function removeByIds(para){ return request({ url: base+'/crm/oppstage/rmbyids', method:'post', data: para }); }
