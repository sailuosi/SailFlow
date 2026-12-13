<template>
<menupanel :title="title">
<div class="vcfm sroll" v-loading="loading">
  <el-form class="gridfm fmvcbody" label-width="110px">
    <accountput label="客户" labelWidth="110px" v-model:fk="focusRow.AccountOID" v-model:name="focusRow.AccountName" />
    <fminput v-model="focusRow.ContactName" label="姓名" type="text"></fminput>
    <fminput v-model="focusRow.Mobile" label="手机" type="text"></fminput>
    <fminput v-model="focusRow.Telephone" label="电话" type="text"></fminput>
    <fminput v-model="focusRow.Email" label="邮箱" type="text"></fminput>
    <fminput v-model="focusRow.Wechat" label="微信" type="text"></fminput>
    <fminput v-model="focusRow.Post" label="职位" type="text"></fminput>
    <fminput v-model="focusRow.Title" label="称谓" type="text"></fminput>
    <fminput v-model="focusRow.Master" label="决策人(1/0)" type="number"></fminput>
    <fminput v-model="focusRow.OwnerName" label="负责人" type="text"></fminput>
    <fminput v-model="focusRow.Remark" label="备注" type="textarea"></fminput>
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
import accountput from '@/widgets/officeman/uiext/selector/crm/accountput.vue'
import { ref, watch } from 'vue'
const props = defineProps({ page:null, api:null, bus:null, row:null, title:{ type:String, default:'编辑联系人' } })
const emit = defineEmits(['refresh'])
const loading=ref(false); const focusRow=ref({})
watch(()=>props.row, ()=>{ focusRow.value={ ...(props.row||{}) } }, { immediate:true })
function saveChange(){
  const p={ ...focusRow.value }
  if(!p.AccountOID) p.AccountOID=null
  if(!p.Sa_CrmContactOID) p.Sa_CrmContactOID=null
  props.api.saveBizSaCrmContactList([p]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
