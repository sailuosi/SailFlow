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
        <vccol field="op" caption="操作" width="220px" type="text" disabled align="center" headerAlign="center">
          <template #default="cellp">
            <el-link @click="openRow(cellp.row)" style="margin-right:8px;color:#338fd1">编辑</el-link>
            <el-link v-if="isPool" @click="claim(cellp.row)" style="margin-right:8px;color:#16a34a">领取</el-link>
            <el-link v-if="!isPool" @click="release(cellp.row)" style="margin-right:8px;color:#ca8a04">放入公海</el-link>
            <el-link v-if="!isPool" @click="toggleLock(cellp.row)" style="margin-right:8px;color:#7c3aed">{{ cellp.row.LockStatus==1?'解锁':'锁定' }}</el-link>
            <el-link type="danger" @click="removeRow(cellp.row)">删除</el-link>
          </template>
        </vccol>
        <vccol field="AccountName" caption="名称" width="140px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Mobile" caption="手机" width="110px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Telephone" caption="电话" width="110px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Email" caption="邮箱" width="140px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Wechat" caption="微信" width="100px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Industry" caption="行业" width="90px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="Level" caption="等级" width="70px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="Source" caption="来源" width="70px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="DetailAddress" caption="地址" width="160px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="OwnerName" caption="负责人" width="90px" type="text" align="center" headerAlign="center"></vccol>
        <vccol field="OwnerTime" caption="负责时间" width="140px" type="datetime" align="center" headerAlign="center"></vccol>
        <vccol field="LockStatus" caption="锁定" width="60px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="DealStatus" caption="成交" width="60px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="InPool" caption="公海" width="60px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="FollowUpStatus" caption="已跟进" width="70px" type="number" align="center" headerAlign="center"></vccol>
        <vccol field="ContactLastTime" caption="最近跟进" width="140px" type="datetime" align="center" headerAlign="center"></vccol>
        <vccol field="ContactNextTime" caption="下次联系" width="140px" type="datetime" align="center" headerAlign="center"></vccol>
        <vccol field="Remark" caption="备注" width="140px" type="text" align="center" headerAlign="center"></vccol>
      </vclist>
      <el-dialog title="编辑客户" v-model="diaEditOpened" width="70%" append-to-body>
        <template #header>
          <div class="dialog-header"><span>客户</span>
            <el-button class="toolbar-action-btn toolbar-btn-primary" @click="onDialogSave"><SvgIcon name="fa fa-save" /> 保存</el-button>
          </div>
        </template>
        <VC_Edit :row="editingRow" :api="api" :bus="bus" :page="page" ref="editRef" @refresh="onSaved" />
      </el-dialog>
    </template>
  </flexpan>
</template>
<script setup>
import { ref, onMounted, computed } from 'vue'
import flexpan from '@/ui/common/flexpan.vue'
import vclist from '@/ui/common/vclist/vclist.vue'
import vccol from '@/ui/common/vclist/vccol.vue'
import VC_Edit from '../EditVC/VC_Sa_CrmAccountEdit.vue'
import { useAuthStore } from '@/store/modules/auth'
const props = defineProps({ page:null, api:null, bus:null, height:null, hideToolbar:{type:Boolean,default:false}, position:null, flex:{type:Boolean,default:false}, pageSize:{type:Number,default:30}, listFilters: { type: Object, default: null } })
const auth = useAuthStore()
const loading=ref(false); const mlist=ref([]); const total=ref(0)
const queryParams=ref({ pageSize: props.pageSize, pageNum: 1 })
const queryRowCondtions=ref([]); const diaEditOpened=ref(false); const editingRow=ref({}); const editRef=ref(null)
const oidField='Sa_CrmAccountOID'
const isPool = computed(() => String(props.listFilters?.InPool ?? '') === '1')
const getlist=()=>{
  loading.value=true
  const para={ conditions:[].concat(queryRowCondtions.value||[]), pageSize:queryParams.value.pageSize, pageNum:queryParams.value.pageNum, page:queryParams.value.pageNum, filters: props.listFilters||undefined }
  props.api.queryBizSaCrmAccountlist(para).then(res=>{ mlist.value=res.Records||res.Items||res.records||[]; total.value=res.Total??res.total??0; loading.value=false })
    .catch(err=>{ swal({text:err.message,icon:'error',button:'关闭'}); loading.value=false })
}
function ownerPayload(extra={}){ return { ownerId: auth.userInfo?.userId||'', ownerName: auth.userInfo?.userName||auth.userInfo?.realName||'', ...extra } }
function claim(row){
  props.api.claimAccount({ accountId: row[oidField], ...ownerPayload() }).then(()=>{ swal({text:'领取成功',icon:'info',button:'关闭'}); getlist() })
    .catch(err=>swal({text:err.message||'领取失败',icon:'error',button:'关闭'}))
}
function release(row){
  alertIsOK('确认放入公海？', e=>{ if(e==='yes') props.api.releaseAccount({ accountId: row[oidField] }).then(()=>getlist()).catch(err=>swal({text:err.message,icon:'error',button:'关闭'})) }, '公海')
}
function toggleLock(row){
  const locked = row.LockStatus!=1
  props.api.lockAccount({ accountId: row[oidField], locked, ...ownerPayload() }).then(()=>getlist())
    .catch(err=>swal({text:err.message||'操作失败',icon:'error',button:'关闭'}))
}
function openRow(row){ editingRow.value=row||{}; diaEditOpened.value=true }
function onBtnAddClick(){ openRow({}) }
function onDialogSave(){ editRef.value?.saveChange?.() }
function onSaved(){ diaEditOpened.value=false; getlist() }
function removeRow(row){ alertIsOK('确认删除？', e=>{ if(e==='yes') props.api.removeBizSaCrmAccountByIds([row[oidField]]).then(()=>getlist()) }, '删除') }
onMounted(()=>getlist())
defineExpose({ getlist, openRow })
</script>
