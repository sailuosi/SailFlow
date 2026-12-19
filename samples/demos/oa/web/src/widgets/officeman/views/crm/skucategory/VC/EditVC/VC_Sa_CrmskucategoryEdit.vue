<template>
  <div class="sku-cat-edit" v-loading="loading">
    <div class="sku-cat-edit__title">{{ title }}</div>
    <el-form class="sku-cat-edit__form" label-width="90px">
      <fminput v-model="focusRow.CategoryName" label="分类名" type="text"></fminput>
      <skucategoryput
        label="上级分类"
        labelWidth="90px"
        v-model:fk="focusRow.ParentOID"
        v-model:name="focusRow.ParentName"
        :exclude-oid="focusRow.Sa_CrmSkuCategoryOID"
      />
    </el-form>
    <div class="sku-cat-edit__footer">
      <slot name="footer" />
      <el-button type="primary" class="toolbar-action-btn toolbar-btn-primary" @click="saveChange"><SvgIcon name="fa fa-save" /> 保存</el-button>
    </div>
  </div>
</template>
<script setup>
import fminput from '@/ui/common/input/fminput.vue'
import skucategoryput from '@/widgets/officeman/uiext/selector/crm/skucategoryput.vue'
import { cloneCategoryRow, newCategoryOid } from '../../crmSkuCategoryTree.js'
import { ref, watch } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null, title:{ type:String, default:'分类信息' } })
const emit = defineEmits(['refresh'])
const loading=ref(false); const focusRow=ref({})
watch(()=>props.row, ()=>{ focusRow.value=cloneCategoryRow(props.row) }, { immediate:true, deep:true })
function errText(err){ return err?.response?.data?.Msg || err?.response?.data?.msg || err?.message || '保存失败' }
function saveChange(){
  const name = (focusRow.value.CategoryName || '').toString().trim()
  if(!name){ swal({text:'请填写分类名',icon:'error',button:'关闭'}); return }
  const p = cloneCategoryRow(focusRow.value)
  p.CategoryName = name
  if(!p.ParentOID) p.ParentOID = null
  if(!p.Sa_CrmSkuCategoryOID) p.Sa_CrmSkuCategoryOID = newCategoryOid()
  loading.value = true
  props.api.saveList([p]).then(()=>{
    loading.value = false
    swal({text:'保存成功',icon:'info',button:'关闭'})
    emit('refresh', p)
  }).catch(err=>{
    loading.value = false
    swal({text:errText(err),icon:'error',button:'关闭'})
  })
}
defineExpose({ saveChange })
</script>
<style scoped>
.sku-cat-edit { padding: 16px 20px 20px; max-width: 560px; }
.sku-cat-edit__title { font-size: 15px; font-weight: 600; color: #303133; margin-bottom: 14px; }
.sku-cat-edit__form :deep(.el-form-item) { margin-bottom: 14px; }
.sku-cat-edit__form :deep(.el-input),
.sku-cat-edit__form :deep(.searchput) { width: 100%; }
.sku-cat-edit__footer { display: flex; justify-content: flex-end; gap: 8px; padding-top: 4px; }
</style>
