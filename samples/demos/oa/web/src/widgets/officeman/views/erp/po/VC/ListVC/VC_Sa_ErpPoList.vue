<template>
  <flexpan :flex="flex" :height="height">
    <template #header>
      <teleport :to="position" :disabled="!position" v-if="!hideToolbar">
        <div class="vc-top-toolbar">
          <el-select v-model="docStatus" clearable placeholder="单据状态" style="width:120px;margin-right:8px" @change="getlist">
            <el-option label="草稿" value="0" />
            <el-option label="审批中" value="10" />
            <el-option label="通过" value="20" />
            <el-option label="驳回" value="30" />
            <el-option label="撤销" value="40" />
          </el-select>
          <el-button @click="onBtnAddClick" class="toolbar-action-btn toolbar-btn-add-yellow"><SvgIcon name="fa fa-plus-circle" /> 添加</el-button>
          <el-button @click="onToolbarSave" class="toolbar-action-btn toolbar-btn-primary"><SvgIcon name="fa fa-save" /> 保存</el-button>
          <el-button @click="onToolbarSubmit" class="toolbar-action-btn toolbar-btn-primary">提交审批</el-button>
        </div>
      </teleport>
    </template>
    <template #default="p">
      <vclist :list="mlist" :total="total" :para="queryParams" @query="getlist" :height="p.height" :flex="flex" v-loading="loading" query :maxLine="1"
        v-model:queryConditions="queryRowCondtions" @update:focusRow="setFocusRow" :orderCol="true" :stripe="true">
        <vccol field="op" caption="操作" width="160px" type="text" disabled align="center" headerAlign="center">
          <template #default="cellp">
            <el-link @click="openRow(cellp.row)" style="margin-right:12px;color:#338fd1">编辑</el-link>
            <el-link v-if="canSubmit(cellp.row)" @click="submitRow(cellp.row)" style="margin-right:12px;color:#67c23a">提交</el-link>
            <el-link type="danger" @click="removeRow(cellp.row)">删除</el-link>
          </template>
        </vccol>
        <vccol field="BillNo" caption="单号" width="160px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Title" caption="标题" width="180px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="PartnerName" caption="往来" width="140px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Amount" caption="金额" width="100px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="WarehouseName" caption="仓库" width="120px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="TotalProductPrice" caption="货款" width="90px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="TotalTaxPrice" caption="税额" width="90px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="DiscountPrice" caption="折扣" width="80px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="DocStatus" caption="状态" width="90px" type="text" disabled align="center" headerAlign="center">
          <template #default="cellp">{{ docLabel(cellp.row.DocStatus) }}</template>
        </vccol>
        <vccol field="FlowProgress" caption="流程进度" width="160px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="FlowBizState" caption="流程状态" width="80px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="BillDate" caption="单据日" width="120px" type="datetime" align="center" headerAlign="center"></vccol>
      </vclist>
      <fmdialog v-model="diaEditOpened" size="big" @closed="closeRowEdit">
        <template #default="{ close }">
          <VC_Edit :row="editingRow" :api="api" :bus="bus" :page="page" title="采购订单" ref="editRef" @refresh="onSaved">
            <template #footer>
              <el-button @click="close">关闭</el-button>
            </template>
          </VC_Edit>
        </template>
      </fmdialog>
      <BizStartDialog
        v-model="startVisible"
        :biz-key="FORM_CODE"
        :biz-pk="startBillId"
        :after-start="onAfterStart"
        @done="onStartDone"
      />
    </template>
  </flexpan>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import flexpan from '@/ui/common/flexpan.vue'
import vclist from '@/ui/common/vclist/vclist.vue'
import vccol from '@/ui/common/vclist/vccol.vue'
import fmdialog from '@/ui/panels/fmdialog.vue'
import VC_Edit from '../EditVC/VC_Sa_ErpPoEdit.vue'
import BizStartDialog from '@sail/components/start/BizStartDialog.vue'
import { afterErpStartBind } from '@sail/api/bizStart'
const props = defineProps({ page:null, api:null, bus:null, height:null, hideToolbar:{type:Boolean,default:false}, position:null, flex:{type:Boolean,default:false}, pageSize:{type:Number,default:30} })
const loading = ref(false); const mlist = ref([]); const total = ref(0)
const queryParams = ref({ pageSize: props.pageSize, pageNum: 1 })
const queryRowCondtions = ref([]); const diaEditOpened = ref(false); const editingRow = ref({}); const editRef = ref(null)
const docStatus = ref('')
const focusRow = ref({})
const startVisible = ref(false)
const startBillId = ref("")
function setFocusRow(row) { focusRow.value = row || {} }
function docLabel(s) { const map = { 0: '草稿', 10: '审批中', 20: '通过', 30: '驳回', 40: '撤销' }; return map[Number(s)] ?? (s ?? '') }
function onToolbarSave() {
  if (!diaEditOpened.value) { swal({ text: '请先打开单据', icon: 'info', button: '关闭' }); return }
  onDialogSave()
}
function onToolbarSubmit() { submitRow(diaEditOpened.value ? editingRow.value : focusRow.value) }
const oidField = 'Sa_ErpPoOID'
const FORM_CODE = 'ErpPo'
function canSubmit(row) {
  const s = Number(row?.DocStatus ?? 0)
  if (s === 30) return true
  if (s !== 0) return false
  if (Number(row?.FlowStarted) === 1) return false
  const pi = String(row?.ProcInstId || '').trim()
  if (pi && pi !== '00000000-0000-0000-0000-000000000000') return false
  return true
}
const getlist = () => {
  loading.value = true
  const para = { conditions: [].concat(queryRowCondtions.value||[]), pageSize: queryParams.value.pageSize, pageNum: queryParams.value.pageNum, page: queryParams.value.pageNum }
  if (docStatus.value !== '' && docStatus.value != null) para.filters = { DocStatus: String(docStatus.value) }
  props.api.queryBizSaErpPolist(para).then(res => {
    mlist.value = res.Records||res.Items||res.records || []; total.value = res.Total ?? res.total ?? 0; loading.value = false
  }).catch(err => { swal({ text: err.message, icon:'error', button:'关闭' }); loading.value = false })
}
function openRow(row) { editingRow.value = row || { DocStatus: 0 }; diaEditOpened.value = true }
function onBtnAddClick() { openRow({ DocStatus: 0, BillDate: new Date().toISOString() }) }
function closeRowEdit() { diaEditOpened.value = false }
function onDialogSave() { editRef.value?.saveChange?.() }
function onSaved() { closeRowEdit(); getlist() }
function removeRow(row) {
  if (Number(row.DocStatus) !== 0) { swal({ text:'仅草稿可删', icon:'info', button:'关闭' }); return }
  alertIsOK('确认删除？', e => { if (e==='yes') props.api.removeBizSaErpPoByIds([row[oidField]]).then(() => getlist()) }, '删除')
}
function submitRow(row) {
  if (!row?.[oidField]) { swal({ text:'请先保存草稿', icon:'info', button:'关闭' }); return }
  if (!canSubmit(row)) { swal({ text:'单据已发起审批，不能再次发起', icon:'info', button:'关闭' }); return }
  startBillId.value = String(row[oidField])
  startVisible.value = true
}
function onAfterStart(payload) { return afterErpStartBind(FORM_CODE, payload) }
function onStartDone() { getlist() }
onMounted(() => getlist())
</script>

