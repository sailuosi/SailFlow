import type { Router } from 'vue-router';
import { resolveFormBind } from '@sail/api/formBind';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { expandFormBindView } from './expandFormBindView';
import { pickResolvedFormBind } from './types';

export type SailTaskRowLike = Record<string, unknown> | null | undefined;

function pick(row: SailTaskRowLike, ...keys: string[]): string {
  if (!row) return '';
  for (const k of keys) {
    const v = row[k];
    if (v != null && String(v).trim()) return String(v).trim();
  }
  return '';
}

function shellLocation(taskId: string, processInstanceId?: string) {
  if (taskId && processInstanceId) {
    return {
      path: `/sail/task/${encodeURIComponent(processInstanceId)}/${encodeURIComponent(taskId)}`
    };
  }
  return {
    path: '/sail/process-detail',
    query: {
      ...(taskId ? { taskId } : {}),
      ...(processInstanceId ? { processInstanceId } : {})
    }
  };
}

export type OpenSailTaskOpts = {
  /** 端键；缺省 pc。可用 app 模拟移动打开。 */
  client?: string;
};

/**
 * W-F3/W-F4：打开待办。viewType=route|url|native → 直达业务地址；否则进办理壳。
 */
export async function openSailTask(
  router: Router,
  row: SailTaskRowLike,
  opts?: OpenSailTaskOpts
): Promise<void> {
  const client = String(opts?.client || pick(row, 'Client', 'client') || 'pc')
    .trim()
    .toLowerCase() || 'pc';
  const taskId = pick(row, 'TaskId', 'taskId', 'Id', 'id');
  const pi = pick(row, 'ProcessInstanceId', 'processInstanceId');
  const processId = pick(row, 'ProcessId', 'processId');
  const version = pick(row, 'Version', 'version') || '1';
  const bizChannel = pick(row, 'BizChannel', 'bizChannel', 'AppName', 'appName');
  const bizPk = pick(row, 'BizPK', 'bizPK', 'AppInstanceId', 'appInstanceId');
  const activityCode = pick(row, 'ActivityCode', 'activityCode');

  if (!processId) {
    await router.push(shellLocation(taskId, pi || undefined));
    return;
  }

  try {
    const data = await resolveFormBind({
      ProcessId: processId,
      Version: version,
      BizChannel: bizChannel || undefined,
      ActivityCode: activityCode || undefined,
      Client: client
    });
    const r = unpackSailResult<Record<string, unknown>>(data);
    const bind = pickResolvedFormBind(r.entity || pickField(data, 'Data', 'data', 'Entity', 'entity'));
    const vt = String(bind?.viewType || '').toLowerCase();
    const view = String(bind?.view || '').trim();

    if (view && (vt === 'route' || vt === 'url' || vt === 'native')) {
      const expanded = expandFormBindView(view, {
        bizPk,
        pi,
        taskId,
        bizChannel,
        client
      });
      if (vt === 'url' && /^https?:\/\//i.test(expanded)) {
        window.open(expanded, '_blank');
        return;
      }
      if (vt === 'native' && expanded && !expanded.startsWith('/')) {
        await router.push({
          name: expanded,
          query: {
            ...(taskId ? { taskId } : {}),
            ...(pi ? { pi, processInstanceId: pi } : {}),
            ...(bizPk ? { id: bizPk } : {})
          }
        });
        return;
      }
      // 应用内路由：支持 path?query
      const qIdx = expanded.indexOf('?');
      if (qIdx >= 0) {
        const path = expanded.slice(0, qIdx);
        const qs = new URLSearchParams(expanded.slice(qIdx + 1));
        const query: Record<string, string> = {};
        qs.forEach((v, k) => {
          query[k] = v;
        });
        // 确保办理上下文
        if (taskId && !query.taskId) query.taskId = taskId;
        if (pi && !query.pi) query.pi = pi;
        if (pi && !query.processInstanceId) query.processInstanceId = pi;
        if (bizPk && !query.id) query.id = bizPk;
        await router.push({ path, query });
      } else {
        await router.push({
          path: expanded,
          query: {
            ...(taskId ? { taskId } : {}),
            ...(pi ? { pi, processInstanceId: pi } : {}),
            ...(bizPk ? { id: bizPk } : {})
          }
        });
      }
      return;
    }
  } catch (e) {
    console.warn('[form-bind] resolve open target failed, fallback shell', e);
  }

  await router.push(shellLocation(taskId, pi || undefined));
}
