import request from '@/utils/requestAPI6.js';

const base = '/biz/saerpwarehouselist';

export function loadPageInit(para) {
  return request({ url: base + '/init', method: 'post', data: para || {} });
}

export function queryBizSaErpWarehouselist(para) {
  return request({ url: base + '/erp/warehouse/qlist', method: 'post', data: para || {} });
}

export function queryBizSaErpWarehouseById(id) {
  return request({ url: base + '/erp/warehouse/qone/' + id, method: 'get' });
}

export function saveBizSaErpWarehouseList(para) {
  return request({ url: base + '/erp/warehouse/save', method: 'post', data: para });
}

export function removeBizSaErpWarehouseByIds(para) {
  return request({ url: base + '/erp/warehouse/rmbyids', method: 'post', data: para });
}
