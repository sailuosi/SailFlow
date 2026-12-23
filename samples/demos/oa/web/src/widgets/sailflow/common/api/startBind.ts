/** 业务发起绑定 · api/WfStartBind/*（配置 CRUD + 业务 ListForBiz/Resolve/Start） */
import request from '@/utils/requestAPI6.js';

export type StartBindRow = {
  Id?: string;
  BizKey?: string;
  ProcessKey?: string;
  SortNo?: number;
  OrgId?: string;
  MatchQuery?: string;
  Alias?: string;
  Enabled?: number;
  DefaultStartParams?: string;
  Tip?: string;
  Description?: string;
  Remark?: string;
  UpdatedAt?: string;
};

export type StartBindCandidate = StartBindRow & {
  ProcessId?: string;
  Version?: string;
  ProcessName?: string;
  Resolvable?: boolean;
};

export type StartBindBizQuery = {
  BizKey: string;
  OrgId?: string;
  ContextQuery?: string;
  Context?: Record<string, string>;
  ProcessKey?: string;
  BindId?: string;
  BizPk?: string;
  AppInstanceCode?: string;
  Conditions?: Record<string, string>;
  StartUnitId?: string;
  StartUnitCode?: string;
  StartUnitName?: string;
  Hurry?: number;
  Tips?: string;
  RowPara?: string;
  NextActivityPerformers?: Record<
    string,
    Array<{
      UserId?: string;
      UserName?: string;
      Weight?: number;
      GroupId?: string;
      GroupRole?: string;
      UnitId?: string;
      UnitCode?: string;
      UnitName?: string;
      AssigneeRole?: number;
    }>
  >;
  NextPerformerType?: number;
};

export function listStartBinds(data?: {
  BizKey?: string;
  OrgId?: string;
  EnabledOnly?: boolean;
}) {
  return request({
    url: '/api/WfStartBind/List',
    method: 'post',
    data: data || {}
  });
}

export function saveStartBind(data: StartBindRow) {
  return request({
    url: '/api/WfStartBind/Save',
    method: 'post',
    data
  });
}

export function deleteStartBinds(ids: string[]) {
  return request({
    url: '/api/WfStartBind/Delete',
    method: 'post',
    data: { Ids: ids }
  });
}

export function listStartBindForBiz(data: StartBindBizQuery) {
  return request({
    url: '/api/WfStartBind/ListForBiz',
    method: 'post',
    data
  });
}

export function resolveStartBind(data: StartBindBizQuery) {
  return request({
    url: '/api/WfStartBind/Resolve',
    method: 'post',
    data
  });
}

export function startByBind(data: StartBindBizQuery) {
  return request({
    url: '/api/WfStartBind/Start',
    method: 'post',
    data
  });
}
