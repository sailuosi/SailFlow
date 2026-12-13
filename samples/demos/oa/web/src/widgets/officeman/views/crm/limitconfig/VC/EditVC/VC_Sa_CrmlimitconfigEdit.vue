<template>
<div class="vcfm sroll" v-loading="loading">
  <el-form class="gridfm fmvcbody" label-width="110px">
    <fminput v-model="focusRow.Type" label="类型1拥有2锁定" type="number"></fminput>
    <fminput v-model="focusRow.UserIds" label="用户IDs" type="text"></fminput>
    <fminput v-model="focusRow.MaxCount" label="上限" type="number"></fminput>
    <fminput v-model="focusRow.DealCountEnabled" label="成交不计" type="number"></fminput>
  </el-form>
</div>
</template>
<script setup>
import fminput from '@/ui/common/input/fminput.vue'
import { ref, watch } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null })
const emit = defineEmits(['refresh'])
const loading=ref(false); const focusRow=ref({})
watch(()=>props.row, ()=>{ focusRow.value={ ...(props.row||{}) } }, { immediate:true })
function saveChange(){
  props.api.saveList([focusRow.value]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
