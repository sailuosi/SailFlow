/** W-F1：BizChannel → 默认展示目标（与后端 SailFormBindResolver 对齐） */

export type FormViewType = 'component' | 'route' | 'url' | 'native' | 'none';

export type BizFormRegistryEntry = {
  viewType: FormViewType;
  view: string;
  /** BizPanel 业务主键 prop */
  bizPkProp: string;
  /** 可编辑 prop；无则不传 */
  editableProp?: string;
};

const HANDLE = 'widgets/sailflow/common/components/handle/';

const exact: Record<string, BizFormRegistryEntry> = {
  timeoff: {
    viewType: 'component',
    view: `${HANDLE}TimeOffBizPanel.vue`,
    bizPkProp: 'timeOffId',
    editableProp: 'editable'
  },
  sailleave: {
    viewType: 'component',
    view: `${HANDLE}SailLeaveBizPanel.vue`,
    bizPkProp: 'leaveId',
    editableProp: 'editable'
  },
  crmdeal: {
    viewType: 'component',
    view: `${HANDLE}CrmDealBizPanel.vue`,
    bizPkProp: 'dealId'
  },
  crmreceipt: {
    viewType: 'component',
    view: `${HANDLE}CrmReceiptBizPanel.vue`,
    bizPkProp: 'receiptId'
  }
};

const erpEntry: BizFormRegistryEntry = {
  viewType: 'component',
  view: `${HANDLE}ErpBillBizPanel.vue`,
  bizPkProp: 'billId'
};

export function lookupBizFormRegistry(bizChannel?: string | null): BizFormRegistryEntry | null {
  const key = String(bizChannel || '')
    .trim()
    .toLowerCase();
  if (!key) return null;
  if (exact[key]) return exact[key];
  if (key.startsWith('erp')) return erpEntry;
  return null;
}
