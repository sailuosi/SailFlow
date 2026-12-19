import request from '@/utils/requestAPI6.js';
import type { StartBindCandidate } from '@sail/api/startBind';

type BindPayload = {
  bizPk: string;
  processInstanceId: string;
  bind: StartBindCandidate;
};

export function afterTimeOffStartBind(payload: BindPayload) {
  return request({
    url: '/api/TimeOff/AfterStartBind',
    method: 'post',
    data: {
      billId: payload.bizPk,
      processInstanceId: payload.processInstanceId,
      processId: payload.bind.ProcessId,
      processCode: payload.bind.ProcessKey,
      processKey: payload.bind.ProcessKey,
      version: payload.bind.Version
    }
  });
}

export function afterErpStartBind(formCode: string, payload: BindPayload) {
  return request({
    url: '/api/ErpForm/afterStartBind',
    method: 'post',
    data: {
      formCode,
      billId: payload.bizPk,
      processInstanceId: payload.processInstanceId,
      processId: payload.bind.ProcessId,
      processCode: payload.bind.ProcessKey,
      processKey: payload.bind.ProcessKey,
      version: payload.bind.Version
    }
  });
}

export function afterPermRequestStartBind(payload: BindPayload) {
  return request({
    url: '/api/oa-access/perm-requests/afterStartBind',
    method: 'post',
    data: {
      billId: payload.bizPk,
      processInstanceId: payload.processInstanceId,
      processId: payload.bind.ProcessId,
      processCode: payload.bind.ProcessKey,
      processKey: payload.bind.ProcessKey,
      version: payload.bind.Version
    }
  });
}

export function canSubmitBill(row?: Record<string, unknown> | null) {
  if (!row) return false;
  const status = Number(row.DocStatus ?? row.docStatus ?? 0);
  if (status === 30) return true;
  if (status !== 0) return false;
  if (Number(row.FlowStarted ?? row.flowStarted ?? 0) === 1) return false;
  const pi = String(row.ProcInstId ?? row.procInstId ?? '').trim();
  return !pi || pi === '00000000-0000-0000-0000-000000000000';
}
