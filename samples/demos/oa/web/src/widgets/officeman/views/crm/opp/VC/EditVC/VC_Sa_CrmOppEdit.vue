<template>
  <menupanel :title="title" v-model="section" :nav-groups="navGroups">
    <template #basic>
      <div class="vcfm sroll" v-loading="loading">
        <el-form class="gridfm fmvcbody" label-width="110px">
          <fminput v-model="focusRow.OppName" label="名称" type="text"></fminput>
          <accountput label="客户" labelWidth="110px" v-model:fk="focusRow.AccountOID" v-model:name="focusRow.AccountName" />
          <fminput v-model="focusRow.StageName" label="阶段" type="text"></fminput>
          <fminput v-model="focusRow.StatusTypeName" label="状态组" type="text"></fminput>
          <fminput v-model="focusRow.DiscountPct" label="折扣%" type="number"></fminput>
          <fminput v-model="focusRow.TotalProductPrice" label="产品总额" type="number"></fminput>
          <fminput v-model="focusRow.TotalPrice" label="商机总额" type="number"></fminput>
          <fminput v-model="focusRow.EndStatus" label="结束态1赢2输3无效" type="number"></fminput>
          <fminput v-model="focusRow.EndRemark" label="结束备注" type="text"></fminput>
          <fminput v-model="focusRow.OwnerName" label="负责人" type="text"></fminput>
          <fminput v-model="focusRow.Remark" label="备注" type="textarea"></fminput>
        </el-form>
      </div>
    </template>
    <template #lines>
      <div class="vcfm sroll" v-loading="loading">
        <div style="margin:0 0 12px;display:flex;gap:8px;align-items:center">
          <strong>产品行</strong>
          <el-button size="small" @click="addLine">加行</el-button>
          <el-button size="small" type="success" v-if="focusRow.Sa_CrmOppOID" @click="endOpp(1)">赢单</el-button>
          <el-button size="small" type="warning" v-if="focusRow.Sa_CrmOppOID" @click="endOpp(2)">输单</el-button>
        </div>
        <el-table :data="lines" border size="small">
          <el-table-column prop="SkuName" label="产品" width="160"><template #default="s"><el-input v-model="s.row.SkuName" /></template></el-table-column>
          <el-table-column prop="ProductPrice" label="目录价" width="100"><template #default="s"><el-input-number v-model="s.row.ProductPrice" :min="0" /></template></el-table-column>
          <el-table-column prop="Price" label="成交价" width="100"><template #default="s"><el-input-number v-model="s.row.Price" :min="0" @change="recalc(s.row)" /></template></el-table-column>
          <el-table-column prop="Count" label="数量" width="100"><template #default="s"><el-input-number v-model="s.row.Count" :min="0" @change="recalc(s.row)" /></template></el-table-column>
          <el-table-column prop="Amount" label="金额" width="100"><template #default="s"><el-input-number v-model="s.row.Amount" :min="0" /></template></el-table-column>
          <el-table-column label="操作" width="70"><template #default="s"><el-button link type="danger" @click="lines.splice(s.$index,1)">删</el-button></template></el-table-column>
        </el-table>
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
import { ref, watch } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null, title:{ type:String, default:'编辑商机' } })
const emit = defineEmits(['refresh'])
const loading=ref(false); const focusRow=ref({}); const lines=ref([])
const oidField='Sa_CrmOppOID'
const section = ref('basic')
const navGroups = [
  { key: 'main', label: '商机', items: [
    { key: 'basic', label: '基本信息' },
    { key: 'lines', label: '产品行' },
  ]},
]
watch(()=>props.row, ()=>load(), { immediate:true })
function load(){
  focusRow.value={ ...(props.row||{}) }
  section.value = 'basic'
  const id=focusRow.value[oidField]
  if(!id){ lines.value=[]; return }
  loading.value=true
  props.api.queryOppLines(id).then(res=>{ lines.value=Array.isArray(res)?res:(res?.Records||[]); loading.value=false }).catch(()=>loading.value=false)
}
function addLine(){ lines.value.push({ Count:1, Price:0, ProductPrice:0, Amount:0 }) }
function recalc(row){
  row.Amount=Number(row.Count||0)*Number(row.Price||row.ProductPrice||0)
  const productTotal=lines.value.reduce((a,x)=>a+Number(x.Amount||0),0)
  focusRow.value.TotalProductPrice=productTotal
  const d=Number(focusRow.value.DiscountPct||0)
  focusRow.value.TotalPrice=productTotal*(1-d/100)
  focusRow.value.Amount=focusRow.value.TotalPrice
}
function saveChange(){
  const header={ ...focusRow.value }
  if(!header.AccountOID) header.AccountOID=null
  if(!header.StageOID) header.StageOID=null
  if(!header.StatusTypeOID) header.StatusTypeOID=null
  if(!header.Sa_CrmOppOID) header.Sa_CrmOppOID=null
  props.api.saveOppFull({ header, lines: lines.value }).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
function endOpp(endStatus){
  props.api.endOpp({ oppId: focusRow.value[oidField], endStatus, endRemark: focusRow.value.EndRemark||'' })
    .then(()=>{ swal({text:'已结束',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
