/** OA 外部邮箱 */
import request from '@/utils/requestAPI6.js';

const base = '/api/OaExternalMail';

function post(action: string, data?: unknown) {
  return request({ url: `${base}/${action}`, method: 'post', data });
}

export const listAccounts = () => post('ListAccounts');
export const saveAccount = (body: Record<string, unknown>) => post('SaveAccount', body);
export const deleteAccount = (body: { id?: string; accountId?: string }) => post('DeleteAccount', body);
export const getDefaultAccountId = () => post('GetDefaultAccountId');
export const fetchMail = (body: { accountId: string }) => post('Fetch', body);
export type ExtMailListQuery = {
  accountId: string;
  pageIndex?: number;
  pageSize?: number;
  unreadOnly?: boolean;
  keyword?: string;
  folder?: string;
};

export const listInbox = (body: ExtMailListQuery) => post('ListInbox', body);
export const listOutbox = (body: ExtMailListQuery) => post('ListOutbox', body);
export const listDraft = (body: ExtMailListQuery) => post('ListDraft', body);
export const listTrash = (body: ExtMailListQuery) => post('ListTrash', body);
export const folderStats = (body: { accountId: string }) => post('FolderStats', body);
export const markAllRead = (body: { accountId: string; folder?: string }) => post('MarkAllRead', body);
export const moveTo = (body: { accountId: string; id?: string; ids?: string[]; target: string }) =>
  post('MoveTo', body);
export const queryAttach = (body: ExtMailListQuery) => post('QueryAttach', body);
export const showMail = (body: { id: string }) => post('Show', body);
export const sendMail = (body: Record<string, unknown>) => post('Send', body);
export const replyMail = (body: Record<string, unknown>) => post('Reply', body);
export const saveDraft = (body: Record<string, unknown>) => post('SaveDraft', body);
export const setReaded = (body: { id: string; isRead?: number }) => post('SetReaded', body);
export const toTrash = (body: { id: string }) => post('ToTrash', body);
export const restoreMail = (body: { id: string }) => post('Restore', body);
export const purgeMail = (body: { id: string }) => post('Purge', body);
export const listRecent = () => post('ListRecent');
export const deleteRecent = (body: { id: string }) => post('DeleteRecent', body);
