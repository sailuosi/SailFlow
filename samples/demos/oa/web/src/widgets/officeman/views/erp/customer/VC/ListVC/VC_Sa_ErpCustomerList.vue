<template>
    <flexpan :flex="flex" :height="height">
        <template #header="p">
            <teleport :to="position" :disabled="!position" v-if="!hideToolbar">
                <div class="vc-top-toolbar">
                    <el-button @click="onBtnAddClick" class="toolbar-action-btn toolbar-btn-add-yellow">
                        <SvgIcon name="fa fa-plus-circle" /> 添加
                    </el-button>
                </div>
            </teleport>
        </template>
        <template #default="p">
            <vclist :list="mlist" :total="total" :para="queryParams" @query="getlist" :height="p.height"
                :flex="flex" ref="mlistvm" v-loading="loading" query :maxLine="1"
                v-model:queryConditions="queryRowCondtions" @update:focusRow="setFocusRow"
                :orderCol="true" :stripe="true">
                <vccol field="op" caption="操作" width="100px" type="text" disabled align="center" headerAlign="center">
                    <template #default="cellp">
                        <el-link class="op-edit-link" @click="openRow(cellp.row)" title="编辑" style="margin-right: 20px; color: #338fd1;">
                            <SvgIcon name="fa fa-pencil-square-o" :size="18" />
                        </el-link>
                        <el-link type="danger" @click="removeRow(cellp.row)" title="删除">
                            <SvgIcon name="fa fa-trash-o" :size="18" />
                        </el-link>
                    </template>
                </vccol>
                <vccol field="Cu_Code" caption="编码" width="120px" type="text" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_Name" caption="名称" width="180px" type="text" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_Contact" caption="联系人" width="100px" type="text" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_Mobile" caption="手机" width="120px" type="text" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_Telephone" caption="电话" width="110px" type="text" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_Email" caption="邮箱" width="140px" type="text" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_TaxNo" caption="税号" width="120px" type="text" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_TaxPercent" caption="税率%" width="80px" type="number" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_BankName" caption="开户行" width="120px" type="text" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_BankAccount" caption="账号" width="140px" type="text" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_Status" caption="状态" width="70px" type="number" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_Address" caption="地址" width="200px" type="text" align="center" headerAlign="center"></vccol>
                <vccol field="Cu_Remark" caption="备注" width="160px" type="textarea" align="center" headerAlign="center"></vccol>
                <vccol field="SYS_Created" caption="创建日期" width="168px" type="datetime" align="center" headerAlign="center"></vccol>
            </vclist>
            <el-dialog title="编辑" class="normal" v-model="diaEditOpened" width="60%" append-to-body @close="closeRowEdit">
                <template #header>
                    <div class="dialog-header">
                        <span>编辑客户</span>
                        <el-button class="toolbar-action-btn toolbar-btn-primary" @click="onDialogSave">
                            <SvgIcon name="fa fa-save" /> 保存
                        </el-button>
                    </div>
                </template>
                <livevc name="VC_Sa_ErpCustomerEdit" :row="editingRow" @close="closeRowEdit" @refresh="getlist"
                    :api="api" :bus="bus" :page="page" ref="editLiveVCRef">
                </livevc>
            </el-dialog>
        </template>
    </flexpan>
</template>
<script setup>
import { ref, computed, watch, onMounted } from 'vue'
import flexpan from "@/ui/common/flexpan.vue"
import vclist from "@/ui/common/vclist/vclist.vue"
import vccol from "@/ui/common/vclist/vccol.vue"
import livevc from "@/uiext/gene/live/livevc.vue"
import useListEditor from "@/uiext/gene/hook/listeditor.js"
const props = defineProps({
    page: null, api: null, bus: null, height: null,
    hideToolbar: { type: Boolean, default: false },
    position: null, flex: { type: Boolean, default: false },
    conditions: null, params: null, pageSize: { type: Number, default: 30 },
})
const emit = defineEmits(['update:focusRow'])
const listHolder = useListEditor()
const VCName = "VC_Sa_ErpCustomerList"
const oidField = "Sa_ErpCustomerOID"
const loading = ref(false)
const mlist = ref([])
const total = ref(0)
const queryParams = ref({ pageSize: props.pageSize, pageNum: 1 })
const focusRow = ref({})
const queryRowCondtions = ref([])
const diaEditOpened = ref(false)
const editingRow = ref({})
const editLiveVCRef = ref(null)
const listpara = computed(() => ({
    conditions: [].concat(props.conditions || []),
    pageSize: queryParams.value.pageSize,
    pageNum: queryParams.value.pageNum,
    page: queryParams.value.pageNum,
    orderByColumn: queryParams.value.orderByColumn,
    isAsc: queryParams.value.isAsc,
    dict: props.params,
}))
function setFocusRow(row) { focusRow.value = row; emit('update:focusRow', row) }
const getlist = () => {
    let para = Object.assign({}, listpara.value)
    if (Array.isArray(queryRowCondtions.value)) para.conditions = para.conditions.concat(queryRowCondtions.value)
    loading.value = true
    props.api.queryBizSaErpCustomerlist(para).then((res) => {
        mlist.value = res.Records||res.Items||res.records || []
        total.value = res.Total ?? res.total ?? 0
        listHolder.init(mlist.value, oidField)
        props.bus?.setList?.(VCName, mlist)
        loading.value = false
    }).catch((err) => { swal({ text: err.message, icon: 'error', button: '关闭' }); loading.value = false })
}
const removeRow = (row) => {
    alertIsOK('确认要操作吗？将删除当前行数据！', function (e) {
        if (e == 'yes') {
            props.api.removeBizSaErpCustomerByIds([row[oidField]]).then(() => {
                getlist(); swal({ text: '删除成功', icon: 'success', button: '关闭' })
            })
        }
    }, '删除当前行数据')
}
function openRow(row) { editingRow.value = row || {}; diaEditOpened.value = true }
function onBtnAddClick() { openRow({}) }
function closeRowEdit() { diaEditOpened.value = false; editingRow.value = {} }
function onDialogSave() {
    const vc = editLiveVCRef.value?.getVC?.() || editLiveVCRef.value
    if (vc?.saveChange) vc.saveChange()
    else getlist()
}
onMounted(() => {
    if (props.bus) props.bus.initVCList(VCName, mlist, total, focusRow)
    getlist()
})
defineExpose({ getlist, openRow })
</script>

