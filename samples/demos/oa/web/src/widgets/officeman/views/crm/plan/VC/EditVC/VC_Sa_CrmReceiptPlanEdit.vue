<template>
<menupanel :title="title">
<div class="vcfm sroll" v-loading="loading">
  <el-form class="gridfm fmvcbody" label-width="110px">
    <dealput label="合同" labelWidth="110px" v-model:fk="focusRow.DealOID" v-model:name="focusRow.DealName" />
    <fminput v-model="focusRow.AccountName" label="客户" type="text"></fminput>
    <fminput v-model="focusRow.PeriodNo" label="期次" type="number"></fminput>
    <fminput v-model="focusRow.PlanAmount" label="计划金额" type="number"></fminput>
    <fminput v-model="focusRow.PlanDate" label="计划日" type="datetime"></fminput>
    <fminput v-model="focusRow.ReturnType" label="回款方式" type="number"></fminput>
    <fminput v-model="focusRow.RemindDays" label="提醒天数" type="number"></fminput>
    <fminput v-model="focusRow.ReceiptOID" label="已回款OID" type="text"></fminput>
    <fminput v-model="focusRow.Remark" label="备注" type="textarea"></fminput>
  </el-form>
</div>
  <template #footer>
    <slot name="footer" />
    <el-button type="primary" class="toolbar-action-btn toolbar-btn-primary" @click="saveChange"><SvgIcon name="fa fa-save" /> 确认</el-button>
  </template>
</menupanel>
</template>
<script setup>
import menupanel from '@/ui/panels/menupanel.vue'
import fminput from '@/ui/common/input/fminput.vue'
import dealput from '@/widgets/officeman/uiext/selector/crm/dealput.vue'
import { ref, watch } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null, title:{ type:String, default:'编辑回款计划' } })
const emit = defineEmits(['refresh'])
const loading=ref(false); const focusRow=ref({})
watch(()=>props.row, ()=>{ focusRow.value={ ...(props.row||{}) } }, { immediate:true })
function normalizePayload(row){
  const p = { ...row }
  if(!p.DealOID) p.DealOID = null
  if(!p.AccountOID) p.AccountOID = null
  if(!p.ReceiptOID) p.ReceiptOID = null
  if(!p.Sa_CrmReceiptPlanOID) p.Sa_CrmReceiptPlanOID = null
  ;['PeriodNo','PlanAmount','ReturnType','RemindDays'].forEach(k=>{
    if(p[k] === '' || p[k] == null) p[k] = null
    else p[k] = Number(p[k])
  })
  if(!p.PlanDate) p.PlanDate = null
  return p
}
function saveChange(){
  props.api.saveBizSaCrmReceiptPlanList([normalizePayload(focusRow.value)]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
