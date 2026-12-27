/** Sail 办理台只读列表：biz/sailworkbench/{todo|done|process|copyto}/qlist */
import request from '@/utils/requestAPI6.js';

const base = '/biz/sailworkbench';

export type SailWorkbenchQuery = {
  pageNum?: number;
  page?: number;
  pageSize?: number;
  keyword?: string | null;
  /** true=当前用户；false=管理端全量 */
  mine?: boolean;
  processState?: number | null;
  /** 待办时限：all / soon / overdue */
  dueFilter?: 'all' | 'soon' | 'overdue' | string | null;
  /** 已办状态：all / completed / processing / overdue / month */
  doneFilter?: 'all' | 'completed' | 'processing' | 'overdue' | 'month' | string | null;
  processName?: string | null;
  completedFrom?: string | null;
  completedTo?: string | null;
  /** 流程分类 Code；空串=未分类 */
  categoryCode?: string | null;
  processId?: string | null;
};

export type SailTodoTreeProcess = {
  processId?: string;
  ProcessId?: string;
  processName?: string;
  ProcessName?: string;
  count?: number;
  Count?: number;
};

export type SailTodoTreeCategory = {
  code?: string;
  Code?: string;
  name?: string;
  Name?: string;
  count?: number;
  Count?: number;
  processes?: SailTodoTreeProcess[];
  Processes?: SailTodoTreeProcess[];
};

export type SailTodoTree = {
  total?: number;
  Total?: number;
  categories?: SailTodoTreeCategory[];
  Categories?: SailTodoTreeCategory[];
};

export type SailDoneSummary = {
  total?: number;
  monthDone?: number;
  processing?: number;
  overdue?: number;
  completed?: number;
};

export type SailTodoSummary = {
  total?: number;
  soon?: number;
  overdue?: number;
  doneToday?: number;
  processKinds?: number;
  avgDoneHours?: number | null;
};

function qlist(path: string, para?: SailWorkbenchQuery) {
  return request({ url: `${base}/${path}/qlist`, method: 'post', data: para || {} });
}

/** 待办 Ready */
export function querySailTodoList(para?: SailWorkbenchQuery) {
  return qlist('todo', para);
}

/** 我的待办汇总 */
export function querySailTodoSummary(para?: SailWorkbenchQuery) {
  return request({ url: `${base}/todo/summary`, method: 'post', data: para || { mine: true } });
}

/** 待办分类树：mine=true 我的待办；mine=false 任务管理全量 */
export function querySailTodoTree(para?: SailWorkbenchQuery) {
  return request({ url: `${base}/todo/tree`, method: 'post', data: para || { mine: true } });
}

/** 我的已办 */
export function querySailDoneList(para?: SailWorkbenchQuery) {
  return qlist('done', para);
}

/** 我的已办汇总 */
export function querySailDoneSummary(para?: SailWorkbenchQuery) {
  return request({ url: `${base}/done/summary`, method: 'post', data: para || { mine: true } });
}

/** 我的已办分类树 */
export function querySailDoneTree(para?: SailWorkbenchQuery) {
  return request({ url: `${base}/done/tree`, method: 'post', data: para || { mine: true } });
}

/** 流程实例 */
export function querySailProcessList(para?: SailWorkbenchQuery) {
  return qlist('process', para);
}

/** 流程分类树：mine=true 我的流程；mine=false 实例管理全量 */
export function querySailProcessTree(para?: SailWorkbenchQuery) {
  return request({ url: `${base}/process/tree`, method: 'post', data: para || { mine: true } });
}

/** 抄送我的 */
export function querySailCopytoList(para?: SailWorkbenchQuery) {
  return qlist('copyto', para);
}

/** 抄送我的分类树 */
export function querySailCopytoTree(para?: SailWorkbenchQuery) {
  return request({ url: `${base}/copyto/tree`, method: 'post', data: para || { mine: true } });
}
