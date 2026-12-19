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
    rowKey="Sa_CrmSkuCategoryOID"
    :mtype="type"
    :mwidth="width"
    :mheight="height"
    :mplacement="placement"
    :useMorePanel="true"
    mtitle="选择产品分类"
    :dropdownWidth="dropdownWidth"
    v-model:fk="fk"
    v-model:name="name"
    @select="onDropdownSelect"
    @clear="onClear"
  >
    <template #tag>
      <slot>{{ name || '未选择' }}</slot>
    </template>
    <template #dropdown="dd">
      <div class="crm-skucat-drop">
        <skucategorytree
          :data="dropTree"
          :current-key="nid(fk)"
          :filter-text="dd.keyword || ''"
          @node-click="dd.select"
        />
      </div>
    </template>
    <template #mbody="mbp">
      <Biz_Sa_CrmSkuCategorySelect
        :param="selectParam"
        @select="onRichSelect($event, mbp)"
        @close="mbp.close"
      />
    </template>
  </selectorbase>
</template>
<script setup>
import { computed, ref } from 'vue'
import selectorbase from '@/ui/input/sh/selectorbase.vue'
import skucategorytree from '@/widgets/officeman/views/crm/skucategory/VC/uipart/skucategorytree.vue'
import Biz_Sa_CrmSkuCategorySelect from '@/widgets/officeman/views/crm/skucategory/Page/Biz_Sa_CrmSkuCategorySelect.vue'
import { buildCategoryTree, nid } from '@/widgets/officeman/views/crm/skucategory/crmSkuCategoryTree.js'
import { loadCrmSkuCategorySelector } from './api/crmSelectorApi.js'

const props = defineProps({
  label: { type: String, default: '产品分类' },
  prop: [String, Number, Array],
  span: null,
  labelWidth: { type: String, default: null },
  required: { type: Boolean, default: false },
  disabled: { type: Boolean, default: false },
  type: { type: String, default: 'popover' },
  width: { type: String, default: '720px' },
  height: null,
  placement: { type: String, default: 'bottom-end' },
  dropdownWidth: { type: String, default: '320px' },
  param: { type: Object, default: null },
  excludeOid: { type: [String, Object], default: null },
})
const emit = defineEmits(['select', 'clear'])
const fk = defineModel('fk')
const name = defineModel('name')
const selectorbaseRef = ref(null)
const dropRows = ref([])
const selectParam = computed(() => ({
  ...(props.param || {}),
  excludeOid: props.excludeOid || props.param?.excludeOid || null
}))
const dropTree = computed(() => buildCategoryTree(dropRows.value))

function loadList() {
  return loadCrmSkuCategorySelector({
    keyword: '',
    top: 500,
    excludeOid: selectParam.value.excludeOid
  }).then(list => {
    dropRows.value = list || []
    return dropRows.value
  })
}

function applyRow(row) {
  if (!row) return
  fk.value = row.Sa_CrmSkuCategoryOID ?? null
  name.value = row.CategoryName || ''
  emit('select', row)
}

function onDropdownSelect(row) { applyRow(row) }
function onRichSelect(row, mbp) { applyRow(row); mbp?.close?.() }
function onClear() { fk.value = null; name.value = null; emit('clear') }

defineExpose({
  openMorePanel: () => selectorbaseRef.value?.openMorePanel?.(),
})
</script>
<style scoped>
.crm-skucat-drop { max-height: 280px; overflow: auto; padding: 4px 2px; }
</style>
