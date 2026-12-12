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
