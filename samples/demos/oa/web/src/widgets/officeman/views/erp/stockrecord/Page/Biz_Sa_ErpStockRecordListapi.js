import request from '@/utils/requestAPI6.js';
const base = '/biz/saerpstockrecordlist';
export function queryBizSaErpStockRecordlist(para){ return request({ url: base+'/erp/stockrecord/qlist', method:'post', data: para||{} }); }
