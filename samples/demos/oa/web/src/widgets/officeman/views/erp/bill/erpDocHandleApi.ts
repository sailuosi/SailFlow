/** 按 FormCode / BizChannel 解析 Biz_Sa_Erp* qone/qlines（弃用 erp_bill 薄表） */

type DocLoader = {
  qone: (id: string) => Promise<unknown>;
  qlines: (id: string) => Promise<unknown>;
  title: string;
};

const loaders: Record<string, () => Promise<DocLoader>> = {
  erppo: async () => {
    const m = await import('../po/Page/Biz_Sa_ErpPoListapi.js');
    return { qone: m.queryBizSaErpPoById, qlines: m.queryBizSaErpPoLines, title: '采购订单' };
  },
  erppin: async () => {
    const m = await import('../pin/Page/Biz_Sa_ErpPinListapi.js');
    return { qone: m.queryBizSaErpPinById, qlines: m.queryBizSaErpPinLines, title: '采购入库' };
  },
  erppr: async () => {
    const m = await import('../prt/Page/Biz_Sa_ErpPrtListapi.js');
    return { qone: m.queryBizSaErpPrtById, qlines: m.queryBizSaErpPrtLines, title: '采购退货' };
  },
  erpso: async () => {
    const m = await import('../so/Page/Biz_Sa_ErpSoListapi.js');
    return { qone: m.queryBizSaErpSoById, qlines: m.queryBizSaErpSoLines, title: '销售订单' };
  },
  erpsout: async () => {
    const m = await import('../sout/Page/Biz_Sa_ErpSoutListapi.js');
    return { qone: m.queryBizSaErpSoutById, qlines: m.queryBizSaErpSoutLines, title: '销售出库' };
  },
  erpsr: async () => {
    const m = await import('../srt/Page/Biz_Sa_ErpSrtListapi.js');
    return { qone: m.queryBizSaErpSrtById, qlines: m.queryBizSaErpSrtLines, title: '销售退货' };
  },
  erpxin: async () => {
    const m = await import('../xin/Page/Biz_Sa_ErpXinListapi.js');
    return { qone: m.queryBizSaErpXinById, qlines: m.queryBizSaErpXinLines, title: '其它入库' };
  },
  erpxout: async () => {
    const m = await import('../xout/Page/Biz_Sa_ErpXoutListapi.js');
    return { qone: m.queryBizSaErpXoutById, qlines: m.queryBizSaErpXoutLines, title: '其它出库' };
  },
  erpmove: async () => {
    const m = await import('../xmove/Page/Biz_Sa_ErpXmoveListapi.js');
    return { qone: m.queryBizSaErpXmoveById, qlines: m.queryBizSaErpXmoveLines, title: '调拨' };
  },
  erpcheck: async () => {
    const m = await import('../xcheck/Page/Biz_Sa_ErpXcheckListapi.js');
    return { qone: m.queryBizSaErpXcheckById, qlines: m.queryBizSaErpXcheckLines, title: '盘点' };
  },
  erppay: async () => {
    const m = await import('../pay/Page/Biz_Sa_ErpPayListapi.js');
    return { qone: m.queryBizSaErpPayById, qlines: m.queryBizSaErpPayLines, title: '付款单' };
  },
  erpcollect: async () => {
    const m = await import('../collect/Page/Biz_Sa_ErpCollectListapi.js');
    return { qone: m.queryBizSaErpCollectById, qlines: m.queryBizSaErpCollectLines, title: '收款单' };
  }
};

export async function resolveErpDocLoader(bizChannel?: string | null): Promise<DocLoader | null> {
  const key = String(bizChannel || '')
    .trim()
    .toLowerCase();
  if (!key) return null;
  const factory = loaders[key];
  if (!factory) return null;
  return factory();
}

export function unwrapBizEntity(res: unknown): Record<string, unknown> | null {
  if (!res || typeof res !== 'object') return null;
  const o = res as Record<string, unknown>;
  if (o.Status === -1 || o.status === -1) return null;
  const e = o.Entity ?? o.entity ?? o.Data ?? o.data;
  if (e && typeof e === 'object' && !Array.isArray(e)) return e as Record<string, unknown>;
  if (!('Status' in o) && !('status' in o)) return o as Record<string, unknown>;
  return null;
}

export function unwrapBizList(res: unknown): Record<string, unknown>[] {
  if (Array.isArray(res)) return res as Record<string, unknown>[];
  if (!res || typeof res !== 'object') return [];
  const o = res as Record<string, unknown>;
  const e = o.Entity ?? o.entity ?? o.Records ?? o.records ?? o.Items ?? o.items;
  return Array.isArray(e) ? (e as Record<string, unknown>[]) : [];
}
