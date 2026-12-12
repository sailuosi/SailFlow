import request from '@/utils/requestAPI6.js';

const base = '/biz/saerpproductlist';

export function loadPageInit(para) {
  return request({ url: base + '/init', method: 'post', data: para || {} });
}

export function queryBizSaErpProductlist(para) {
  return request({ url: base + '/erp/product/qlist', method: 'post', data: para || {} });
}

export function queryBizSaErpProductById(id) {
  return request({ url: base + '/erp/product/qone/' + id, method: 'get' });
}

export function saveBizSaErpProductList(para) {
  return request({ url: base + '/erp/product/save', method: 'post', data: para });
}

export function removeBizSaErpProductByIds(para) {
  return request({ url: base + '/erp/product/rmbyids', method: 'post', data: para });
}
