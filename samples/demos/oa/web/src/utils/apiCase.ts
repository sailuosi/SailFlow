/**
 * API JSON 字段大小写兼容（PropertyNamingPolicy=null 后后端多为 PascalCase）。
 */

export function pickField<T = unknown>(obj: Record<string, any> | null | undefined, ...keys: string[]): T | undefined {
  if (!obj) return undefined;
  for (const k of keys) {
    if (obj[k] !== undefined && obj[k] !== null) return obj[k] as T;
  }
  return undefined;
}

/** 分页列表统一取行数组 */
export function pickPagedRows(res: any): any[] {
  if (!res) return [];
  if (Array.isArray(res)) return res;
  return (
    pickField<any[]>(res, 'Records', 'Items', 'records', 'items', 'Entity', 'entity', 'Data', 'data') || []
  );
}

/** 分页总数 */
export function pickPagedTotal(res: any): number {
  if (!res) return 0;
  const n = pickField<number>(res, 'Total', 'total', 'Count', 'count');
  return Number(n ?? 0);
}

/** Auth user-info → 前端 store 约定的 camelCase */
export function normalizeUserInfo(raw: any): Api.Auth.UserInfo {
  const info = raw || {};
  return {
    userId: String(pickField(info, 'userId', 'UserId') ?? ''),
    account: String(pickField(info, 'account', 'Account') ?? ''),
    userName: String(pickField(info, 'userName', 'UserName') ?? ''),
    avatar: (pickField<string>(info, 'avatar', 'Avatar') as string) || '',
    signature: (pickField<string>(info, 'signature', 'Signature') as string) || '',
    roles: (pickField<string[]>(info, 'roles', 'Roles') as string[]) || [],
    buttons: (pickField<string[]>(info, 'buttons', 'Buttons') as string[]) || [],
    appVersion: (pickField<string>(info, 'appVersion', 'AppVersion') as string) || '',
    updateNotes: (pickField<string>(info, 'updateNotes', 'UpdateNotes') as string) || '',
    updateTip: (pickField<string>(info, 'updateTip', 'UpdateTip') as string) || ''
  };
}

/** Login / refresh token */
export function normalizeLoginToken(raw: any): Api.Auth.LoginToken {
  const row = raw || {};
  return {
    token: String(pickField(row, 'token', 'Token') ?? ''),
    refreshToken: String(pickField(row, 'refreshToken', 'RefreshToken') ?? '')
  };
}

/** Captcha */
export function normalizeCaptcha(raw: any): Api.Auth.CaptchaInfo {
  const row = raw || {};
  return {
    captchaId: String(pickField(row, 'captchaId', 'CaptchaId') ?? ''),
    captchaImage: String(pickField(row, 'captchaImage', 'CaptchaImage') ?? '')
  };
}

function guidOrNull(v: unknown): string | null {
  if (v == null || v === '') return null;
  return String(v);
}

/**
 * 管理端菜单树节点：后端 PropertyNamingPolicy=null → PascalCase（Children/Title…），
 * 页面 TableData / 级联统一要 camelCase children。
 */
export function normalizeManageMenuNode(raw: any): Api.SystemManage.Menu {
  const r = raw || {};
  const kids = pickField<any[]>(r, 'children', 'Children') || [];
  return {
    id: String(pickField(r, 'id', 'Id') ?? ''),
    pid: guidOrNull(pickField(r, 'pid', 'Pid')),
    name: String(pickField(r, 'name', 'Name') ?? ''),
    title: String(pickField(r, 'title', 'Title') ?? ''),
    path: (pickField<string | null>(r, 'path', 'Path') as string | null) ?? null,
    component: (pickField<string | null>(r, 'component', 'Component') as string | null) ?? null,
    icon: (pickField<string | null>(r, 'icon', 'Icon') as string | null) ?? null,
    type: Number(pickField(r, 'type', 'Type') ?? 0),
    orderNo: Number(pickField(r, 'orderNo', 'OrderNo') ?? 0),
    permission: (pickField<string | null>(r, 'permission', 'Permission') as string | null) ?? null,
    isHide: Boolean(pickField(r, 'isHide', 'IsHide') ?? false),
    createTime: String(pickField(r, 'createTime', 'CreateTime') ?? ''),
    menuCode: (pickField<string | null>(r, 'menuCode', 'MenuCode') as string | null) ?? null,
    menuType: (pickField<string | null>(r, 'menuType', 'MenuType') as string | null) ?? null,
    redirect: (pickField<string | null>(r, 'redirect', 'Redirect') as string | null) ?? null,
    outLink: (pickField<string | null>(r, 'outLink', 'OutLink') as string | null) ?? null,
    isIframe: Boolean(pickField(r, 'isIframe', 'IsIframe') ?? false),
    isKeepAlive: Boolean(pickField(r, 'isKeepAlive', 'IsKeepAlive') ?? true),
    isAffix: Boolean(pickField(r, 'isAffix', 'IsAffix') ?? false),
    status: Number(pickField(r, 'status', 'Status') ?? 1),
    remark: (pickField<string | null>(r, 'remark', 'Remark') as string | null) ?? null,
    extPara: (pickField<string | null>(r, 'extPara', 'ExtPara') as string | null) ?? null,
    menuTheme: (pickField<string | null>(r, 'menuTheme', 'MenuTheme') as string | null) ?? null,
    isApp: Boolean(pickField(r, 'isApp', 'IsApp') ?? false),
    children: kids.map(normalizeManageMenuNode)
  };
}

export function normalizeManageMenuTree(list: any): Api.SystemManage.Menu[] {
  if (!Array.isArray(list)) return [];
  return list.map(normalizeManageMenuNode);
}

/** 管理端组织树：同菜单，兼容 Children / Name / OrderNo */
export function normalizeManageOrgNode(raw: any): Api.SystemManage.Org {
  const r = raw || {};
  const kids = pickField<any[]>(r, 'children', 'Children') || [];
  return {
    id: String(pickField(r, 'id', 'Id') ?? ''),
    pid: guidOrNull(pickField(r, 'pid', 'Pid')),
    name: String(pickField(r, 'name', 'Name') ?? ''),
    code: (pickField<string | null>(r, 'code', 'Code') as string | null) ?? null,
    classCode: (pickField<string | null>(r, 'classCode', 'ClassCode') as string | null) ?? null,
    orderNo: Number(pickField(r, 'orderNo', 'OrderNo') ?? 0),
    createTime: String(pickField(r, 'createTime', 'CreateTime') ?? ''),
    children: kids.map(normalizeManageOrgNode)
  };
}

export function normalizeManageOrgTree(list: any): Api.SystemManage.Org[] {
  if (!Array.isArray(list)) return [];
  return list.map(normalizeManageOrgNode);
}
