import { pickField } from '@/utils/apiCase';

export function normalizeMyNotice(raw: any): Api.SystemP1.MyNotice {
  const row = raw || {};
  return {
    id: String(pickField(row, 'id', 'Id') ?? ''),
    title: String(pickField(row, 'title', 'Title') ?? ''),
    content: String(pickField(row, 'content', 'Content') ?? ''),
    type: Number(pickField(row, 'type', 'Type') ?? 2),
    isRead: Boolean(pickField(row, 'isRead', 'IsRead')),
    publishTime: (pickField<string>(row, 'publishTime', 'PublishTime') as string) || null,
    createTime: String(pickField(row, 'createTime', 'CreateTime') ?? ''),
    category: (pickField<string>(row, 'category', 'Category') as string) || 'notice',
    link: (pickField<string>(row, 'link', 'Link') as string) || null
  };
}

export const noticeCategoryLabel: Record<string, string> = {
  notice: '通知',
  todo: '待办',
  copyto: '抄送',
  mention: '提及'
};
