import request from '@/utils/requestAPI6.js';

/** POST api/Wf2Xml/ResolveFormBind */
export function resolveFormBind(data: {
  ProcessId: string;
  Version?: string;
  BizChannel?: string;
  ActivityCode?: string;
  Client?: string;
}) {
  return request({
    url: '/api/Wf2Xml/ResolveFormBind',
    method: 'post',
    data
  });
}
