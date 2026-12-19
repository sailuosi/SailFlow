import request from '@/utils/requestAPI6.js';
const base = '/biz/sacrmreceiptlist';
export function loadPageInit(para){ return request({ url: base+'/init', method:'post', data: para||{} }); }
export function queryBizSaCrmReceiptlist(para){ return request({ url: base+'/crm/receipt/qlist', method:'post', data: para||{} }); }
export function queryBizSaCrmReceiptById(id){ return request({ url: base+'/crm/receipt/qone/'+id, method:'get' }); }
export function saveBizSaCrmReceiptList(para){ return request({ url: base+'/crm/receipt/save', method:'post', data: para }); }
export function removeBizSaCrmReceiptByIds(para){ return request({ url: base+'/crm/receipt/rmbyids', method:'post', data: para }); }
/** @deprecated 回款提交已改走 StartBind（CrmReceiptStartDialog）；保留以免其它调用方断裂 */
export function submitCrmForm(formCode, billId){ return request({ url: '/api/CrmForm/submit', method:'post', data: { formCode, billId } }); }
