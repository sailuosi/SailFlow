<template>
<menupanel :title="title">
<div class="vcfm sroll" v-loading="loading">
  <el-form class="gridfm fmvcbody" label-width="110px">
    <fminput v-model="focusRow.LeadName" label="名称" type="text"></fminput>
    <fminput v-model="focusRow.Mobile" label="手机" type="text"></fminput>
    <fminput v-model="focusRow.Telephone" label="电话" type="text"></fminput>
    <fminput v-model="focusRow.Email" label="邮箱" type="text"></fminput>
    <fminput v-model="focusRow.Wechat" label="微信" type="text"></fminput>
    <fminput v-model="focusRow.Source" label="来源" type="text"></fminput>
    <fminput v-model="focusRow.Level" label="等级" type="number"></fminput>
    <fminput v-model="focusRow.DetailAddress" label="地址" type="text"></fminput>
    <fminput v-model="focusRow.OwnerName" label="负责人" type="text"></fminput>
    <fminput v-model="focusRow.Converted" label="已转化" type="number"></fminput>
    <fminput v-model="focusRow.Remark" label="备注" type="textarea"></fminput>
  </el-form>
  <div style="margin-top:12px" v-if="focusRow.Sa_CrmLeadOID && focusRow.Converted!=1">
    <el-button type="primary" @click="convert">转化为客户</el-button>
  </div>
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
import { useAuthStore } from '@/store/modules/auth'
const props = defineProps({ page:null, api:null, bus:null, row:null, title:{ type:String, default:'编辑线索' } })
const emit = defineEmits(['refresh'])
const auth = useAuthStore()
const loading=ref(false); const focusRow=ref({})
watch(()=>props.row, ()=>{ focusRow.value={ ...(props.row||{}) } }, { immediate:true })
function saveChange(){
  props.api.saveBizSaCrmLeadList([focusRow.value]).then(()=>{ swal({text:'保存成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'保存失败',icon:'error',button:'关闭'}))
}
function convert(){
  props.api.convertLead({
    leadId: focusRow.value.Sa_CrmLeadOID,
    ownerId: auth.userInfo?.userId||'',
    ownerName: auth.userInfo?.userName||'',
    createContact: true
  }).then(()=>{ swal({text:'转化成功',icon:'info',button:'关闭'}); emit('refresh') })
    .catch(err=>swal({text:err.message||'转化失败',icon:'error',button:'关闭'}))
}
defineExpose({ saveChange })
</script>
