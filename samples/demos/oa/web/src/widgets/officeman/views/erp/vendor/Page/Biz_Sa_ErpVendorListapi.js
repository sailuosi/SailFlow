import request from '@/utils/requestAPI6.js';

const base = '/biz/saerpvendorlist';

export function loadPageInit(para) {
  return request({ url: base + '/init', method: 'post', data: para || {} });
}

export function queryBizSaErpVendorlist(para) {
  return request({ url: base + '/erp/vendor/qlist', method: 'post', data: para || {} });
}

export function queryBizSaErpVendorById(id) {
  return request({ url: base + '/erp/vendor/qone/' + id, method: 'get' });
}

export function saveBizSaErpVendorList(para) {
  return request({ url: base + '/erp/vendor/save', method: 'post', data: para });
}

export function removeBizSaErpVendorByIds(para) {
  return request({ url: base + '/erp/vendor/rmbyids', method: 'post', data: para });
}
