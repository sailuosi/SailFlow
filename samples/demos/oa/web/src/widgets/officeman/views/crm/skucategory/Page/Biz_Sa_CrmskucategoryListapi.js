import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmskucategorylist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryList(para){ return request({ url: base+'/crm/skucategory/qlist', method:'post', data: para||{} }); }
export function queryById(id){ return request({ url: base+'/crm/skucategory/qone/'+id, method:'get' }); }
export function saveList(para){ return request({ url: base+'/crm/skucategory/save', method:'post', data: para }); }
export function removeByIds(para){ return request({ url: base+'/crm/skucategory/rmbyids', method:'post', data: para }); }
