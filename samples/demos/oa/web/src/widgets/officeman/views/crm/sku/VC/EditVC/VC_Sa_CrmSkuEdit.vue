<template>
<div class="vcfm sroll" v-loading="loading">
  <el-form class="gridfm fmvcbody" label-width="110px">
    <fminput v-model="focusRow.SkuCode" label="编码" type="text"></fminput>
    <fminput v-model="focusRow.SkuName" label="名称" type="text"></fminput>
    <fminput v-model="focusRow.CategoryName" label="分类" type="text"></fminput>
    <fminput v-model="focusRow.CategoryOID" label="分类OID" type="text"></fminput>
    <fminput v-model="focusRow.Price" label="单价" type="number"></fminput>
    <fminput v-model="focusRow.Unit" label="单位" type="text"></fminput>
    <fminput v-model="focusRow.Status" label="状态1上架0下架" type="number"></fminput>
    <fminput v-model="focusRow.Description" label="描述" type="textarea"></fminput>
    <fminput v-model="focusRow.Remark" label="备注" type="textarea"></fminput>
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
  const p={ ...focusRow.value }
  if(!p.CategoryOID) p.CategoryOID=null
  if(!p.Sa_CrmSkuOID) p.Sa_CrmSkuOID=null
  props.api.saveBizSaCrmSkuList([p]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
