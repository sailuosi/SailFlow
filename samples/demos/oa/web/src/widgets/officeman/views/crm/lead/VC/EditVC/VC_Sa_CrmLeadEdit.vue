<template>
<div class="vcfm sroll" v-loading="loading">
  <el-form class="gridfm fmvcbody" label-width="110px">
        <fminput v-model="focusRow.LeadName" label="名称" type="text"></fminput>
        <fminput v-model="focusRow.Mobile" label="手机" type="text"></fminput>
        <fminput v-model="focusRow.Source" label="来源" type="text"></fminput>
        <fminput v-model="focusRow.OwnerName" label="负责人" type="text"></fminput>
        <fminput v-model="focusRow.Converted" label="已转化" type="number"></fminput>
  </el-form>
</div>
</template>
<script setup>
import fminput from '@/ui/common/input/fminput.vue'
import { ref, watch } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null })
const emit = defineEmits(['refresh'])
const loading=ref(false); const focusRow=ref({})
const oidField='Sa_CrmLeadOID'
watch(()=>props.row, ()=>{ focusRow.value={ ...(props.row||{}) } }, { immediate:true })
function saveChange(){
  props.api.saveBizSaCrmLeadList([focusRow.value]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
