import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpstocklist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryBizSaErpStocklist(para){ return request({ url: base+'/erp/stock/qlist', method:'post', data: para||{} }); }
