/** 展开 route/url 模板占位 */

export type FormBindExpandCtx = {
  bizPk?: string;
  pi?: string;
  taskId?: string;
  bizChannel?: string;
  client?: string;
};

export function expandFormBindView(template: string, ctx: FormBindExpandCtx): string {
  let out = String(template || '');
  const map: Record<string, string> = {
    '{bizPk}': String(ctx.bizPk || ''),
    '{pi}': String(ctx.pi || ''),
    '{taskId}': String(ctx.taskId || ''),
    '{bizChannel}': String(ctx.bizChannel || ''),
    '{client}': String(ctx.client || 'pc')
  };
  for (const [k, v] of Object.entries(map)) {
    out = out.split(k).join(v);
  }
  return out;
}
