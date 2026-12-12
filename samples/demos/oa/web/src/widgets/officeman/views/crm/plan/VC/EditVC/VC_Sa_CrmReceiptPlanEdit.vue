<template>
<div class="vcfm sroll" v-loading="loading">
  <el-form class="gridfm fmvcbody" label-width="110px">
    <dealput
      label="合同"
      labelWidth="110px"
      v-model:fk="focusRow.DealOID"
      v-model:name="focusRow.DealName"
    />
    <fminput v-model="focusRow.PeriodNo" label="期次" type="number"></fminput>
    <fminput v-model="focusRow.PlanAmount" label="计划金额" type="number"></fminput>
    <fminput v-model="focusRow.PlanDate" label="计划日" type="datetime"></fminput>
  </el-form>
</div>
</template>
<script setup>
import fminput from '@/ui/common/input/fminput.vue'
import dealput from '@/widgets/officeman/uiext/selector/crm/dealput.vue'
import { ref, watch } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null })
const emit = defineEmits(['refresh'])
const loading=ref(false); const focusRow=ref({})
watch(()=>props.row, ()=>{ focusRow.value={ ...(props.row||{}) } }, { immediate:true })

function normalizePayload(row){
  const p = { ...row }
  if(!p.DealOID) p.DealOID = null
  if(!p.Sa_CrmReceiptPlanOID) p.Sa_CrmReceiptPlanOID = null
  if(p.PeriodNo === '' || p.PeriodNo == null) p.PeriodNo = null
  else p.PeriodNo = Number(p.PeriodNo)
  if(p.PlanAmount === '' || p.PlanAmount == null) p.PlanAmount = null
  else p.PlanAmount = Number(p.PlanAmount)
  if(!p.PlanDate) p.PlanDate = null
  return p
}

function saveChange(){
  props.api.saveBizSaCrmReceiptPlanList([normalizePayload(focusRow.value)]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
