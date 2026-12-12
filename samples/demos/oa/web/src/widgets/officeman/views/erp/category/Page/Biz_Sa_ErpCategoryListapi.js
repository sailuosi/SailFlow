import request from '@/utils/requestAPI6.js';

const base = '/biz/saerpcategorylist';

export function loadPageInit(para) {
  return request({ url: base + '/init', method: 'post', data: para || {} });
}

export function queryBizSaErpCategorylist(para) {
  return request({ url: base + '/erp/category/qlist', method: 'post', data: para || {} });
}

export function queryBizSaErpCategoryById(id) {
  return request({ url: base + '/erp/category/qone/' + id, method: 'get' });
}

export function saveBizSaErpCategoryList(para) {
  return request({ url: base + '/erp/category/save', method: 'post', data: para });
}

export function removeBizSaErpCategoryByIds(para) {
  return request({ url: base + '/erp/category/rmbyids', method: 'post', data: para });
}
