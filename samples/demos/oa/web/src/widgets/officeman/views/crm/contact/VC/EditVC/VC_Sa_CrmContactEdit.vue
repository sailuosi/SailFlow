<template>
<div class="vcfm sroll" v-loading="loading">
  <el-form class="gridfm fmvcbody" label-width="110px">
    <fminput v-model="focusRow.ContactName" label="姓名" type="text"></fminput>
    <fminput v-model="focusRow.Mobile" label="手机" type="text"></fminput>
    <fminput v-model="focusRow.Title" label="职务" type="text"></fminput>
    <accountput
      label="客户"
      labelWidth="110px"
      v-model:fk="focusRow.AccountOID"
      v-model:name="focusRow.AccountName"
    />
  </el-form>
</div>
</template>
<script setup>
import fminput from '@/ui/common/input/fminput.vue'
import accountput from '@/widgets/officeman/uiext/selector/crm/accountput.vue'
import { ref, watch } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null })
const emit = defineEmits(['refresh'])
const loading=ref(false); const focusRow=ref({})
watch(()=>props.row, ()=>{ focusRow.value={ ...(props.row||{}) } }, { immediate:true })

function normalizePayload(row){
  const p = { ...row }
  if(!p.AccountOID) p.AccountOID = null
  if(!p.Sa_CrmContactOID) p.Sa_CrmContactOID = null
  return p
}

function saveChange(){
  props.api.saveBizSaCrmContactList([normalizePayload(focusRow.value)]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
