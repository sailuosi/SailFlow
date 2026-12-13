<template>
<menupanel :title="title">
<div class="vcfm sroll" v-loading="loading">
  <el-form class="gridfm fmvcbody" label-width="110px">
    <fminput v-model="focusRow.StageName" label="阶段名" type="text"></fminput>
    <fminput v-model="focusRow.SortNo" label="排序" type="number"></fminput>
    <fminput v-model="focusRow.WinPct" label="赢率%" type="number"></fminput>
    <fminput v-model="focusRow.StatusTypeOID" label="状态组OID" type="text"></fminput>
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
import fminput from '@/ui/common/input/fminput.vue'
import { ref, watch } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null, title:{ type:String, default:'编辑商机阶段' } })
const emit = defineEmits(['refresh'])
const loading=ref(false); const focusRow=ref({})
watch(()=>props.row, ()=>{ focusRow.value={ ...(props.row||{}) } }, { immediate:true })
function saveChange(){
  props.api.saveList([focusRow.value]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
