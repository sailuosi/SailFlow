<template>
<formcard title="流程表单" width="" flex stretch>
    <template #toolbar>
        <div class="sf-form-toolbar">
            <el-button :loading="loading" @click="reload">刷新</el-button>
            <el-button
                v-if="isPlatformAdmin"
                class="sf-form-toolbar__add"
                @click="onCreatePublic"
            >新建公共表单</el-button>
            <el-button class="sf-form-toolbar__add" @click="onCreateUnit">新建单位表单</el-button>
        </div>
    </template>

    <div class="sf-todo-layout">
        <OrgTreeSidePane
            storage-key="form-card"
            title="筛选"
            :default-expanded="true"
            :default-width="260"
        >
            <div class="sf-form-side">
                <div>
                    <div class="sf-form-side__label">组织筛选</div>
                    <button
                        type="button"
                        class="sf-form-side__item"
                        :class="{ 'is-active': !filterUnitId }"
                        @click="onUnitSelect(null)"
                    >
                        <span>全部组织</span>
                        <em>{{ allForms.length }}</em>
                    </button>
                    <SailOrgFilterTree :orgs="orgFlat" @select="onUnitSelect" />
                </div>
                <div>
                    <div class="sf-form-side__label">归属</div>
                    <button
                        v-for="item in authFilters"
                        :key="item.code || '__all__'"
                        type="button"
                        class="sf-form-side__item"
                        :class="{ 'is-active': authFilter === item.code }"
                        @click="authFilter = item.code"
                    >
                        <span>{{ item.name }}</span>
                        <em>{{ item.count }}</em>
                    </button>
                </div>
            </div>
        </OrgTreeSidePane>

        <div class="sf-todo-main">
            <div class="sf-todo-toolbar">
                <el-checkbox
                    :model-value="allChecked"
                    :indeterminate="someChecked && !allChecked"
                    @change="toggleAll"
                >
                    全选
                </el-checkbox>
                <el-button @click="onBatch">批处理</el-button>
                <el-input
                    v-model="keyword"
                    clearable
                    placeholder="搜索名称或编码"
                    class="sf-todo-search"
                    @keyup.enter="reloadList"
                    @clear="reloadList"
                />
                <el-button :loading="loading" @click="reloadList">查询</el-button>
            </div>

            <flexpan :flex="true" height="100%" class="sf-todo-vclist">
                <template #default="p">
                    <vclist
                        :list="mlist"
                        :total="total"
                        :para="queryParams"
                        :height="listFace === 'card' ? null : p.height"
                        :flex="true"
                        query
                        :orderCol="listFace === 'table'"
                        :stripe="true"
                        empty-text="暂无表单"
                        v-loading="loading"
                        v-model:face="listFace"
                        faceKey="SailFormList"
                        @query="onListQuery"
                    >
                        <template #card="{ list }">
                            <div v-if="!list.length" class="sf-todo-empty">暂无表单</div>
                            <div v-for="(row, idx) in list" :key="rowKey(row, idx)" class="vc-li">
                                <article class="sf-todo-card">
                                    <span class="sf-todo-card__check">
                                        <el-checkbox
                                            :model-value="isChecked(row)"
                                            @change="(val) => toggleOne(row, Boolean(val))"
                                        />
                                    </span>
                                    <div class="sf-todo-card__body">
                                        <div class="sf-todo-card__title">
                                            <span class="sf-todo-card__title-text">{{ formNameOf(row) }}</span>
                                            <span class="sf-todo-card__status" :class="authClass(row)">{{ authLabel(row) }}</span>
                                        </div>
                                        <div class="sf-todo-card__sub">
                                            <span class="sf-todo-card__meta">
                                                <span class="sf-todo-card__label">编码：</span>
                                                <span class="sf-todo-card__value">{{ field(row, 'FormCode', 'formCode') || '-' }}</span>
                                            </span>
                                            <span class="sf-todo-card__meta">
                                                <span class="sf-todo-card__label">创建人：</span>
                                                <span class="sf-todo-card__value">{{ field(row, 'CreatorName', 'creatorName', 'Creator', 'creator') || '—' }}</span>
                                            </span>
                                            <span class="sf-todo-card__meta">
                                                <span class="sf-todo-card__label">版本：</span>
                                                <span class="sf-todo-card__value">{{ field(row, 'Version', 'version') || '1' }}</span>
                                            </span>
                                        </div>
                                    </div>
                                    <div class="sf-todo-card__ops">
                                        <el-button type="primary" class="sf-todo-card__main" @click="openEditor(field(row, 'FormId', 'formId'))">编辑</el-button>
                                        <div class="sf-todo-card__links">
                                            <button type="button" class="sf-todo-card__link is-danger" @click="removeRow(row)">删除</button>
                                        </div>
                                    </div>
                                </article>
                            </div>
                        </template>
                        <vccol field="op" caption="操作" width="120px" type="text" disabled align="center" headerAlign="center">
                            <template #default="{ row }">
                                <el-link type="primary" style="margin-right: 12px;" @click="openEditor(field(row, 'FormId', 'formId'))">编辑</el-link>
                                <el-link type="danger" @click="removeRow(row)">删除</el-link>
                            </template>
                        </vccol>
                        <vccol field="FormName" caption="名称" min-width="160px" type="text" align="left" headerAlign="left">
                            <template #default="{ row }">{{ formNameOf(row) }}</template>
                        </vccol>
                        <vccol field="FormCode" caption="编码" min-width="120px" type="text" align="left" headerAlign="left">
                            <template #default="{ row }">{{ field(row, 'FormCode', 'formCode') || '-' }}</template>
                        </vccol>
                        <vccol field="AuthType" caption="归属" width="100px" type="text" align="center" headerAlign="center">
                            <template #default="{ row }">{{ authLabel(row) }}</template>
                        </vccol>
                        <vccol field="CreatorName" caption="创建人" width="110px" type="text" align="left" headerAlign="left">
                            <template #default="{ row }">{{ field(row, 'CreatorName', 'creatorName', 'Creator', 'creator') || '—' }}</template>
                        </vccol>
                        <vccol field="Version" caption="版本" width="80px" type="text" align="center" headerAlign="center">
                            <template #default="{ row }">{{ field(row, 'Version', 'version') || '1' }}</template>
                        </vccol>
                    </vclist>
                </template>
            </flexpan>
        </div>
        <SailFormEditDialog ref="editDialogRef" @saved="reload" />
    </div>
</formcard>
</template>

<script setup>
import { computed, ref, onMounted, watch } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import formcard from "@/ui/panels/formcard.vue"
import flexpan from "@/ui/common/flexpan.vue"
import vclist from "@/ui/common/vclist/vclist.vue"
import vccol from "@/ui/common/vclist/vccol.vue"
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue'
import SailOrgFilterTree from '@sail/components/shared/SailOrgFilterTree.vue'
import SailFormEditDialog from '@sail/components/designer/SailFormEditDialog.vue'
import { getUnitScopeContext } from '@sail/api/unitScope'
import { unpackSailResult, pickField } from '@sail/utils/sailResult'
import request from '@/utils/requestAPI6.js'
import * as pageAPI from "./Biz_Sail_FormListapi.js"

const loading = ref(false)
const filterUnitId = ref(null)
const unitContext = ref(null)
const listFace = ref('card')
const keyword = ref('')
const authFilter = ref('')
const allForms = ref([])
const queryParams = ref({ pageSize: 12, pageNum: 1 })
const checkedIds = ref([])
const editDialogRef = ref(null)

const isPlatformAdmin = computed(() => !!unitContext.value?.isPlatformAdmin)
const orgFlat = computed(() => {
  const orgs = unitContext.value?.orgs || unitContext.value?.units || []
  return (orgs || []).map((o) => ({
    id: String(o.id ?? o.Id ?? ''),
    parentId: o.parentId ?? o.ParentId ?? null,
    name: o.name ?? o.Name ?? o.label,
    label: o.label ?? o.name ?? o.Name
  })).filter((o) => o.id)
})

function field(row, ...keys) {
  return pickField(row, ...keys) ?? ''
}
function formNameOf(row) {
  return field(row, 'FormName', 'formName') || '-'
}
function authTypeOf(row) {
  return String(field(row, 'AuthType', 'authType') || '').toUpperCase()
}
function authLabel(row) {
  const t = authTypeOf(row)
  if (t === 'PUBLIC') return '公共'
  if (t === 'UNIT') return '单位'
  if (t === 'TEMPLATE') return '模板'
  return '待分配'
}
function authClass(row) {
  const t = authTypeOf(row)
  if (t === 'PUBLIC' || t === 'TEMPLATE') return 'is-unread'
  if (t === 'UNIT') return ''
  return 'is-run'
}
function rowKey(row, idx) {
  return String(field(row, 'FormId', 'formId') || idx)
}

function matchesUnit(row) {
  const uid = filterUnitId.value
  if (!uid) return true
  const t = authTypeOf(row)
  if (t === 'PUBLIC' || t === 'TEMPLATE') return true
  return t === 'UNIT' && String(field(row, 'AuthId', 'authId') || '') === String(uid)
}
const unitScoped = computed(() => allForms.value.filter(matchesUnit))
const authBase = computed(() => {
  const kw = keyword.value.trim().toLowerCase()
  return unitScoped.value.filter((row) => {
    if (!kw) return true
    const name = String(field(row, 'FormName', 'formName')).toLowerCase()
    const code = String(field(row, 'FormCode', 'formCode')).toLowerCase()
    return name.includes(kw) || code.includes(kw)
  })
})
const authFilters = computed(() => [
  { code: '', name: '全部', count: authBase.value.length },
  { code: 'PUBLIC', name: '公共', count: authBase.value.filter((r) => authTypeOf(r) === 'PUBLIC').length },
  { code: 'UNIT', name: '单位', count: authBase.value.filter((r) => authTypeOf(r) === 'UNIT').length },
  { code: 'NONE', name: '待分配', count: authBase.value.filter((r) => !authTypeOf(r)).length }
])
const filteredRows = computed(() => {
  if (!authFilter.value) return authBase.value
  if (authFilter.value === 'NONE') return authBase.value.filter((r) => !authTypeOf(r))
  return authBase.value.filter((r) => authTypeOf(r) === authFilter.value)
})
const total = computed(() => filteredRows.value.length)
const mlist = computed(() => {
  const start = Math.max(0, (queryParams.value.pageNum - 1) * queryParams.value.pageSize)
  return filteredRows.value.slice(start, start + queryParams.value.pageSize)
})
const pageIds = computed(() => mlist.value.map((row, idx) => rowKey(row, idx)))
const allChecked = computed(
  () => pageIds.value.length > 0 && pageIds.value.every(id => checkedIds.value.includes(id))
)
const someChecked = computed(() => pageIds.value.some(id => checkedIds.value.includes(id)))

function isChecked(row) {
  return checkedIds.value.includes(rowKey(row, 0))
}
function toggleOne(row, on) {
  const id = rowKey(row, 0)
  if (on) {
    if (!checkedIds.value.includes(id)) checkedIds.value = [...checkedIds.value, id]
  } else {
    checkedIds.value = checkedIds.value.filter(x => x !== id)
  }
}
function toggleAll(val) {
  if (val) {
    const next = new Set(checkedIds.value)
    pageIds.value.forEach(id => next.add(id))
    checkedIds.value = [...next]
  } else {
    checkedIds.value = checkedIds.value.filter(id => !pageIds.value.includes(id))
  }
}
function onBatch() {
  if (!checkedIds.value.length) {
    ElMessage.warning('请先选择表单')
    return
  }
  ElMessage.info('批量操作尚未开通')
}

function flattenOrgs(nodes, parentId = null, out = []) {
  for (const n of nodes || []) {
    const id = String(n?.Id ?? n?.id ?? '').trim()
    if (!id) continue
    const name = String(n?.Name ?? n?.name ?? n?.label ?? id)
    out.push({
      id,
      parentId: (n?.Pid ?? n?.pid ?? n?.parentId ?? parentId) || null,
      name,
      label: name
    })
    flattenOrgs(n?.Children ?? n?.children ?? [], id, out)
  }
  return out
}

async function loadOrgs() {
  try {
    const data = await getUnitScopeContext()
    const r = unpackSailResult(data)
    unitContext.value = r.entity || data?.Entity || data?.entity || { isPlatformAdmin: false, orgs: [] }
    if (orgFlat.value.length) return
  } catch {
    unitContext.value = { isPlatformAdmin: false, orgs: [] }
  }
  try {
    const tree = await request({ url: '/biz/sysorglist/tree', method: 'post' })
    const list = Array.isArray(tree) ? tree : (tree?.Data ?? tree?.data ?? tree?.Entity ?? tree?.entity ?? [])
    unitContext.value = {
      ...(unitContext.value || {}),
      orgs: flattenOrgs(Array.isArray(list) ? list : [])
    }
  } catch {
    /* keep empty; SailOrgFilterTree falls back to hrtree */
  }
}

async function loadForms() {
  loading.value = true
  try {
    const res = await pageAPI.querySailFormlist({
      pageNum: 1,
      pageSize: 5000
    })
    allForms.value = res.Records || res.Items || res.records || []
    checkedIds.value = []
  } catch (err) {
    allForms.value = []
    ElMessage.error(err?.message || String(err))
  } finally {
    loading.value = false
  }
}

function reloadList() {
  queryParams.value.pageNum = 1
}
function reload() {
  void loadForms()
}
function onListQuery() {
  checkedIds.value = []
}
function onUnitSelect(unitId) {
  filterUnitId.value = unitId
}

function onCreatePublic() {
  editDialogRef.value?.open({ authType: 'PUBLIC' })
}
function onCreateUnit() {
  editDialogRef.value?.open({ authType: 'UNIT', authId: filterUnitId.value || '' })
}
function openEditor(id) {
  editDialogRef.value?.open(id ? { formId: String(id) } : undefined)
}

async function removeRow(row) {
  const name = formNameOf(row)
  try {
    await ElMessageBox.confirm(`确认删除表单 ${name}？`, '删除表单', {
      type: 'warning',
      confirmButtonText: '删除',
      cancelButtonText: '取消'
    })
  } catch {
    return
  }
  try {
    const data = await pageAPI.removeSailForm(row)
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '删除失败')
      return
    }
    ElMessage.success('已删除')
    await loadForms()
  } catch (err) {
    ElMessage.error(err?.message || String(err))
  }
}

watch(filterUnitId, () => {
  queryParams.value.pageNum = 1
  checkedIds.value = []
})
watch([keyword, authFilter], () => {
  queryParams.value.pageNum = 1
  checkedIds.value = []
})

onMounted(() => {
  void loadOrgs()
  void loadForms()
})
</script>

<style scoped src="../../../mine/sailWorkbenchList.css"></style>
<style scoped>
.sf-form-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-form-toolbar__add {
  --el-button-text-color: #fff;
  --el-button-bg-color: #FEB75B;
  --el-button-border-color: #FEB75B;
}
.sf-form-side {
  display: flex;
  flex-direction: column;
  gap: 16px;
}
.sf-form-side__label {
  margin-bottom: 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-form-side__item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  width: 100%;
  margin-top: 4px;
  padding: 8px 10px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-regular);
  cursor: pointer;
  font-size: 13px;
  text-align: left;
}
.sf-form-side__item em {
  font-style: normal;
  color: #3b82f6;
  font-size: 12px;
}
.sf-form-side__item.is-active {
  background: #e8f1ff;
  color: #1d4ed8;
  font-weight: 600;
}
.sf-todo-layout :deep(.sail-org-filter) {
  height: auto;
  margin: 4px 0 8px;
}
</style>
