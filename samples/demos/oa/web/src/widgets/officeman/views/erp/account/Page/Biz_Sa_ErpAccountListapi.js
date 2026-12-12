import request from '@/utils/requestAPI6.js';

const base = '/biz/saerpaccountlist';

export function loadPageInit(para) {
  return request({ url: base + '/init', method: 'post', data: para || {} });
}

export function queryBizSaErpAccountlist(para) {
  return request({ url: base + '/erp/account/qlist', method: 'post', data: para || {} });
}

export function queryBizSaErpAccountById(id) {
  return request({ url: base + '/erp/account/qone/' + id, method: 'get' });
}

export function saveBizSaErpAccountList(para) {
  return request({ url: base + '/erp/account/save', method: 'post', data: para });
}

export function removeBizSaErpAccountByIds(para) {
  return request({ url: base + '/erp/account/rmbyids', method: 'post', data: para });
}
