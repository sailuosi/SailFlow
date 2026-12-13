import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmoppstatustypelist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryList(para){ return request({ url: base+'/crm/oppstatustype/qlist', method:'post', data: para||{} }); }
export function queryById(id){ return request({ url: base+'/crm/oppstatustype/qone/'+id, method:'get' }); }
export function saveList(para){ return request({ url: base+'/crm/oppstatustype/save', method:'post', data: para }); }
export function removeByIds(para){ return request({ url: base+'/crm/oppstatustype/rmbyids', method:'post', data: para }); }
