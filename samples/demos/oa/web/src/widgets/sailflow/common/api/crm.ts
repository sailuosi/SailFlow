import request from '@/utils/requestAPI6.js';

/** StartBind Kit 启流后回写合同状态（不二次 Start） */
export function afterDealStartBind(data: {
  dealId: string;
  processInstanceId: string;
  processId?: string;
  processCode?: string;
  version?: string;
}) {
  return request({
    url: '/api/CrmForm/afterStartBind',
    method: 'post',
    data: {
      formCode: 'CrmDeal',
      billId: data.dealId,
      processInstanceId: data.processInstanceId,
      processId: data.processId,
      processCode: data.processCode,
      processKey: data.processCode,
      version: data.version
    }
  });
}

/** StartBind Kit 启流后回写回款状态（不二次 Start） */
export function afterReceiptStartBind(data: {
  receiptId: string;
  processInstanceId: string;
  processId?: string;
  processCode?: string;
  version?: string;
}) {
  return request({
    url: '/api/CrmForm/afterStartBind',
    method: 'post',
    data: {
      formCode: 'CrmReceipt',
      billId: data.receiptId,
      processInstanceId: data.processInstanceId,
      processId: data.processId,
      processCode: data.processCode,
      processKey: data.processCode,
      version: data.version
    }
  });
}

export const PAY_WAYS = [
  { value: 1, label: '现金' },
  { value: 2, label: '转账' },
  { value: 3, label: '支票' },
  { value: 4, label: '其它' }
];

export function payWayLabel(way?: number) {
  return PAY_WAYS.find((x) => x.value === Number(way))?.label || String(way ?? '');
}
