<template>
<div class="vcfm sroll" v-loading="loading">
  <el-form class="gridfm fmvcbody" label-width="110px">
    <fminput v-model="focusRow.BizKind" label="对象(account/opp/deal/lead/contact)" type="text"></fminput>
    <fminput v-model="focusRow.BizType" label="BizType数字" type="number"></fminput>
    <fminput v-model="focusRow.BizOID" label="对象OID" type="text"></fminput>
    <fminput v-model="focusRow.FollowType" label="跟进方式" type="number"></fminput>
    <fminput v-model="focusRow.Content" label="内容" type="textarea"></fminput>
    <fminput v-model="focusRow.OwnerName" label="跟进人" type="text"></fminput>
    <fminput v-model="focusRow.NextAt" label="下次跟进" type="datetime"></fminput>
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
  if(!p.BizOID) p.BizOID=null
  if(!p.Sa_CrmFollowOID) p.Sa_CrmFollowOID=null
  props.api.saveBizSaCrmFollowList([p]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
