<template>
  <flexpan :flex="flex" :height="height">
    <template #header>
      <teleport :to="position" :disabled="!position" v-if="!hideToolbar">
        <div class="vc-top-toolbar">
          <el-button @click="onBtnAddClick" class="toolbar-action-btn toolbar-btn-add-yellow"><SvgIcon name="fa fa-plus-circle" /> 添加</el-button>
        </div>
      </teleport>
    </template>
    <template #default="p">
      <vclist :list="mlist" :total="total" :para="queryParams" @query="getlist" :height="p.height" :flex="flex" v-loading="loading" query :maxLine="1"
        v-model:queryConditions="queryRowCondtions" :orderCol="true" :stripe="true">
        <vccol field="op" caption="操作" width="200px" type="text" disabled align="center" headerAlign="center">
          <template #default="cellp">
            <el-link @click="openRow(cellp.row)" style="margin-right:10px;color:#338fd1">编辑</el-link>
            <el-link v-if="canSubmit(cellp.row)" @click="submitRow(cellp.row)" style="margin-right:10px;color:#67c23a">提交</el-link>
            <el-link v-if="canDelete(cellp.row)" type="danger" @click="removeRow(cellp.row)">删除</el-link>
          </template>
        </vccol>
        <vccol field="DealNo" caption="编号" width="130px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="DealName" caption="名称" width="140px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="AccountName" caption="客户" width="130px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="OrderDate" caption="下单日" width="110px" type="date" align="center" headerAlign="center"></vccol>
        <vccol field="StartTime" caption="开始" width="110px" type="date" align="center" headerAlign="center"></vccol>
        <vccol field="EndTime" caption="结束" width="110px" type="date" align="center" headerAlign="center"></vccol>
        <vccol field="TotalProductPrice" caption="产品总额" width="100px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="DiscountPct" caption="折扣%" width="70px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="TotalPrice" caption="合同总额" width="100px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="Amount" caption="金额" width="90px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="SignContactName" caption="客户签约人" width="100px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="SignUserName" caption="公司签约人" width="100px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="OwnerName" caption="负责人" width="90px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="DocStatus" caption="审批态" width="80px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="FlowProgress" caption="流程进度" width="160px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="FlowBizState" caption="流程状态" width="80px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="ContactLastTime" caption="最近跟进" width="140px" type="datetime" align="center" headerAlign="center"></vccol>
        <vccol field="Remark" caption="备注" width="140px" type="text" align="center" headerAlign="center"></vccol>
      </vclist>
      <fmdialog v-model="diaEditOpened" size="big">
        <template #default="{ close }">
          <VC_Edit :row="editingRow" :api="api" :bus="bus" :page="page" title="合同编辑" ref="editRef" @refresh="onSaved">
            <template #footer>
              <el-button @click="close">关闭</el-button>
            </template>
          </VC_Edit>
        </template>
      </fmdialog>

      <CrmDealStartDialog
        v-model="startVisible"
        :deal-id="startDealId"
        :org-id="startOrgId"
        :amount="startAmount"
        @done="onStartDone"
      />
    </template>
  </flexpan>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import flexpan from '@/ui/common/flexpan.vue'
import vclist from '@/ui/common/vclist/vclist.vue'
import vccol from '@/ui/common/vclist/vccol.vue'
import fmdialog from '@/ui/panels/fmdialog.vue'
import VC_Edit from '../EditVC/VC_Sa_CrmDealEdit.vue'
import CrmDealStartDialog from '@sail/components/start/CrmDealStartDialog.vue'

const props = defineProps({ page:null, api:null, bus:null, height:null, hideToolbar:{type:Boolean,default:false}, position:null, flex:{type:Boolean,default:false}, pageSize:{type:Number,default:30} })
const router = useRouter()
const loading=ref(false); const mlist=ref([]); const total=ref(0)
const queryParams=ref({ pageSize: props.pageSize, pageNum: 1 })
const queryRowCondtions=ref([]); const diaEditOpened=ref(false); const editingRow=ref({}); const editRef=ref(null)
const oidField='Sa_CrmDealOID'

const startVisible=ref(false)
const startDealId=ref('')
const startOrgId=ref('')
const startAmount=ref(0)

function canSubmit(row){
  const s=Number(row?.DocStatus??0)
  if(s===30) return true
  if(s!==0) return false
  if(Number(row?.FlowStarted)===1) return false
  if(row?.ProcInstId) return false
  return true
}
function canDelete(row){
  return Number(row?.DocStatus??0)===0 && canSubmit(row)
}
const getlist=()=>{
  loading.value=true
  const para={ conditions:[].concat(queryRowCondtions.value||[]), pageSize:queryParams.value.pageSize, pageNum:queryParams.value.pageNum, page:queryParams.value.pageNum }
  props.api.queryBizSaCrmDeallist(para).then(res=>{ mlist.value=res.Records||res.Items||res.records||[]; total.value=res.Total??res.total??0; loading.value=false })
    .catch(err=>{ swal({text:err.message,icon:'error',button:'关闭'}); loading.value=false })
}
function openRow(row){ editingRow.value=row||{ DocStatus:0 }; diaEditOpened.value=true }
function onBtnAddClick(){ openRow({ DocStatus:0 }) }
function onSaved(){ diaEditOpened.value=false; getlist() }
function removeRow(row){ alertIsOK('确认删除？', e=>{ if(e==='yes') props.api.removeBizSaCrmDealByIds([row[oidField]]).then(()=>getlist()) }, '删除') }
function submitRow(row){
  const id = row?.[oidField]
  if(!id){ swal({text:'请先保存草稿',icon:'info',button:'关闭'}); return }
  if(!canSubmit(row)){ swal({text:'合同已发起审批，不能再次发起',icon:'info',button:'关闭'}); return }
  startDealId.value = String(id)
  startOrgId.value = String(row.OrgId || row.OrgOID || '')
  startAmount.value = Number(row.Amount ?? row.TotalPrice ?? 0) || 0
  startVisible.value = true
}
function onStartDone(payload){
  getlist()
  const pi = payload?.processInstanceId
  if(pi){
    router.push({ path: '/sail/process-detail', query: { processInstanceId: String(pi) } })
  }
}
onMounted(()=>getlist())
</script>
