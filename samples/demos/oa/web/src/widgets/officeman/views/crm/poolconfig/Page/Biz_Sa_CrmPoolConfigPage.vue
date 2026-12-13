<template>
<formcard title="公海配置" flex stretch>
  <div style="padding:16px;max-width:560px" v-loading="loading">
    <el-form label-width="140px">
      <fminput v-model="row.Enabled" label="启用(1/0)" type="number"></fminput>
      <fminput v-model="row.ContactExpireDays" label="未跟进天数" type="number"></fminput>
      <fminput v-model="row.DealExpireDays" label="未成交天数" type="number"></fminput>
      <fminput v-model="row.NotifyEnabled" label="提醒启用" type="number"></fminput>
      <fminput v-model="row.NotifyDays" label="提前提醒天数" type="number"></fminput>
      <el-button type="primary" @click="save">保存</el-button>
    </el-form>
  </div>
</formcard>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import formcard from '@/ui/panels/formcard.vue'
import fminput from '@/ui/common/input/fminput.vue'
import request from '@/utils/requestAPI6.js'
const loading=ref(false); const row=ref({})
const base='/biz/sacrmpoolconfiglist'
onMounted(()=>{
  loading.value=true
  request({ url: base+'/crm/poolconfig/get', method:'get' }).then(res=>{ row.value=res||{}; loading.value=false }).catch(()=>loading.value=false)
})
function save(){
  request({ url: base+'/crm/poolconfig/savesingleton', method:'post', data: row.value })
    .then(()=>swal({text:'保存成功',icon:'info',button:'关闭'}))
    .catch(err=>swal({text:err.message||'失败',icon:'error',button:'关闭'}))
}
</script>
