<template>
  <menupanel :title="title">
<div class="vcfm sroll" v-loading="loading">
    <el-form class="gridfm fmvcbody" label-width="110px" :disabled="disabled">
        <fminput v-model="focusRow.Ep_Code" label="编码" type="text"></fminput>
        <fminput v-model="focusRow.Ep_Name" label="名称" type="text"></fminput>
        <fminput v-model="focusRow.Ep_BarCode" label="条码" type="text"></fminput>
        <erpput kind="category" label="分类" v-model:fk="focusRow.Ep_CategoryOID" v-model:name="focusRow.Ep_CategoryName" />
        <erpput kind="unit" label="单位" v-model:fk="focusRow.Ep_UnitOID" v-model:name="focusRow.Ep_UnitName" />
        <fminput v-model="focusRow.Ep_Status" label="状态" type="number"></fminput>
        <fminput v-model="focusRow.Ep_Price" label="参考价" type="number"></fminput>
        <fminput v-model="focusRow.Ep_PurchasePrice" label="采购价" type="number"></fminput>
        <fminput v-model="focusRow.Ep_SalePrice" label="销售价" type="number"></fminput>
        <fminput v-model="focusRow.Ep_MinPrice" label="最低价" type="number"></fminput>
        <fminput v-model="focusRow.Ep_Spec" label="规格" type="text"></fminput>
        <fminput v-model="focusRow.Ep_ExpiryDay" label="保质期天" type="number"></fminput>
        <fminput v-model="focusRow.Ep_Weight" label="重量" type="number"></fminput>
        <fminput v-model="focusRow.Ep_Remark" label="备注" type="textarea"></fminput>
        <fminput v-model="focusRow.SYS_Created" label="创建日期" type="datetime" disabled></fminput>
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
import fminput from "@/ui/common/input/fminput.vue"
import erpput from '@/widgets/officeman/uiext/selector/erp/erpput.vue'
import { ref, computed, watch, onMounted } from 'vue'
import useFormEditor from "@/uiext/gene/hook/useFormEditor.js"
const props = defineProps({ title:{ type:String, default:'编辑产品' }, page: null, api: null, bus: null, disabled: { type: Boolean, default: false }, row: null, oid: null, autoLoad: { type: Boolean, default: true } })
const fmholder = useFormEditor()
const emit = defineEmits(['refresh', 'update:focusRow'])
const VCName = "VC_Sa_ErpProductEdit"
const loading = ref(false)
const focusRow = ref({})
const oidField = "Sa_ErpProductOID"
const rowpara = computed(() => props.oid || props.row?.[oidField] || null)
watch(rowpara, () => loadRow())
onMounted(() => { if (props.bus) { props.bus.initVCEdit(VCName, focusRow); props.bus.registerAction(VCName, loadRow, saveChange, null) }; if (props.autoLoad) loadRow() })
const loadRow = () => {
  if (props.row != null) { focusRow.value = props.row; fmholder.init(props.row, oidField); return }
  if (!rowpara.value) { focusRow.value = {}; return }
  loading.value = true
  props.api.queryBizSaErpProductById(rowpara.value).then((res) => { focusRow.value = res || {}; loading.value = false; fmholder.init(res, oidField) }).catch(() => { loading.value = false })
}
function saveChange() {
  const para = fmholder.compare(focusRow.value)
  const row = para || focusRow.value
  props.api.saveBizSaErpProductList([row]).then(() => { swal({ text: '保存成功', icon: 'info', button: '关闭' }); emit('refresh') })
}
defineExpose({ saveChange, loadRow, focusRow })
</script>
