import request from '@/utils/requestAPI6.js';

function asList(res) {
  return Array.isArray(res) ? res : (res?.data || res?.Data || []);
}

export function loadErpProductSelector() {
  return request({ url: '/biz/saerpproductlist/simplelist', method: 'post', data: {} }).then(asList);
}
export function loadErpVendorSelector() {
  return request({ url: '/biz/saerpvendorlist/simplelist', method: 'post', data: {} }).then(asList);
}
export function loadErpCustomerSelector() {
  return request({ url: '/biz/saerpcustomerlist/simplelist', method: 'post', data: {} }).then(asList);
}
export function loadErpWarehouseSelector() {
  return request({ url: '/biz/saerpwarehouselist/simplelist', method: 'post', data: {} }).then(asList);
}
export function loadErpAccountSelector() {
  return request({ url: '/biz/saerpaccountlist/simplelist', method: 'post', data: {} }).then(asList);
}
export function loadErpCategorySelector() {
  return request({ url: '/biz/saerpcategorylist/simplelist', method: 'post', data: {} }).then(asList);
}
export function loadErpUnitSelector() {
  return request({ url: '/biz/saerpunitlist/simplelist', method: 'post', data: {} }).then(asList);
}

export function loadErpPoEnableIn(para) {
  return request({ url: '/biz/saerppolist/erp/po/enablein', method: 'post', data: para || {} }).then(res => {
    return res?.Records || res?.Items || res?.records || asList(res);
  });
}
export function loadErpSoEnableOut(para) {
  return request({ url: '/biz/saersolist/erp/so/enableout', method: 'post', data: para || {} }).then(res => {
    return res?.Records || res?.Items || res?.records || asList(res);
  });
}
