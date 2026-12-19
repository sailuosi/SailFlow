import request from '@/utils/requestAPI6.js';

export type TimeOffRow = {
  ToffId?: string;
  ApplicantId?: string;
  ApplicantName?: string;
  LeaveKind?: number;
  Excuse?: string;
  BeginAt?: string;
  FinishAt?: string;
  SpanDays?: number;
  DocStatus?: number;
  ProcDefId?: string;
  ProcVer?: string;
  ProcInstId?: string;
  FlowNo?: string;
  FlowProgress?: string;
  FlowStarted?: number;
  AppliedAt?: string;
};

export const TIMEOFF_LIST_PATH = '/oa/timeoff';
export const TIMEOFF_CREATE_PATH = '/oa/timeoff/create';
export const TIMEOFF_DETAIL_PATH = '/oa/timeoff/detail';

const kindLabel: Record<number, string> = { 1: '病假', 2: '事假', 3: '婚假' };

export function timeOffKindLabel(kind?: number) {
  return kindLabel[Number(kind)] || String(kind ?? '');
}

export function listTimeOff(data?: { userId?: string }) {
  return request({ url: '/api/TimeOff/List', method: 'post', data: data || {} });
}

export function getTimeOff(id: string) {
  return request({ url: `/api/TimeOff/Get/${id}`, method: 'get' });
}

export function saveTimeOffDraft(data: {
  LeaveKind?: number;
  Excuse?: string;
  BeginAt?: string;
  FinishAt?: string;
}) {
  return request({ url: '/api/TimeOff/SaveDraft', method: 'post', data });
}

export function createTimeOff(data: {
  LeaveKind?: number;
  Excuse?: string;
  BeginAt?: string;
  FinishAt?: string;
  ProcessId?: string;
  Version?: string;
}) {
  return request({ url: '/api/TimeOff/Create', method: 'post', data });
}

export function updateTimeOff(data: {
  Id: string;
  LeaveKind?: number;
  Excuse?: string;
  BeginAt?: string;
  FinishAt?: string;
}) {
  return request({ url: '/api/TimeOff/Update', method: 'post', data });
}
