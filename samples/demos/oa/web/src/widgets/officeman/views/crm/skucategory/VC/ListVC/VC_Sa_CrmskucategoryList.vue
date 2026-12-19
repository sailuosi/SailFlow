<template>
  <flexpan :flex="flex" :height="height">
    <template #header>
      <teleport :to="position" :disabled="!position" v-if="!hideToolbar">
        <div class="vc-top-toolbar">
          <el-button @click="addRoot" class="toolbar-action-btn toolbar-btn-add-yellow"><SvgIcon name="fa fa-plus-circle" /> 添加</el-button>
          <el-button @click="addChild" :disabled="!selectedOid">添加下级</el-button>
          <el-button type="danger" plain @click="removeSelected" :disabled="!selectedOid">删除</el-button>
        </div>
      </teleport>
    </template>
    <template #default>
      <leftright class="sku-cat-layout" left="0 0 300px" right="1 1 auto" labelL="分类" labelR="分类信息">
        <template #lbody>
          <div class="sku-cat-tree-wrap" v-loading="loading">
            <el-input v-model="keyword" clearable placeholder="搜索分类名" class="sku-cat-search" />
            <skucategorytree
              :data="treeData"
              :current-key="selectedOid"
              :filter-text="keyword"
              @node-click="onNodeClick"
            />
          </div>
        </template>
        <template #rbody>
          <div class="sku-cat-form" v-if="formRow">
            <VC_Edit :row="formRow" :api="api" :bus="bus" :page="page" :title="formTitle" @refresh="onSaved" />
          </div>
          <div class="sku-cat-empty" v-else>请选择左侧分类，或点击添加</div>
        </template>
      </leftright>
    </template>
  </flexpan>
</template>
<script setup>
import { computed, onMounted, ref } from 'vue'
import flexpan from '@/ui/common/flexpan.vue'
import leftright from '@/ui/panels/leftright.vue'
import skucategorytree from '../uipart/skucategorytree.vue'
import VC_Edit from '../EditVC/VC_Sa_CrmskucategoryEdit.vue'
import { buildCategoryTree, cloneCategoryRow, findCategoryNode, nid } from '../../crmSkuCategoryTree.js'
const props = defineProps({ page:null, api:null, bus:null, height:null, hideToolbar:{type:Boolean,default:false}, position:null, flex:{type:Boolean,default:false}, pageSize:{type:Number,default:30} })
const loading=ref(false)
const treeData=ref([])
const keyword=ref('')
const selectedOid=ref(null)
const formRow=ref(null)
const creating=ref(false)
const formTitle=computed(()=> creating.value ? '新建分类' : '编辑分类')
function errText(err){ return err?.response?.data?.Msg || err?.response?.data?.msg || err?.message || '操作失败' }
function loadTree(keepOid){
  loading.value=true
  props.api.queryList({ conditions:[], pageSize:500, pageNum:1, page:1 }).then(res=>{
    const rows=(res.Records||res.Items||res.records||[])
    treeData.value=buildCategoryTree(rows)
    const want=nid(keepOid || selectedOid.value)
    const hit=want ? findCategoryNode(treeData.value, want) : null
    if(hit){
      selectedOid.value=hit.Sa_CrmSkuCategoryOID
      formRow.value=cloneCategoryRow(hit)
      creating.value=false
    }else if(!creating.value){
      selectedOid.value=null
      formRow.value=null
    }
    loading.value=false
  }).catch(err=>{ swal({text:errText(err),icon:'error',button:'关闭'}); loading.value=false })
}
function onNodeClick(row){
  selectedOid.value=row.Sa_CrmSkuCategoryOID
  formRow.value=cloneCategoryRow(row)
  creating.value=false
}
function addRoot(){
  selectedOid.value=null
  creating.value=true
  formRow.value={ CategoryName:'', ParentOID:null, ParentName:'' }
}
function addChild(){
  const cur=findCategoryNode(treeData.value, selectedOid.value)
  if(!cur){ swal({text:'请先选择上级分类',icon:'info',button:'关闭'}); return }
  creating.value=true
  formRow.value={ CategoryName:'', ParentOID:cur.Sa_CrmSkuCategoryOID, ParentName:cur.CategoryName || '' }
}
function onSaved(saved){
  creating.value=false
  loadTree(saved?.Sa_CrmSkuCategoryOID || selectedOid.value)
}
function removeSelected(){
  const id=selectedOid.value
  if(!id) return
  alertIsOK('确认删除？', e=>{
    if(e!=='yes') return
    const cur=findCategoryNode(treeData.value, id)
    const parentOid=cur?.ParentOID || null
    props.api.removeByIds([id]).then(()=>{
      selectedOid.value=parentOid
      formRow.value=null
      loadTree(parentOid)
    }).catch(err=>swal({text:errText(err),icon:'error',button:'关闭'}))
  }, '删除')
}
onMounted(()=>loadTree())
defineExpose({ getlist: loadTree })
</script>
<style scoped>
.sku-cat-layout { height: 100%; }
.sku-cat-search { margin-bottom: 8px; }
.sku-cat-tree-wrap { height: 100%; overflow: auto; padding: 10px 10px 12px; box-sizing: border-box; }
.sku-cat-form { height: 100%; overflow: auto; }
.sku-cat-empty { padding: 28px 20px; color: #909399; }
</style>
