<template>
  <selectorbase
    ref="selectorbaseRef"
    :label="label"
    :prop="prop"
    :span="span"
    :labelWidth="labelWidth"
    :required="required"
    :disabled="disabled"
    :onload="loadList"
    rowKey="Sa_CrmDealOID"
    :mtype="type"
    :mwidth="width"
    :mheight="height"
    :mplacement="placement"
    :useMorePanel="true"
    mtitle="选择合同"
    v-model:fk="fk"
    v-model:name="name"
    @select="onDropdownSelect"
    @clear="onClear"
  >
    <template #tag>
      <slot>{{ name || '未选择' }}</slot>
    </template>
    <template #option="opt">
      <dealrow :row="opt.row" />
    </template>
    <template #mbody="mbp">
      <Biz_Sa_CrmDealSelect
        :param="param"
        @select="onRichSelect($event, mbp)"
        @close="mbp.close"
      />
    </template>
  </selectorbase>
</template>
<script setup>
import { ref } from 'vue'
import selectorbase from '@/ui/input/sh/selectorbase.vue'
import dealrow from './uipart/dealrow.vue'
import Biz_Sa_CrmDealSelect from '@/widgets/officeman/views/crm/deal/Page/Biz_Sa_CrmDealSelect.vue'
import { loadCrmDealSelector } from './api/crmSelectorApi.js'

const props = defineProps({
  label: { type: String, default: '合同' },
  prop: [String, Number, Array],
  span: null,
  labelWidth: { type: String, default: null },
  required: { type: Boolean, default: false },
  disabled: { type: Boolean, default: false },
  type: { type: String, default: 'popover' },
  width: { type: String, default: '720px' },
  height: null,
  placement: { type: String, default: 'bottom-end' },
  param: { type: Object, default: null },
})
const emit = defineEmits(['select', 'clear'])
const fk = defineModel('fk')
const name = defineModel('name')
const selectorbaseRef = ref(null)

function loadList(para) {
  return loadCrmDealSelector({ keyword: para?.txt || '', top: 50 })
}

function applyRow(row) {
  if (!row) return
  fk.value = row.Sa_CrmDealOID ?? null
  name.value = row.DealName || row.DealNo || ''
  emit('select', row)
}

function onDropdownSelect(row) {
  applyRow(row)
}

function onRichSelect(row, mbp) {
  applyRow(row)
  mbp?.close?.()
}

function onClear() {
  fk.value = null
  name.value = null
  emit('clear')
}

defineExpose({
  openMorePanel: () => selectorbaseRef.value?.openMorePanel?.(),
})
</script>
