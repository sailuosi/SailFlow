<template>
  <el-form-item :label="label" :label-width="labelWidth" :required="required">
    <el-select
      v-model="fk"
      filterable
      clearable
      :disabled="disabled"
      :placeholder="placeholder || ('选择' + (label || ''))"
      style="width:100%"
      @change="onChange"
      @clear="onClear"
    >
      <el-option v-for="o in options" :key="o.id" :label="optionLabel(o)" :value="o.id" />
    </el-select>
  </el-form-item>
</template>
<script setup>
import { ref, onMounted, watch } from 'vue'
import {
  loadErpProductSelector, loadErpVendorSelector, loadErpCustomerSelector,
  loadErpWarehouseSelector, loadErpAccountSelector, loadErpCategorySelector, loadErpUnitSelector
} from './api/erpSelectorApi.js'

const props = defineProps({
  kind: { type: String, required: true }, // product|vendor|customer|warehouse|account|category|unit
  label: { type: String, default: '' },
  labelWidth: { type: String, default: '110px' },
  required: { type: Boolean, default: false },
  disabled: { type: Boolean, default: false },
  placeholder: { type: String, default: '' },
  codeField: { type: String, default: 'code' },
})
const emit = defineEmits(['select', 'clear'])
const fk = defineModel('fk')
const name = defineModel('name')
const code = defineModel('code')
const extra = defineModel('extra')
const options = ref([])

const loaders = {
  product: loadErpProductSelector,
  vendor: loadErpVendorSelector,
  customer: loadErpCustomerSelector,
  warehouse: loadErpWarehouseSelector,
  account: loadErpAccountSelector,
  category: loadErpCategorySelector,
  unit: loadErpUnitSelector,
}

function optionLabel(o) {
  if (o.code) return `${o.code} ${o.name || ''}`
  return o.name || o.id
}

async function reload() {
  const fn = loaders[props.kind]
  if (!fn) { options.value = []; return }
  options.value = (await fn()) || []
}

function onChange(id) {
  const row = options.value.find(x => String(x.id) === String(id))
  if (!row) return
  name.value = row.name || ''
  if (code) code.value = row.code || ''
  extra.value = row
  emit('select', row)
}
function onClear() {
  name.value = null
  if (code) code.value = null
  extra.value = null
  emit('clear')
}

onMounted(reload)
watch(() => props.kind, reload)
</script>
