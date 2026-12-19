import { handleTree } from '@/ui/common/vclist/tool.js'

export const CRM_SKU_CATEGORY_OID = 'Sa_CrmSkuCategoryOID'

export function nid(v) {
  return v == null || v === '' ? '' : String(v).toLowerCase()
}

export function normalizeCategoryNode(r) {
  if (!r || typeof r !== 'object') return r
  const row = { ...r }
  row.Sa_CrmSkuCategoryOID = nid(row.Sa_CrmSkuCategoryOID ?? row.sa_CrmSkuCategoryOID) || null
  row.ParentOID = nid(row.ParentOID ?? row.parentOID) || null
  row.CategoryName = row.CategoryName ?? row.categoryName ?? ''
  row.ParentName = row.ParentName ?? row.parentName ?? ''
  delete row.children
  delete row.Children
  return row
}

export function buildCategoryTree(rows) {
  return handleTree((rows || []).map(normalizeCategoryNode), CRM_SKU_CATEGORY_OID, 'ParentOID')
}

export function findCategoryNode(nodes, oid) {
  const id = nid(oid)
  if (!id) return null
  const stack = [...(nodes || [])]
  while (stack.length) {
    const n = stack.pop()
    if (nid(n?.[CRM_SKU_CATEGORY_OID]) === id) return n
    if (n?.children?.length) stack.push(...n.children)
  }
  return null
}

export function cloneCategoryRow(row) {
  if (!row) return {}
  const copy = { ...row }
  delete copy.children
  delete copy.Children
  return copy
}

export function newCategoryOid() {
  if (typeof crypto !== 'undefined' && crypto.randomUUID) return crypto.randomUUID()
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, c => {
    const n = Math.random() * 16 | 0
    return (c === 'x' ? n : (n & 0x3 | 0x8)).toString(16)
  })
}
