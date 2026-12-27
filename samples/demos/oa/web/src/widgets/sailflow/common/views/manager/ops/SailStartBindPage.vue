<template>
  <formcard title="发起绑定" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-button class="sf-bind-add" @click="openCreate">新建绑定</el-button>
      </div>
    </template>

    <div class="sf-todo-layout">
      <OrgTreeSidePane
        storage-key="sail-start-bind"
        title="筛选"
        :default-expanded="true"
        :default-width="260"
      >
        <div class="sf-side">
          <div>
            <div class="sf-side__label">启用状态</div>
            <button
              v-for="item in enabledFilters"
              :key="item.code"
              type="button"
              class="sf-side__item"
              :class="{ 'is-active': enabledFilter === item.code }"
              @click="enabledFilter = item.code"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <div>
            <div class="sf-side__label">业务键</div>
            <button
              type="button"
              class="sf-side__item"
              :class="{ 'is-active': !bizFilter }"
              @click="bizFilter = ''"
            >
              <span>全部业务</span>
              <em>{{ enabledOrgScoped.length }}</em>
            </button>
            <button
              v-for="item in bizFilters"
              :key="item.code"
              type="button"
              class="sf-side__item"
              :class="{ 'is-active': bizFilter === item.code }"
              @click="bizFilter = item.code"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <div>
            <div class="sf-side__label">组织</div>
            <button
              v-for="item in orgFilters"
              :key="item.code"
              type="button"
              class="sf-side__item"
              :class="{ 'is-active': orgFilter === item.code }"
              @click="orgFilter = item.code"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <p class="sf-side__note">配置业务侧「单据填好 → 可启动哪些流程」。不驱动发起大厅。</p>
        </div>
      </OrgTreeSidePane>

      <div class="sf-todo-main">
        <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-list-alert" />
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
            placeholder="搜索业务键、流程键、别名"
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
              empty-text="暂无发起绑定"
              v-loading="loading"
              v-model:face="listFace"
              faceKey="SailStartBind"
              @query="onListQuery"
            >
              <template #card="{ list }">
                <div v-if="!list.length" class="sf-todo-empty">暂无发起绑定</div>
                <div v-for="(row, idx) in list" :key="rowKey(row, idx)" class="vc-li">
                  <article class="sf-todo-card">
                    <span class="sf-todo-card__check">
                      <el-checkbox
                        :model-value="isChecked(row)"
                        @change="(val: boolean | string | number) => toggleOne(row, Boolean(val))"
                      />
                    </span>
                    <div class="sf-todo-card__body">
                      <div class="sf-todo-card__title">
                        <span class="sf-todo-card__title-text">{{ titleOf(row) }}</span>
                        <span class="sf-todo-card__status" :class="row.Enabled === 1 ? '' : 'is-hold'">
                          {{ row.Enabled === 1 ? '启用' : '停用' }}
                        </span>
                      </div>
                      <div class="sf-todo-card__sub">
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">业务键：</span>
                          <span class="sf-todo-card__value">{{ row.BizKey || '-' }}</span>
                        </span>
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">流程键：</span>
                          <span class="sf-todo-card__value">{{ row.ProcessKey || '-' }}</span>
                        </span>
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">组织：</span>
                          <span class="sf-todo-card__value">{{ orgLabel(row) }}</span>
                        </span>
                      </div>
                      <div class="sf-todo-card__foot">
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">条件：</span>
                          <span class="sf-todo-card__value">{{ row.MatchQuery || '—' }}</span>
                        </span>
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">排序：</span>
                          <span class="sf-todo-card__value">{{ row.SortNo ?? 0 }}</span>
                        </span>
                        <span class="sf-todo-card__meta">
                          <span class="sf-todo-card__label">提示：</span>
                          <span class="sf-todo-card__value">{{ row.Tip || '—' }}</span>
                        </span>
                      </div>
                    </div>
                    <div class="sf-todo-card__ops">
                      <el-button type="primary" class="sf-todo-card__main" @click="openEdit(row)">编辑</el-button>
                      <div class="sf-todo-card__links">
                        <button type="button" class="sf-todo-card__link is-danger" @click="onDelete(row)">删除</button>
                      </div>
                    </div>
                  </article>
                </div>
              </template>
              <vccol field="op" caption="操作" width="120px" type="text" disabled align="center" headerAlign="center">
                <template #default="{ row }">
                  <el-link type="primary" style="margin-right: 12px;" @click="openEdit(row)">编辑</el-link>
                  <el-link type="danger" @click="onDelete(row)">删除</el-link>
                </template>
              </vccol>
              <vccol field="SortNo" caption="排序" width="70px" type="text" align="center" headerAlign="center" />
              <vccol field="BizKey" caption="业务键" width="120px" type="text" align="left" headerAlign="left" />
              <vccol field="ProcessKey" caption="流程键" min-width="140px" type="text" align="left" headerAlign="left" />
              <vccol field="Alias" caption="别名" width="120px" type="text" align="left" headerAlign="left">
                <template #default="{ row }">{{ row.Alias || '—' }}</template>
              </vccol>
              <vccol field="OrgId" caption="组织" width="120px" type="text" align="left" headerAlign="left">
                <template #default="{ row }">{{ orgLabel(row) }}</template>
              </vccol>
              <vccol field="MatchQuery" caption="条件" min-width="120px" type="text" align="left" headerAlign="left">
                <template #default="{ row }">{{ row.MatchQuery || '—' }}</template>
              </vccol>
              <vccol field="Enabled" caption="启用" width="70px" type="text" disabled align="center" headerAlign="center">
                <template #default="{ row }">
                  <el-tag :type="row.Enabled === 1 ? 'success' : 'info'" size="small" effect="plain">
                    {{ row.Enabled === 1 ? '是' : '否' }}
                  </el-tag>
                </template>
              </vccol>
              <vccol field="Tip" caption="提示" min-width="120px" type="text" align="left" headerAlign="left" />
            </vclist>
          </template>
        </flexpan>
      </div>
    </div>

    <el-dialog
      v-model="dlg"
      :title="draft.Id ? '编辑发起绑定' : '新建发起绑定'"
      width="640px"
      destroy-on-close
    >
      <el-form label-width="120px">
        <el-form-item label="业务键" required>
          <el-input v-model="draft.BizKey" placeholder="如 CrmDeal / TimeOff" />
        </el-form-item>
        <el-form-item label="流程键" required>
          <el-select
            v-model="draft.ProcessKey"
            filterable
            clearable
            allow-create
            default-first-option
            placeholder="选择或输入 ProcessCode"
            style="width: 100%"
          >
            <el-option
              v-for="p in processOptions"
              :key="p.code"
              :label="p.label"
              :value="p.code"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="排序号">
          <el-input-number v-model="draft.SortNo" :min="0" />
        </el-form-item>
        <el-form-item label="组织 OrgId">
          <el-input v-model="draft.OrgId" clearable placeholder="空=公共边" />
        </el-form-item>
        <el-form-item label="匹配条件">
          <el-input v-model="draft.MatchQuery" clearable placeholder="a=1&amp;b=2" />
        </el-form-item>
        <el-form-item label="默认启动参数">
          <el-input v-model="draft.DefaultStartParams" clearable placeholder="x=1&amp;y=2" />
        </el-form-item>
        <el-form-item label="别名">
          <el-input v-model="draft.Alias" clearable placeholder="单选展示名" />
        </el-form-item>
        <el-form-item label="启用">
          <el-switch v-model="enabledSwitch" />
        </el-form-item>
        <el-form-item label="提示">
          <el-input v-model="draft.Tip" clearable />
        </el-form-item>
        <el-form-item label="说明">
          <el-input v-model="draft.Description" type="textarea" :rows="3" />
        </el-form-item>
        <el-form-item label="备注">
          <el-input v-model="draft.Remark" clearable />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dlg = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="onSave">保存</el-button>
      </template>
    </el-dialog>
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';
import { getProcessListSimple } from '@sail/api/process';
import {
  deleteStartBinds,
  listStartBinds,
  saveStartBind,
  type StartBindRow
} from '@sail/api/startBind';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'SailStartBindPage' });

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const allRows = ref<StartBindRow[]>([]);
const keyword = ref('');
const enabledFilter = ref('all');
const bizFilter = ref('');
const orgFilter = ref('all');
const listFace = ref('card');
const queryParams = ref({ pageSize: 12, pageNum: 1 });
const checkedIds = ref<string[]>([]);
const dlg = ref(false);
const processOptions = ref<Array<{ code: string; label: string }>>([]);

const draft = reactive<StartBindRow>({
  BizKey: '',
  ProcessKey: '',
  SortNo: 0,
  OrgId: '',
  MatchQuery: '',
  Alias: '',
  Enabled: 1,
  DefaultStartParams: '',
  Tip: '',
  Description: '',
  Remark: ''
});

const enabledSwitch = computed({
  get: () => draft.Enabled !== 0,
  set: (v: boolean) => {
    draft.Enabled = v ? 1 : 0;
  }
});

function normalize(raw: Record<string, unknown>): StartBindRow {
  return {
    Id: String(pickField(raw, 'Id', 'id') ?? ''),
    BizKey: String(pickField(raw, 'BizKey', 'bizKey') ?? ''),
    ProcessKey: String(pickField(raw, 'ProcessKey', 'processKey') ?? ''),
    SortNo: Number(pickField(raw, 'SortNo', 'sortNo') ?? 0),
    OrgId: String(pickField(raw, 'OrgId', 'orgId') ?? ''),
    MatchQuery: String(pickField(raw, 'MatchQuery', 'matchQuery') ?? ''),
    Alias: String(pickField(raw, 'Alias', 'alias') ?? ''),
    Enabled: Number(pickField(raw, 'Enabled', 'enabled') ?? 1),
    DefaultStartParams: String(pickField(raw, 'DefaultStartParams', 'defaultStartParams') ?? ''),
    Tip: String(pickField(raw, 'Tip', 'tip') ?? ''),
    Description: String(pickField(raw, 'Description', 'description') ?? ''),
    Remark: String(pickField(raw, 'Remark', 'remark') ?? '')
  };
}

function rowKey(row: StartBindRow, idx: number) {
  return String(row.Id || `${row.BizKey}-${row.ProcessKey}-${idx}`);
}
function titleOf(row: StartBindRow) {
  return row.Alias || `${row.BizKey || '-'} → ${row.ProcessKey || '-'}`;
}
function orgLabel(row: StartBindRow) {
  return row.OrgId ? row.OrgId : '（公共）';
}
function matchesKeyword(row: StartBindRow) {
  const kw = keyword.value.trim().toLowerCase();
  if (!kw) return true;
  const blob = [row.BizKey, row.ProcessKey, row.Alias, row.OrgId, row.MatchQuery, row.Tip].join(' ').toLowerCase();
  return blob.includes(kw);
}
function matchesEnabled(row: StartBindRow) {
  if (enabledFilter.value === 'on') return row.Enabled === 1;
  if (enabledFilter.value === 'off') return row.Enabled !== 1;
  return true;
}
function matchesOrg(row: StartBindRow) {
  if (orgFilter.value === 'all') return true;
  if (orgFilter.value === 'public') return !row.OrgId;
  return String(row.OrgId || '') === orgFilter.value;
}

const keywordScoped = computed(() => allRows.value.filter(matchesKeyword));
const enabledBase = computed(() => keywordScoped.value.filter(matchesOrg));
const orgBase = computed(() => keywordScoped.value.filter(matchesEnabled));
const enabledOrgScoped = computed(() => keywordScoped.value.filter((row) => matchesEnabled(row) && matchesOrg(row)));
const enabledFilters = computed(() => {
  const rows = enabledBase.value;
  return [
    { code: 'all', name: '全部', count: rows.length },
    { code: 'on', name: '启用', count: rows.filter((r) => r.Enabled === 1).length },
    { code: 'off', name: '停用', count: rows.filter((r) => r.Enabled !== 1).length }
  ];
});
const bizFilters = computed(() => {
  const rows = enabledOrgScoped.value;
  const codes = Array.from(new Set(rows.map((r) => String(r.BizKey || '').trim()).filter(Boolean)));
  return codes.map((code) => ({
    code,
    name: code,
    count: rows.filter((r) => r.BizKey === code).length
  }));
});
const orgFilters = computed(() => {
  const rows = orgBase.value.filter((row) => !bizFilter.value || row.BizKey === bizFilter.value);
  const orgs = Array.from(new Set(rows.map((r) => String(r.OrgId || '').trim()).filter(Boolean)));
  return [
    { code: 'all', name: '全部组织', count: rows.length },
    { code: 'public', name: '公共', count: rows.filter((r) => !r.OrgId).length },
    ...orgs.map((code) => ({
      code,
      name: code,
      count: rows.filter((r) => r.OrgId === code).length
    }))
  ];
});
const filteredRows = computed(() => {
  return enabledOrgScoped.value.filter((row) => !bizFilter.value || row.BizKey === bizFilter.value);
});
const total = computed(() => filteredRows.value.length);
const mlist = computed(() => {
  const start = Math.max(0, (queryParams.value.pageNum - 1) * queryParams.value.pageSize);
  return filteredRows.value.slice(start, start + queryParams.value.pageSize);
});
const pageIds = computed(() => mlist.value.map((row, idx) => rowKey(row, idx)));
const allChecked = computed(
  () => pageIds.value.length > 0 && pageIds.value.every(id => checkedIds.value.includes(id))
);
const someChecked = computed(() => pageIds.value.some(id => checkedIds.value.includes(id)));

function isChecked(row: StartBindRow) {
  return checkedIds.value.includes(rowKey(row, 0));
}
function toggleOne(row: StartBindRow, on: boolean) {
  const id = rowKey(row, 0);
  if (on) {
    if (!checkedIds.value.includes(id)) checkedIds.value = [...checkedIds.value, id];
  } else {
    checkedIds.value = checkedIds.value.filter(x => x !== id);
  }
}
function toggleAll(val: boolean | string | number) {
  if (val) {
    const next = new Set(checkedIds.value);
    pageIds.value.forEach(id => next.add(id));
    checkedIds.value = [...next];
  } else {
    checkedIds.value = checkedIds.value.filter(id => !pageIds.value.includes(id));
  }
}
function onBatch() {
  if (!checkedIds.value.length) {
    ElMessage.warning('请先选择绑定');
    return;
  }
  ElMessage.info('批量操作尚未开通');
}

async function reload() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listStartBinds({});
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    if ((data as any)?.Status === -1 || (data as any)?.status === -1) {
      err.value = r.message || '加载失败';
      allRows.value = [];
      return;
    }
    const list = Array.isArray(r.entity) ? r.entity : [];
    allRows.value = list.map((x) => normalize(x as Record<string, unknown>));
    checkedIds.value = [];
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    allRows.value = [];
  } finally {
    loading.value = false;
  }
}

async function loadProcesses() {
  try {
    const data = await getProcessListSimple();
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    const list = Array.isArray(r.entity) ? r.entity : Array.isArray(data) ? (data as any[]) : [];
    const opts: Array<{ code: string; label: string }> = [];
    const seen = new Set<string>();
    for (const raw of list) {
      const p = raw as Record<string, unknown>;
      const code = String(pickField(p, 'ProcessCode', 'processCode') || '').trim();
      if (!code || seen.has(code)) continue;
      seen.add(code);
      const name = String(pickField(p, 'ProcessName', 'processName') || code);
      opts.push({ code, label: `${name}（${code}）` });
    }
    processOptions.value = opts;
  } catch {
    processOptions.value = [];
  }
}

function reloadList() {
  queryParams.value.pageNum = 1;
}
function onListQuery() {
  checkedIds.value = [];
}

function resetDraft() {
  draft.Id = undefined;
  draft.BizKey = '';
  draft.ProcessKey = '';
  draft.SortNo = 0;
  draft.OrgId = '';
  draft.MatchQuery = '';
  draft.Alias = '';
  draft.Enabled = 1;
  draft.DefaultStartParams = '';
  draft.Tip = '';
  draft.Description = '';
  draft.Remark = '';
}

function openCreate() {
  resetDraft();
  dlg.value = true;
}

function openEdit(row: StartBindRow) {
  Object.assign(draft, {
    ...row,
    SortNo: Number(row.SortNo ?? 0),
    Enabled: row.Enabled === 0 ? 0 : 1
  });
  dlg.value = true;
}

async function onSave() {
  if (!String(draft.BizKey || '').trim() || !String(draft.ProcessKey || '').trim()) {
    ElMessage.warning('请填写业务键与流程键');
    return;
  }
  saving.value = true;
  try {
    const payload: StartBindRow = {
      ...draft,
      Id: draft.Id || undefined,
      BizKey: String(draft.BizKey).trim(),
      ProcessKey: String(draft.ProcessKey).trim(),
      OrgId: String(draft.OrgId || '').trim(),
      Enabled: draft.Enabled === 0 ? 0 : 1
    };
    if (!payload.Id) delete payload.Id;
    const data = await saveStartBind(payload);
    const r = unpackSailResult(data);
    if ((data as any)?.Status === -1 || (data as any)?.status === -1) {
      ElMessage.error(r.message || '保存失败');
      return;
    }
    ElMessage.success(r.message || '已保存');
    dlg.value = false;
    await reload();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function onDelete(row: StartBindRow) {
  const id = String(row.Id || '').trim();
  if (!id) return;
  try {
    await ElMessageBox.confirm(`删除绑定「${row.BizKey} → ${row.ProcessKey}」？`, '确认', {
      type: 'warning'
    });
  } catch {
    return;
  }
  try {
    const data = await deleteStartBinds([id]);
    const r = unpackSailResult(data);
    if ((data as any)?.Status === -1 || (data as any)?.status === -1) {
      ElMessage.error(r.message || '删除失败');
      return;
    }
    ElMessage.success('已删除');
    await reload();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

watch([keyword, enabledFilter, bizFilter, orgFilter], () => {
  queryParams.value.pageNum = 1;
  checkedIds.value = [];
});

onMounted(async () => {
  await loadProcesses();
  await reload();
});
</script>

<style scoped src="../../mine/sailWorkbenchList.css"></style>
<style scoped>
.sf-bind-add {
  --el-button-text-color: #fff;
  --el-button-bg-color: #FEB75B;
  --el-button-border-color: #FEB75B;
}
.sf-side {
  display: flex;
  flex-direction: column;
  gap: 16px;
}
.sf-side__label {
  margin-bottom: 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-side__item {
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
.sf-side__item em {
  font-style: normal;
  color: #3b82f6;
  font-size: 12px;
}
.sf-side__item.is-active {
  background: #e8f1ff;
  color: #1d4ed8;
  font-weight: 600;
}
.sf-side__note {
  margin: 0;
  font-size: 12px;
  line-height: 1.5;
  color: #9aa2b1;
}
.sf-list-alert {
  margin-bottom: 10px;
}
</style>
