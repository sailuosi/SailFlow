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
        <vccol field="op" caption="操作" width="140px" type="text" disabled align="center" headerAlign="center">
          <template #default="cellp">
            <el-link @click="openRow(cellp.row)" style="margin-right:12px;color:#338fd1">编辑</el-link>
            <el-link type="danger" @click="removeRow(cellp.row)">删除</el-link>
          </template>
        </vccol>
        <vccol field="DealName" caption="合同" width="140px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="AccountName" caption="客户" width="130px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="PeriodNo" caption="期次" width="70px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="PlanAmount" caption="计划金额" width="100px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="PlanDate" caption="计划日" width="140px" type="datetime" align="center" headerAlign="center"></vccol>
        <vccol field="ReturnType" caption="回款方式" width="90px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="RemindDays" caption="提醒天数" width="80px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="RemindTime" caption="提醒时间" width="140px" type="datetime" align="center" headerAlign="center"></vccol>
        <vccol field="ReceiptOID" caption="已回款" width="120px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="OwnerName" caption="负责人" width="90px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Remark" caption="备注" width="140px" type="text" align="center" headerAlign="center"></vccol>
      </vclist>
      <el-dialog title="编辑回款计划" v-model="diaEditOpened" width="60%" append-to-body>
        <template #header>
          <div class="dialog-header"><span>回款计划</span>
            <el-button class="toolbar-action-btn toolbar-btn-primary" @click="onDialogSave"><SvgIcon name="fa fa-save" /> 保存</el-button>
          </div>
        </template>
        <VC_Edit :row="editingRow" :api="api" :bus="bus" :page="page" ref="editRef" @refresh="onSaved" />
      </el-dialog>
    </template>
  </flexpan>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import flexpan from '@/ui/common/flexpan.vue'
import vclist from '@/ui/common/vclist/vclist.vue'
import vccol from '@/ui/common/vclist/vccol.vue'
import VC_Edit from '../EditVC/VC_Sa_CrmReceiptPlanEdit.vue'
const props = defineProps({ page:null, api:null, bus:null, height:null, hideToolbar:{type:Boolean,default:false}, position:null, flex:{type:Boolean,default:false}, pageSize:{type:Number,default:30}, listFilters: { type: Object, default: null } })
const loading=ref(false); const mlist=ref([]); const total=ref(0)
const queryParams=ref({ pageSize: props.pageSize, pageNum: 1 })
const queryRowCondtions=ref([]); const diaEditOpened=ref(false); const editingRow=ref({}); const editRef=ref(null)
const oidField='Sa_CrmReceiptPlanOID'
const getlist=()=>{
  loading.value=true
  const para={ conditions:[].concat(queryRowCondtions.value||[]), pageSize:queryParams.value.pageSize, pageNum:queryParams.value.pageNum, page:queryParams.value.pageNum, filters: props.listFilters||undefined }
  props.api.queryBizSaCrmReceiptPlanlist(para).then(res=>{ mlist.value=res.Records||res.Items||res.records||[]; total.value=res.Total??res.total??0; loading.value=false })
    .catch(err=>{ swal({text:err.message,icon:'error',button:'关闭'}); loading.value=false })
}
function openRow(row){ editingRow.value=row||{}; diaEditOpened.value=true }
function onBtnAddClick(){ openRow({}) }
function onDialogSave(){ editRef.value?.saveChange?.() }
function onSaved(){ diaEditOpened.value=false; getlist() }
function removeRow(row){ alertIsOK('确认删除？', e=>{ if(e==='yes') props.api.removeBizSaCrmReceiptPlanByIds([row[oidField]]).then(()=>getlist()) }, '删除') }
onMounted(()=>getlist())
defineExpose({ getlist, openRow })
</script>
