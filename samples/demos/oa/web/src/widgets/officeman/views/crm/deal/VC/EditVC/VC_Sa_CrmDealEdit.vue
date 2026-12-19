<template>
  <menupanel :title="title" v-model="section" :nav-groups="navGroups">
    <template #basic>
      <div class="vcfm sroll" v-loading="loading">
        <el-form class="gridfm fmvcbody" label-width="110px">
          <fminput v-model="focusRow.DealNo" label="编号" type="text"></fminput>
          <fminput v-model="focusRow.DealName" label="名称" type="text"></fminput>
          <accountput label="客户" labelWidth="110px" v-model:fk="focusRow.AccountOID" v-model:name="focusRow.AccountName" />
          <fminput v-model="focusRow.OrderDate" label="下单日" type="date"></fminput>
          <fminput v-model="focusRow.StartTime" label="开始" type="date"></fminput>
          <fminput v-model="focusRow.EndTime" label="结束" type="date"></fminput>
          <fminput v-model="focusRow.DiscountPct" label="折扣%" type="number"></fminput>
          <fminput v-model="focusRow.TotalProductPrice" label="产品总额" type="number"></fminput>
          <fminput v-model="focusRow.TotalPrice" label="合同总额" type="number"></fminput>
          <fminput v-model="focusRow.SignContactName" label="客户签约人" type="text"></fminput>
          <fminput v-model="focusRow.SignUserName" label="公司签约人" type="text"></fminput>
          <fminput v-model="focusRow.SignPartyA" label="甲方" type="text"></fminput>
          <fminput v-model="focusRow.SignPartyB" label="乙方" type="text"></fminput>
          <fminput v-model="focusRow.Remark" label="备注" type="textarea"></fminput>
        </el-form>
      </div>
    </template>
    <template #lines>
      <div class="vcfm sroll" v-loading="loading">
        <div style="margin:0 0 12px;display:flex;gap:8px;align-items:center">
          <strong>明细</strong>
          <el-button size="small" @click="addLine">加行</el-button>
        </div>
        <el-table :data="lines" border size="small">
          <el-table-column prop="SkuName" label="产品" width="160"><template #default="s"><el-input v-model="s.row.SkuName" /></template></el-table-column>
          <el-table-column prop="ProductPrice" label="目录价" width="100"><template #default="s"><el-input-number v-model="s.row.ProductPrice" :min="0" /></template></el-table-column>
          <el-table-column prop="Count" label="数量" width="100"><template #default="s"><el-input-number v-model="s.row.Count" :min="0" @change="recalc(s.row)" /></template></el-table-column>
          <el-table-column prop="Price" label="单价" width="100"><template #default="s"><el-input-number v-model="s.row.Price" :min="0" @change="recalc(s.row)" /></template></el-table-column>
          <el-table-column prop="Amount" label="金额" width="100"><template #default="s"><el-input-number v-model="s.row.Amount" :min="0" /></template></el-table-column>
          <el-table-column label="操作" width="70"><template #default="s"><el-button link type="danger" @click="lines.splice(s.$index,1)">删</el-button></template></el-table-column>
        </el-table>
      </div>
    </template>
    <template #flow>
      <div class="vcfm sroll">
        <SailProcessProgress
          :process-instance-id="focusRow.ProcInstId"
          :biz-pk="focusRow[oidField]"
          biz-channel="CrmDeal"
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
import accountput from '@/widgets/officeman/uiext/selector/crm/accountput.vue'
import SailProcessProgress from '@sail/components/handle/SailProcessProgress.vue'
import { hasBillFlow } from '@sail/utils/billFlow'
import { ref, watch, computed } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null, title:{ type:String, default:'合同编辑' } })
const emit = defineEmits(['refresh'])
const loading=ref(false); const focusRow=ref({}); const lines=ref([])
const oidField='Sa_CrmDealOID'
const section = ref('basic')
const showFlow = computed(() => hasBillFlow(focusRow.value))
const navGroups = computed(() => {
  const items = [
    { key: 'basic', label: '基本信息' },
    { key: 'lines', label: '明细' },
  ]
  if (showFlow.value) items.push({ key: 'flow', label: '流程进度' })
  return [{ key: 'main', label: '合同', items }]
})
watch(()=>props.row, ()=>load(), { immediate:true })
function load(){
  focusRow.value={ ...(props.row||{}) }
  section.value = 'basic'
  const id=focusRow.value[oidField]
  if(!id){ lines.value=[]; return }
  loading.value=true
  props.api.queryBizSaCrmDealLines(id).then(res=>{ lines.value=(Array.isArray(res)?res:(res?.Records||res?.Items||res?.records||[])); loading.value=false }).catch(()=>loading.value=false)
}
function addLine(){ lines.value.push({ LineNo: lines.value.length+1, Count:1, Price:0, ProductPrice:0, Amount:0, DiscountPct:0 }) }
function recalc(row){
  row.Amount=Number(row.Count||0)*Number(row.Price||0)*(1-Number(row.DiscountPct||0)/100)
  const productTotal=lines.value.reduce((a,x)=>a+Number(x.Amount||0),0)
  focusRow.value.TotalProductPrice=productTotal
  const d=Number(focusRow.value.DiscountPct||0)
  focusRow.value.TotalPrice=productTotal*(1-d/100)
  focusRow.value.Amount=focusRow.value.TotalPrice
}
function normalizeHeader(row){
  const p = { ...row }
  if(!p.Sa_CrmDealOID) p.Sa_CrmDealOID = null
  if(!p.AccountOID) p.AccountOID = null
  if(!p.OppOID) p.OppOID = null
  if(!p.SignContactOID) p.SignContactOID = null
  ;['Amount','DiscountPct','TotalProductPrice','TotalPrice'].forEach(k=>{
    if(p[k] === '' || p[k] == null) p[k] = null
    else p[k] = Number(p[k])
  })
  return p
}
function saveChange(){
  const header = normalizeHeader(focusRow.value)
  const linePayload = (lines.value||[]).map(ln => ({
    ...ln,
    Sa_CrmDealLineOID: ln.Sa_CrmDealLineOID || null,
    HeaderOID: ln.HeaderOID || null,
    SkuOID: ln.SkuOID || null,
  }))
  props.api.saveBizSaCrmDealFull({ header, lines: linePayload }).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
