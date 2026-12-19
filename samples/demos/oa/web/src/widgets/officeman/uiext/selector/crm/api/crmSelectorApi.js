import request from '@/utils/requestAPI6.js';

/** 兼容 STJ camelCase 与 PascalCase 实体字段 */
export function normalizeCrmDealRow(r) {
  if (!r || typeof r !== 'object') return r;
  return {
    ...r,
    Sa_CrmDealOID: r.Sa_CrmDealOID ?? r.sa_CrmDealOID ?? null,
    DealNo: r.DealNo ?? r.dealNo ?? '',
    DealName: r.DealName ?? r.dealName ?? '',
    AccountOID: r.AccountOID ?? r.accountOID ?? null,
    AccountName: r.AccountName ?? r.accountName ?? '',
    Amount: r.Amount ?? r.amount ?? null,
    DocStatus: r.DocStatus ?? r.docStatus ?? null,
  };
}

export function normalizeCrmAccountRow(r) {
  if (!r || typeof r !== 'object') return r;
  return {
    ...r,
    Sa_CrmAccountOID: r.Sa_CrmAccountOID ?? r.sa_CrmAccountOID ?? null,
    AccountName: r.AccountName ?? r.accountName ?? '',
    Industry: r.Industry ?? r.industry ?? '',
    OwnerName: r.OwnerName ?? r.ownerName ?? '',
    InPool: r.InPool ?? r.inPool ?? null,
  };
}

/** 合同选择器轻量快搜 */
export function loadCrmDealSelector(para) {
  return request({
    url: '/biz/sacrmdeallist/sh/deal',
    method: 'post',
    data: { keyword: para?.keyword ?? para?.txt ?? '', top: para?.top ?? 50 }
  }).then(res => {
    const list = Array.isArray(res) ? res : (res?.data || res?.Data || []);
    return list.map(normalizeCrmDealRow);
  });
}

export function normalizeCrmSkuCategoryRow(r) {
  if (!r || typeof r !== 'object') return r;
  return {
    ...r,
    Sa_CrmSkuCategoryOID: r.Sa_CrmSkuCategoryOID ?? r.sa_CrmSkuCategoryOID ?? null,
    CategoryName: r.CategoryName ?? r.categoryName ?? '',
    ParentOID: r.ParentOID ?? r.parentOID ?? null,
    ParentName: r.ParentName ?? r.parentName ?? '',
  };
}

/** 客户选择器轻量快搜 */
export function loadCrmAccountSelector(para) {
  return request({
    url: '/biz/sacrmaccountlist/sh/account',
    method: 'post',
    data: { keyword: para?.keyword ?? para?.txt ?? '', top: para?.top ?? 50 }
  }).then(res => {
    const list = Array.isArray(res) ? res : (res?.data || res?.Data || []);
    return list.map(normalizeCrmAccountRow);
  });
}

/** 产品分类选择器轻量快搜 */
export function loadCrmSkuCategorySelector(para) {
  return request({
    url: '/biz/sacrmskucategorylist/sh/skucategory',
    method: 'post',
    data: {
      keyword: para?.keyword ?? para?.txt ?? '',
      top: para?.top ?? 50,
      excludeOid: para?.excludeOid || undefined
    }
  }).then(res => {
    const list = Array.isArray(res) ? res : (res?.data || res?.Data || []);
    return list.map(normalizeCrmSkuCategoryRow);
  });
}
