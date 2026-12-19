<template>
  <menupanel :title="title" v-model="section" :nav-groups="navGroups">
    <template #basic>
      <div class="vcfm sroll" v-loading="loading">
<el-form class="gridfm fmvcbody" label-width="110px">
    <fminput v-model="focusRow.BillNo" label="单号" type="text"></fminput>
    <fminput v-model="focusRow.Title" label="标题" type="text"></fminput>
    <erpput kind="vendor" label="供应商" v-model:fk="focusRow.PartnerOID" v-model:name="focusRow.PartnerName" />
    <erpput kind="warehouse" label="仓库" v-model:fk="focusRow.WarehouseOID" v-model:name="focusRow.WarehouseName" />
    <erpput kind="account" label="结算账户" v-model:fk="focusRow.AccountOID" v-model:name="focusRow.AccountName" />
    <fminput v-model="focusRow.DiscountPercent" label="折扣%" type="number"></fminput>
    <fminput v-model="focusRow.DiscountPrice" label="折扣额" type="number"></fminput>
    <fminput v-model="focusRow.DepositPrice" label="定金" type="number"></fminput>
    <fminput v-model="focusRow.TotalProductPrice" label="货款合计" type="number" disabled></fminput>
    <fminput v-model="focusRow.TotalTaxPrice" label="税额合计" type="number" disabled></fminput>
    <fminput v-model="focusRow.Amount" label="应付金额" type="number" disabled></fminput>
    <fminput v-model="focusRow.SourceBillNo" label="源单号" type="text"></fminput>
    <fminput v-model="focusRow.BillDate" label="单据日" type="datetime"></fminput>
    <fminput v-model="focusRow.Remark" label="备注" type="textarea"></fminput>
  </el-form>
      </div>
    </template>
    <template #lines>
      <div class="vcfm sroll">
<div style="margin:12px 0;display:flex;gap:8px;align-items:center">
    <strong>明细行</strong>
    <el-button size="small" @click="addLine">加行</el-button>
    <el-button size="small" type="primary" @click="pullEnableIn">拉取可入库行</el-button>
  </div>
  <el-table :data="lines" border size="small">
    <el-table-column label="产品" min-width="200">
      <template #default="s">
        <el-select v-model="s.row.ProductOID" filterable clearable placeholder="选产品" style="width:100%" @change="(id)=>onPickProduct(s.row,id)">
          <el-option v-for="o in products" :key="o.id" :label="(o.code||'')+' '+(o.name||'')" :value="o.id" />
        </el-select>
      </template>
    </el-table-column>
    <el-table-column prop="ProductCode" label="编码" width="100" />
    <el-table-column prop="Count" label="数量" width="100"><template #default="s"><el-input-number v-model="s.row.Count" :min="0" @change="recalc(s.row)" /></template></el-table-column>
    <el-table-column prop="Price" label="单价" width="100"><template #default="s"><el-input-number v-model="s.row.Price" :min="0" @change="recalc(s.row)" /></template></el-table-column>
    <el-table-column prop="TaxPercent" label="税率%" width="90"><template #default="s"><el-input-number v-model="s.row.TaxPercent" :min="0" @change="recalc(s.row)" /></template></el-table-column>
    <el-table-column prop="TaxPrice" label="税额" width="90"><template #default="s"><el-input-number v-model="s.row.TaxPrice" :min="0" disabled /></template></el-table-column>
    <el-table-column prop="Amount" label="金额" width="100"><template #default="s"><el-input-number v-model="s.row.Amount" :min="0" disabled /></template></el-table-column>

    <el-table-column label="操作" width="70"><template #default="s"><el-button link type="danger" @click="lines.splice(s.$index,1); summarize()">删</el-button></template></el-table-column>
  </el-table>
      </div>
    </template>
    <template #flow>
      <div class="vcfm sroll">
        <SailProcessProgress
          :process-instance-id="focusRow.ProcInstId"
          :biz-pk="focusRow[oidField]"
          :biz-channel="formCode"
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
import erpput from '@/widgets/officeman/uiext/selector/erp/erpput.vue'
import { loadErpProductSelector } from '@/widgets/officeman/uiext/selector/erp/api/erpSelectorApi.js'
import { ref, watch, onMounted, computed } from 'vue'
import SailProcessProgress from '@sail/components/handle/SailProcessProgress.vue'
import { hasBillFlow } from '@sail/utils/billFlow'
const props = defineProps({ page:null, api:null, bus:null, row:null, title:{ type:String, default:'采购入库' } })
const emit = defineEmits(['refresh'])
const section = ref('basic')
const formCode = 'ErpPin'
const showFlow = computed(() => hasBillFlow(focusRow.value))
const navGroups = computed(() => {
  const items = [
    { key: 'basic', label: '基本信息' },
    { key: 'lines', label: '明细行' },
  ]
  if (showFlow.value) items.push({ key: 'flow', label: '流程进度' })
  return [{ key: 'main', label: '采购入库', items }]
})
const loading = ref(false); const focusRow = ref({}); const lines = ref([]); const products = ref([])
const oidField = 'Sa_ErpPinOID'
watch(() => props.row, () => load(), { immediate: true })
onMounted(async () => { products.value = await loadErpProductSelector() })
function load() {
  section.value = 'basic'
  focusRow.value = { ...(props.row || {}) }
  const id = focusRow.value[oidField]
  if (!id) { lines.value = []; return }
  loading.value = true
  props.api.queryBizSaErpPinLines(id).then(res => { lines.value = (Array.isArray(res)?res:(res?.Records||res?.Items||res?.records||[])); loading.value = false })
    .catch(() => { loading.value = false })
}
function addLine() { lines.value.push({ LineNo: lines.value.length + 1, Count: 1, Price: 0, TaxPercent: 0, Amount: 0, TaxPrice: 0 }) }
function onPickProduct(row, id) {
  const p = products.value.find(x => String(x.id) === String(id))
  if (!p) return
  row.ProductOID = p.id
  row.ProductCode = p.code
  row.ProductName = p.name
  row.UnitName = p.unitName
  if (row.Price == null || row.Price === 0) row.Price = Number(p.purchasePrice ?? p.salePrice ?? p.price ?? 0)
  recalc(row)
}
function recalc(row) {
  const total = Number(row.Count || 0) * Number(row.Price || 0)
  row.Amount = Math.round(total * 100) / 100
  row.TaxPrice = Math.round(total * Number(row.TaxPercent || 0) / 100 * 100) / 100
  summarize()
}
function summarize() {
  const tpp = lines.value.reduce((a,x)=>a+Number(x.Amount||0),0)
  const ttp = lines.value.reduce((a,x)=>a+Number(x.TaxPrice||0),0)
  let disc = Number(focusRow.value.DiscountPrice || 0)
  const dp = Number(focusRow.value.DiscountPercent || 0)
  if ((!disc || disc<=0) && dp>0) disc = Math.round(tpp * dp) / 100
  focusRow.value.TotalCount = lines.value.reduce((a,x)=>a+Number(x.Count||0),0)
  focusRow.value.TotalProductPrice = Math.round(tpp*100)/100
  focusRow.value.TotalTaxPrice = Math.round(ttp*100)/100
  focusRow.value.DiscountPrice = disc
  focusRow.value.Amount = Math.round((tpp + ttp - disc)*100)/100
}

async function pullEnableIn() {
  const { loadErpPoEnableIn } = await import('@/widgets/officeman/uiext/selector/erp/api/erpSelectorApi.js')
  const list = await loadErpPoEnableIn({ pageSize: 100, pageNum: 1, keyword: focusRow.value.SourceBillNo || '' })
  if (!list?.length) { swal({ text: '无可用订单行', icon: 'info', button: '关闭' }); return }
  lines.value = list.map((x, i) => ({
    LineNo: i + 1,
    ProductOID: x.ProductOID || x.productOID,
    ProductCode: x.ProductCode || x.productCode,
    ProductName: x.ProductName || x.productName,
    UnitName: x.UnitName || x.unitName,
    Count: Number(x.Count || x.count || 0) - Number(x.InCount || x.inCount || 0),
    Price: x.Price ?? x.price ?? 0,
    TaxPercent: x.TaxPercent ?? x.taxPercent ?? 0,
    SourceLineOID: x.Sa_ErpPoLineOID || x.sa_ErpPoLineOID,
    SourceBillOID: x.HeaderOID || x.headerOID,
    Amount: 0, TaxPrice: 0
  }))
  lines.value.forEach(recalc)
  if (list[0]) {
    focusRow.value.SourceBillOID = list[0].HeaderOID || list[0].headerOID
    focusRow.value.PartnerOID = focusRow.value.PartnerOID
  }
}
function saveChange() {
  summarize()
  props.api.saveBizSaErpPinFull({ header: focusRow.value, lines: lines.value }).then(() => {
    swal({ text:'保存成功', icon:'info', button:'关闭' }); emit('refresh')
  }).catch(err => swal({ text: err.message || '保存失败', icon:'error', button:'关闭' }))
}
defineExpose({ saveChange })
</script>
