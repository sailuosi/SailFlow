import request from '@/utils/requestAPI6.js';

const base = '/biz/saerpunitlist';

export function loadPageInit(para) {
  return request({ url: base + '/init', method: 'post', data: para || {} });
}

export function queryBizSaErpUnitlist(para) {
  return request({ url: base + '/erp/unit/qlist', method: 'post', data: para || {} });
}

export function queryBizSaErpUnitById(id) {
  return request({ url: base + '/erp/unit/qone/' + id, method: 'get' });
}

export function saveBizSaErpUnitList(para) {
  return request({ url: base + '/erp/unit/save', method: 'post', data: para });
}

export function removeBizSaErpUnitByIds(para) {
  return request({ url: base + '/erp/unit/rmbyids', method: 'post', data: para });
}
