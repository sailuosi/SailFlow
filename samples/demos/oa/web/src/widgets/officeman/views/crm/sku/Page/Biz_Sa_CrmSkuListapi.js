import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmskulist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryBizSaCrmSkulist(para){ return request({ url: base+'/crm/sku/qlist', method:'post', data: para||{} }); }
export function queryBizSaCrmSkuById(id){ return request({ url: base+'/crm/sku/qone/'+id, method:'get' }); }
export function saveBizSaCrmSkuList(para){ return request({ url: base+'/crm/sku/save', method:'post', data: para }); }
export function removeBizSaCrmSkuByIds(para){ return request({ url: base+'/crm/sku/rmbyids', method:'post', data: para }); }
