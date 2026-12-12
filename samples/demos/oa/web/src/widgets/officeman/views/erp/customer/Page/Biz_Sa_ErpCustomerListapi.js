import request from '@/utils/requestAPI6.js';

const base = '/biz/saerpcustomerlist';

export function loadPageInit(para) {
  return request({ url: base + '/init', method: 'post', data: para || {} });
}

export function queryBizSaErpCustomerlist(para) {
  return request({ url: base + '/erp/customer/qlist', method: 'post', data: para || {} });
}

export function queryBizSaErpCustomerById(id) {
  return request({ url: base + '/erp/customer/qone/' + id, method: 'get' });
}

export function saveBizSaErpCustomerList(para) {
  return request({ url: base + '/erp/customer/save', method: 'post', data: para });
}

export function removeBizSaErpCustomerByIds(para) {
  return request({ url: base + '/erp/customer/rmbyids', method: 'post', data: para });
}
