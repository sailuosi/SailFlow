<template>
  <flexpan :flex="flex" :height="height">
    <template #header>
      <teleport :to="position" :disabled="!position" v-if="!hideToolbar">
        <div class="vc-top-toolbar">
          <el-button @click="onBtnAddClick" class="toolbar-action-btn toolbar-btn-add-yellow"><SvgIcon name="fa fa-plus-circle" /> 添加</el-button>
        </div>
      </teleport>
    </template>
    <template #default="p">
      <vclist :list="mlist" :total="total" :para="queryParams" @query="getlist" :height="p.height" :flex="flex" v-loading="loading" query :maxLine="1"
        v-model:queryConditions="queryRowCondtions" :orderCol="true" :stripe="true">
        <vccol field="op" caption="操作" width="140px" type="text" disabled align="center" headerAlign="center">
          <template #default="cellp">
            <el-link @click="openRow(cellp.row)" style="margin-right:12px;color:#338fd1">编辑</el-link>
            <el-link type="danger" @click="removeRow(cellp.row)">删除</el-link>
          </template>
        </vccol>
        <vccol field="ContactName" caption="姓名" width="110px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="AccountName" caption="客户" width="140px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Mobile" caption="手机" width="110px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Telephone" caption="电话" width="110px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Email" caption="邮箱" width="140px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Wechat" caption="微信" width="100px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="QQ" caption="QQ" width="90px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Post" caption="职位" width="90px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Title" caption="称谓" width="80px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Master" caption="决策人" width="70px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="Sex" caption="性别" width="60px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="OwnerName" caption="负责人" width="90px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="ContactLastTime" caption="最近跟进" width="140px" type="datetime" align="center" headerAlign="center"></vccol>
        <vccol field="ContactNextTime" caption="下次联系" width="140px" type="datetime" align="center" headerAlign="center"></vccol>
        <vccol field="DetailAddress" caption="地址" width="160px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Remark" caption="备注" width="140px" type="text" align="center" headerAlign="center"></vccol>
      </vclist>
      <el-dialog title="编辑联系人" v-model="diaEditOpened" width="60%" append-to-body>
        <template #header>
          <div class="dialog-header"><span>联系人</span>
            <el-button class="toolbar-action-btn toolbar-btn-primary" @click="onDialogSave"><SvgIcon name="fa fa-save" /> 保存</el-button>
          </div>
        </template>
        <VC_Edit :row="editingRow" :api="api" :bus="bus" :page="page" ref="editRef" @refresh="onSaved" />
      </el-dialog>
    </template>
  </flexpan>
</template>
<script setup>
import { ref, onMounted } from 'vue'
import flexpan from '@/ui/common/flexpan.vue'
import vclist from '@/ui/common/vclist/vclist.vue'
import vccol from '@/ui/common/vclist/vccol.vue'
import VC_Edit from '../EditVC/VC_Sa_CrmContactEdit.vue'
const props = defineProps({ page:null, api:null, bus:null, height:null, hideToolbar:{type:Boolean,default:false}, position:null, flex:{type:Boolean,default:false}, pageSize:{type:Number,default:30}, listFilters: { type: Object, default: null } })
const loading=ref(false); const mlist=ref([]); const total=ref(0)
const queryParams=ref({ pageSize: props.pageSize, pageNum: 1 })
const queryRowCondtions=ref([]); const diaEditOpened=ref(false); const editingRow=ref({}); const editRef=ref(null)
const oidField='Sa_CrmContactOID'
const getlist=()=>{
  loading.value=true
  const para={ conditions:[].concat(queryRowCondtions.value||[]), pageSize:queryParams.value.pageSize, pageNum:queryParams.value.pageNum, page:queryParams.value.pageNum, filters: props.listFilters||undefined }
  props.api.queryBizSaCrmContactlist(para).then(res=>{ mlist.value=res.Records||res.Items||res.records||[]; total.value=res.Total??res.total??0; loading.value=false })
    .catch(err=>{ swal({text:err.message,icon:'error',button:'关闭'}); loading.value=false })
}
function openRow(row){ editingRow.value=row||{}; diaEditOpened.value=true }
function onBtnAddClick(){ openRow({}) }
function onDialogSave(){ editRef.value?.saveChange?.() }
function onSaved(){ diaEditOpened.value=false; getlist() }
function removeRow(row){ alertIsOK('确认删除？', e=>{ if(e==='yes') props.api.removeBizSaCrmContactByIds([row[oidField]]).then(()=>getlist()) }, '删除') }
onMounted(()=>getlist())
defineExpose({ getlist, openRow })
</script>
