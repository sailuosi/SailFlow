<template>
<div class="vcfm sroll">
  <el-form class="gridfm fmvcbody" label-width="110px">
    <fminput v-model="focusRow.ReceiptNo" label="编号" type="text"></fminput>
    <fminput v-model="focusRow.DealName" label="合同" type="text"></fminput>
    <fminput v-model="focusRow.DealOID" label="合同OID" type="text"></fminput>
    <fminput v-model="focusRow.AccountName" label="客户" type="text"></fminput>
    <fminput v-model="focusRow.Amount" label="金额" type="number"></fminput>
    <fminput v-model="focusRow.PayWay" label="方式" type="number"></fminput>
    <fminput v-model="focusRow.ReceivedAt" label="收款日" type="datetime"></fminput>
    <fminput v-model="focusRow.Remark" label="备注" type="textarea"></fminput>
  </el-form>
</div>
</template>
<script setup>
import fminput from '@/ui/common/input/fminput.vue'
import { ref, watch } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null })
const emit = defineEmits(['refresh'])
const focusRow=ref({})
watch(()=>props.row, ()=>{ focusRow.value={ ...(props.row||{}) } }, { immediate:true })
function saveChange(){
  props.api.saveBizSaCrmReceiptList([focusRow.value]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
