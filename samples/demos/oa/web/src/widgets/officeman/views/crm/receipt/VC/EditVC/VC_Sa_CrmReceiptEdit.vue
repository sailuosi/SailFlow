<template>
  <menupanel :title="title" v-model="section" :nav-groups="navGroups">
    <template #basic>
      <div class="vcfm sroll">
        <el-form class="gridfm fmvcbody" label-width="110px">
          <fminput v-model="focusRow.ReceiptNo" label="编号" type="text"></fminput>
          <dealput label="合同" labelWidth="110px" v-model:fk="focusRow.DealOID" v-model:name="focusRow.DealName" @select="onDealSelect" />
          <fminput v-model="focusRow.AccountName" label="客户" type="text"></fminput>
          <fminput v-model="focusRow.PlanOID" label="计划OID" type="text"></fminput>
          <fminput v-model="focusRow.Amount" label="金额" type="number"></fminput>
          <fminput v-model="focusRow.ReturnType" label="回款方式" type="number"></fminput>
          <fminput v-model="focusRow.PayWay" label="方式(兼容)" type="number"></fminput>
          <fminput v-model="focusRow.ReceivedAt" label="收款日" type="datetime"></fminput>
          <fminput v-model="focusRow.Remark" label="备注" type="textarea"></fminput>
        </el-form>
      </div>
    </template>
    <template #flow>
      <div class="vcfm sroll">
        <SailProcessProgress
          :process-instance-id="focusRow.ProcInstId"
          :biz-pk="focusRow[oidField]"
          biz-channel="CrmReceipt"
          :progress-text="focusRow.FlowProgress"
          :flow-no="focusRow.FlowNo"
        />
      </div>
    </template>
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
import SailProcessProgress from '@sail/components/handle/SailProcessProgress.vue'
import { hasBillFlow } from '@sail/utils/billFlow'
import { ref, watch, computed } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null, title:{ type:String, default:'回款编辑' } })
const emit = defineEmits(['refresh'])
const focusRow=ref({})
const oidField='Sa_CrmReceiptOID'
const section = ref('basic')
const showFlow = computed(() => hasBillFlow(focusRow.value))
const navGroups = computed(() => {
  const items = [{ key: 'basic', label: '基本信息' }]
  if (showFlow.value) items.push({ key: 'flow', label: '流程进度' })
  return [{ key: 'main', label: '回款', items }]
})
watch(()=>props.row, ()=>{
  focusRow.value={ ...(props.row||{}) }
  section.value = 'basic'
}, { immediate:true })
function onDealSelect(row){
  if(row?.AccountName) focusRow.value.AccountName = row.AccountName
  if(row?.AccountOID) focusRow.value.AccountOID = row.AccountOID
}
function normalizePayload(row){
  const p = { ...row }
  if(!p.DealOID) p.DealOID = null
  if(!p.PlanOID) p.PlanOID = null
  if(!p.AccountOID) p.AccountOID = null
  if(!p.Sa_CrmReceiptOID) p.Sa_CrmReceiptOID = null
  if(p.Amount === '' || p.Amount == null) p.Amount = null
  else p.Amount = Number(p.Amount)
  if(p.ReturnType == null && p.PayWay != null) p.ReturnType = Number(p.PayWay)
  if(!p.ReceivedAt) p.ReceivedAt = null
  return p
}
function saveChange(){
  props.api.saveBizSaCrmReceiptList([normalizePayload(focusRow.value)]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
