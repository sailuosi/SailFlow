/** W-F1/W-F4：BizChannel → 默认展示目标（按端；与后端 SailFormBindResolver 对齐） */

export type FormViewType = 'component' | 'route' | 'url' | 'native' | 'none';

export type BizFormRegistryEntry = {
  viewType: FormViewType;
  view: string;
  /** 业务主键 prop */
  bizPkProp: string;
  /** 可编辑 prop；无则不传 */
  editableProp?: string;
  /** 端覆盖（稀疏） */
  clients?: Partial<Record<'default' | 'pc' | 'app' | 'pad' | string, BizFormRegistryEntry>>;
};

const exact: Record<string, BizFormRegistryEntry> = {
  timeoff: {
    viewType: 'component',
    view: 'widgets/sailflow/common/views/mine/oa/Page/Biz_Sa_TimeOffHandle.vue',
    bizPkProp: 'timeOffId',
    editableProp: 'editable',
    clients: {
      app: {
        viewType: 'route',
        view: '/m/timeoff/detail?id={bizPk}&pi={pi}&taskId={taskId}',
        bizPkProp: 'timeOffId',
        editableProp: 'editable'
      }
    }
  },
  sailleave: {
    viewType: 'component',
    view: 'widgets/sailflow/common/views/mine/demo/Page/Biz_Sail_LeaveHandle.vue',
    bizPkProp: 'leaveId',
    editableProp: 'editable'
  },
  crmdeal: {
    viewType: 'component',
    view: 'widgets/officeman/views/crm/deal/Page/Biz_Sa_CrmDealHandle.vue',
    bizPkProp: 'dealId'
  },
  crmreceipt: {
    viewType: 'component',
    view: 'widgets/officeman/views/crm/receipt/Page/Biz_Sa_CrmReceiptHandle.vue',
    bizPkProp: 'receiptId'
  }
};

const erpEntry: BizFormRegistryEntry = {
  viewType: 'component',
  view: 'widgets/officeman/views/erp/bill/Page/Biz_Sa_ErpBillHandle.vue',
  bizPkProp: 'billId'
};

function clientChain(client: string): string[] {
  const c = String(client || 'pc')
    .trim()
    .toLowerCase();
  if (c === 'pad' || c === 'tablet') return ['pad', 'pc', 'default'];
  if (c === 'app' || c === 'mobile' || c === 'phone') return ['app', 'default'];
  if (c === 'pc') return ['pc', 'default'];
  return [c, 'default'];
}

function pickClientSlice(
  entry: BizFormRegistryEntry,
  client: string
): BizFormRegistryEntry {
  const clients = entry.clients;
  if (!clients) return entry;
  for (const key of clientChain(client)) {
    const slice = clients[key];
    if (!slice) continue;
    return {
      viewType: slice.viewType || entry.viewType,
      view: slice.view || entry.view,
      bizPkProp: slice.bizPkProp || entry.bizPkProp,
      editableProp: slice.editableProp ?? entry.editableProp
    };
  }
  return entry;
}

export function lookupBizFormRegistry(
  bizChannel?: string | null,
  client: string = 'pc'
): BizFormRegistryEntry | null {
  const key = String(bizChannel || '')
    .trim()
    .toLowerCase();
  if (!key) return null;
  let entry: BizFormRegistryEntry | null = null;
  if (exact[key]) entry = exact[key];
  else if (key.startsWith('erp')) entry = erpEntry;
  if (!entry) return null;
  return pickClientSlice(entry, client);
}
