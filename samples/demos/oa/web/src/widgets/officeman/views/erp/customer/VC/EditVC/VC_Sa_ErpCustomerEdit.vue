<template>
  <menupanel :title="title">
<div class="vcfm sroll" v-loading="loading">
    <el-form class="gridfm fmvcbody" label-width="110px" :disabled="disabled">
        <fminput v-model="focusRow.Cu_Code" label="编码" type="text"></fminput>
        <fminput v-model="focusRow.Cu_Name" label="名称" type="text"></fminput>
        <fminput v-model="focusRow.Cu_Contact" label="联系人" type="text"></fminput>
        <fminput v-model="focusRow.Cu_Mobile" label="手机" type="text"></fminput>
        <fminput v-model="focusRow.Cu_Telephone" label="电话" type="text"></fminput>
        <fminput v-model="focusRow.Cu_Email" label="邮箱" type="text"></fminput>
        <fminput v-model="focusRow.Cu_Fax" label="传真" type="text"></fminput>
        <fminput v-model="focusRow.Cu_Address" label="地址" type="text"></fminput>
        <fminput v-model="focusRow.Cu_Status" label="状态" type="number"></fminput>
        <fminput v-model="focusRow.Cu_Sort" label="排序" type="number"></fminput>
        <fminput v-model="focusRow.Cu_TaxNo" label="税号" type="text"></fminput>
        <fminput v-model="focusRow.Cu_TaxPercent" label="税率%" type="number"></fminput>
        <fminput v-model="focusRow.Cu_BankName" label="开户行" type="text"></fminput>
        <fminput v-model="focusRow.Cu_BankAccount" label="银行账号" type="text"></fminput>
        <fminput v-model="focusRow.Cu_BankAddress" label="开户地址" type="text"></fminput>
        <fminput v-model="focusRow.Cu_Remark" label="备注" type="textarea"></fminput>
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
import { ref, computed, watch, onMounted } from 'vue'
import useFormEditor from "@/uiext/gene/hook/useFormEditor.js"
const props = defineProps({ title:{ type:String, default:'编辑客户' }, page: null, api: null, bus: null, disabled: { type: Boolean, default: false }, row: null, oid: null, autoLoad: { type: Boolean, default: true } })
const fmholder = useFormEditor()
const emit = defineEmits(['refresh', 'update:focusRow'])
const VCName = "VC_Sa_ErpCustomerEdit"
const loading = ref(false)
const focusRow = ref({})
const oidField = "Sa_ErpCustomerOID"
const rowpara = computed(() => props.oid || props.row?.[oidField] || null)
watch(rowpara, () => loadRow())
onMounted(() => { if (props.bus) { props.bus.initVCEdit(VCName, focusRow); props.bus.registerAction(VCName, loadRow, saveChange, null) }; if (props.autoLoad) loadRow() })
const loadRow = () => {
  if (props.row != null) { focusRow.value = props.row; fmholder.init(props.row, oidField); return }
  if (!rowpara.value) { focusRow.value = {}; return }
  loading.value = true
  props.api.queryBizSaErpCustomerById(rowpara.value).then((res) => { focusRow.value = res || {}; loading.value = false; fmholder.init(res, oidField) }).catch(() => { loading.value = false })
}
function saveChange() {
  const para = fmholder.compare(focusRow.value)
  const row = para || focusRow.value
  props.api.saveBizSaErpCustomerList([row]).then(() => { swal({ text: '保存成功', icon: 'info', button: '关闭' }); emit('refresh') })
}
defineExpose({ saveChange, loadRow, focusRow })
</script>
