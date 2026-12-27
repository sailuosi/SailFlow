<template>
  <formcard title="流程设计" width="" flex stretch>
    <template #toolbar>
      <div class="sf-proc-toolbar">
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-button @click="importDialogRef?.open()">导入</el-button>
        <el-button @click="templateDialogRef?.open()">从模板创建</el-button>
        <el-button class="sf-proc-toolbar__primary" @click="onCreate">新建流程</el-button>
      </div>
    </template>

    <div class="sf-proc" v-loading="loading">
      <OrgTreeSidePane
        storage-key="process"
        title="筛选"
        :default-expanded="true"
        :default-width="260"
      >
        <div class="sf-proc-side">
          <div>
            <div class="sf-proc-side__label">组织筛选</div>
            <button
              type="button"
              class="sf-proc-side__item"
              :class="{ 'is-active': !filterUnitId }"
              @click="onUnitSelect(null)"
            >
              <span>全部组织</span>
              <em>{{ unitScoped.length }}</em>
            </button>
            <SailOrgFilterTree :orgs="orgFlat" @select="onUnitSelect" />
          </div>
          <div>
            <div class="sf-proc-side__label">流程分类</div>
            <button
              type="button"
              class="sf-proc-side__item"
              :class="{ 'is-active': selectedCategory === null }"
              @click="selectedCategory = null"
            >
              <span>全部流程</span>
              <em>{{ countBase.length }}</em>
            </button>
            <button
              v-for="cat in categoryFilters"
              :key="cat.code || '__none__'"
              type="button"
              class="sf-proc-side__item"
              :class="{ 'is-active': selectedCategory === cat.code }"
              @click="selectedCategory = cat.code"
            >
              <span>{{ cat.name }}</span>
              <em>{{ cat.count }}</em>
            </button>
          </div>
          <div>
            <div class="sf-proc-side__label">状态</div>
            <button
              v-for="item in statusFilters"
              :key="item.code || '__all__'"
              type="button"
              class="sf-proc-side__item"
              :class="{ 'is-active': statusFilter === item.code }"
              @click="statusFilter = item.code"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <p class="sf-proc-side__note">选定单位后，公共流程和待分配流程仍显示；只隐藏其他单位的流程。</p>
        </div>
      </OrgTreeSidePane>

      <div class="sf-proc-main">
        <div class="sf-proc-listbar">
          <el-input
            v-model="keyword"
            clearable
            placeholder="搜索名称或编码"
            class="sf-proc-search"
          />
          <button
            type="button"
            class="sf-proc-chip"
            :class="{ 'is-active': quickFilter === '' }"
            @click="quickFilter = ''"
          >全部</button>
          <button
            type="button"
            class="sf-proc-chip"
            :class="{ 'is-active': quickFilter === 'biz' }"
            @click="quickFilter = 'biz'"
          >业务审批</button>
          <button
            type="button"
            class="sf-proc-chip"
            :class="{ 'is-active': quickFilter === 'seed' }"
            @click="quickFilter = 'seed'"
          >联调种子</button>
          <span class="sf-proc-scope">{{ scopeLabel }}</span>
        </div>

        <div class="sf-proc-list">
          <section v-for="group in groupedRows" :key="group.name" class="sf-proc-group">
            <header class="sf-proc-group__head">
              <h3>{{ group.name }}</h3>
              <span>{{ group.items.length }}</span>
            </header>
            <button
              v-for="row in group.items"
              :key="rowKey(row)"
              type="button"
              class="sf-proc-row"
              :class="{ 'is-active': selectedKey === rowKey(row) }"
              @click="selectedKey = rowKey(row)"
            >
              <span class="sf-proc-glyph" :class="'is-' + domainOf(row)">{{ glyphOf(row.processName) }}</span>
              <span class="sf-proc-row__body">
                <strong>{{ row.processName }}</strong>
                <small>{{ row.processCode }} · v{{ row.version }} · {{ categoryLabel(row) }}</small>
              </span>
              <span class="sf-proc-pills">
                <span class="sf-proc-tag" :class="row.enabled ? 'is-on' : 'is-off'">{{ row.enabled ? '启用' : '停用' }}</span>
                <span v-if="row.debug" class="sf-proc-tag is-debug">调试中</span>
                <span class="sf-proc-tag" :class="authTagClass(row)">{{ authLabel(row) }}</span>
              </span>
            </button>
          </section>
          <el-empty v-if="!filteredRows.length" description="当前筛选下没有流程。换一个分类、状态，或清空搜索。" :image-size="72" />
        </div>
      </div>

      <aside class="sf-proc-inspector">
        <template v-if="selected">
          <div class="sf-proc-id">
            <span class="sf-proc-glyph" :class="'is-' + domainOf(selected)">{{ glyphOf(selected.processName) }}</span>
            <div>
              <strong>{{ selected.processName }}</strong>
              <span>{{ selected.processCode }} · v{{ selected.version }}</span>
            </div>
          </div>
          <div class="sf-proc-pills is-start">
            <span class="sf-proc-tag" :class="selected.enabled ? 'is-on' : 'is-off'">{{ selected.enabled ? '启用' : '停用' }}</span>
            <span v-if="selected.debug" class="sf-proc-tag is-debug">调试中</span>
            <span class="sf-proc-tag" :class="authTagClass(selected)">{{ authLabel(selected) }}</span>
            <button
              v-if="canWrite(selected)"
              type="button"
              class="sf-proc-del"
              title="删除流程"
              :aria-label="'删除 ' + selected.processName"
              @click="onDelete(selected)"
            >
              <el-icon><Delete /></el-icon>
            </button>
          </div>
          <p v-if="!canWrite(selected)" class="sf-proc-hint">公共 / 模板流程对单位管理员只读。可查看设计，或创建本单位草稿。</p>
          <p v-else-if="!selected.authType" class="sf-proc-hint">当前归属仍是「待分配」。建议补齐公共或单位后再给业务发起。</p>
          <dl class="sf-proc-kv">
            <dt>分类</dt><dd>{{ categoryLabel(selected) }}</dd>
            <dt>归属</dt><dd>{{ authLabel(selected) }}</dd>
            <dt>状态</dt><dd>{{ selected.enabled ? '启用' : '停用' }}</dd>
            <dt>调试</dt><dd>{{ selected.debug ? '调试中，抑制门户推送' : '正常' }}</dd>
            <dt>描述</dt><dd>{{ selected.description || '—' }}</dd>
          </dl>

          <p class="sf-proc-block">配置</p>
          <el-button class="sf-proc-toolbar__primary sf-proc-blockbtn" @click="goDesigner(selected)">打开设计</el-button>
          <template v-if="canWrite(selected)">
            <div class="sf-proc-pair">
              <el-button @click="goEdit(selected)">编辑信息</el-button>
              <el-button @click="openAssignee(selected)">配置审批人</el-button>
            </div>
            <p class="sf-proc-block">运行</p>
            <div class="sf-proc-pair">
              <el-button
                :class="{ 'sf-proc-btn-warn': selected.enabled }"
                @click="setUsing(selected, selected.enabled ? 0 : 1)"
              >{{ selected.enabled ? '停用' : '启用' }}</el-button>
              <el-button
                :class="{ 'sf-proc-btn-danger': selected.debug }"
                @click="toggleDebug(selected)"
              >{{ selected.debug ? '关闭调试' : '开启调试' }}</el-button>
            </div>
            <div class="sf-proc-pair">
              <el-button @click="onUpgrade(selected)">升级版本</el-button>
              <el-button @click="goCopy(selected)">复制</el-button>
            </div>
          </template>
          <el-button v-else class="sf-proc-blockbtn" @click="goCreateUnitDraft(selected)">创建单位草稿</el-button>
        </template>
        <p v-else class="sf-proc-empty">从中间列表选一条流程，右侧进行配置。</p>
      </aside>
    </div>

    <ImportProcessDialog ref="importDialogRef" @imported="reload" />
    <TemplateGalleryDialog ref="templateDialogRef" @created="reload" />
    <SailProcessEditDialog ref="editDialogRef" @saved="reload" @deleted="reload" />
    <SailDesignerVueDialog ref="designerVueDialogRef" @saved="reload" />
    <AssigneeConfigDrawer ref="assigneeDrawerRef" />
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { Delete } from '@element-plus/icons-vue';
import formcard from '@/ui/panels/formcard.vue';
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';
import SailOrgFilterTree from '@sail/components/shared/SailOrgFilterTree.vue';
import ImportProcessDialog from '@sail/components/designer/ImportProcessDialog.vue';
import TemplateGalleryDialog from '@sail/components/designer/TemplateGalleryDialog.vue';
import SailProcessEditDialog from '@sail/components/designer/SailProcessEditDialog.vue';
import SailDesignerVueDialog from '@sail/components/designer/SailDesignerVueDialog.vue';
import AssigneeConfigDrawer from '@sail/components/designer/AssigneeConfigDrawer.vue';
import { getProcessListSimple } from '@sail/api/process';
import { setProcessDebugMode } from '@sail/api/processEdit';
import { listCategories } from '@sail/api/category';
import { getUnitScopeContext } from '@sail/api/unitScope';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import request from '@/utils/requestAPI6.js';
import * as pageAPI from './Biz_Sail_ProcessListapi.js';

defineOptions({ name: 'Biz_Sail_ProcessList' });

type ProcRow = {
  processId: string;
  processDefId: string;
  processName: string;
  processCode: string;
  version: string;
  enabled: boolean;
  debug: boolean;
  authType: string;
  authId: string;
  categoryCode: string;
  description: string;
  raw: Record<string, unknown>;
};

type CatRow = { code: string; name: string; sort: number };
type OrgFlat = { id: string; parentId?: string | null; name?: string; label?: string };

const router = useRouter();
const loading = ref(false);
const keyword = ref('');
const quickFilter = ref('');
const selectedCategory = ref<string | null>(null);
const statusFilter = ref('');
const filterUnitId = ref<string | null>(null);
const selectedKey = ref('');
const processes = ref<ProcRow[]>([]);
const categories = ref<CatRow[]>([]);
const orgFlat = ref<OrgFlat[]>([]);
const isPlatformAdmin = ref(false);

const importDialogRef = ref<{ open: () => void } | null>(null);
const templateDialogRef = ref<{ open: () => void } | null>(null);
const editDialogRef = ref<{ open: (opts: Record<string, string>) => void } | null>(null);
const designerVueDialogRef = ref<{ open: (opts: Record<string, string>) => void } | null>(null);
const assigneeDrawerRef = ref<{ open: (opts: { processId: string; version?: string }) => void } | null>(null);

function field(row: Record<string, unknown>, ...keys: string[]) {
  return pickField(row, ...keys) ?? '';
}

function mapProcess(row: Record<string, unknown>): ProcRow {
  const status = Number(field(row, 'Status', 'status') || 0);
  const debug = field(row, 'DebugMode', 'debugMode');
  return {
    processId: String(field(row, 'ProcessId', 'processId') || ''),
    processDefId: String(field(row, 'ProcessDefId', 'processDefId', 'Id', 'id') || ''),
    processName: String(field(row, 'ProcessName', 'processName') || field(row, 'ProcessId', 'processId') || ''),
    processCode: String(field(row, 'ProcessCode', 'processCode') || ''),
    version: String(field(row, 'Version', 'version') || '1'),
    enabled: status === 1,
    debug: debug === 1 || debug === '1' || debug === true,
    authType: String(field(row, 'AuthType', 'authType') || '').toUpperCase(),
    authId: String(field(row, 'AuthId', 'authId') || ''),
    categoryCode: String(field(row, 'AppType', 'appType') || '').trim(),
    description: String(field(row, 'Description', 'description') || ''),
    raw: row
  };
}

function rowKey(row: ProcRow) {
  return `${row.processId}|${row.version}`;
}

function glyphOf(name: string) {
  const hit = String(name || '').match(/[\u4e00-\u9fff]/);
  return hit ? hit[0] : (name || '?').slice(0, 1).toUpperCase();
}

function domainOf(row: ProcRow) {
  const code = (row.processCode || '').toUpperCase();
  if (code.startsWith('CRM')) return 'crm';
  if (code.startsWith('ERP')) return 'erp';
  if (code.startsWith('SEED') || code.includes('UAT') || code === 'DEMOFLOW') return 'lab';
  if (row.categoryCode) return 'demo';
  return 'oa';
}

function isSeed(row: ProcRow) {
  const code = (row.processCode || '').toUpperCase();
  return code.startsWith('SEED') || code.includes('UAT') || code === 'DEMOFLOW';
}

function categoryLabel(row: ProcRow) {
  if (!row.categoryCode) return '未分类';
  return categories.value.find((c) => c.code === row.categoryCode)?.name || row.categoryCode;
}

function authLabel(row: ProcRow) {
  if (row.authType === 'PUBLIC') return '公共';
  if (row.authType === 'UNIT') return '单位';
  if (row.authType === 'TEMPLATE') return '模板';
  return '待分配';
}

function authTagClass(row: ProcRow) {
  if (row.authType === 'PUBLIC' || row.authType === 'TEMPLATE') return 'is-public';
  if (row.authType === 'UNIT') return 'is-unit';
  return 'is-warn';
}

function canWrite(row: ProcRow) {
  if (isPlatformAdmin.value) return true;
  return row.authType !== 'PUBLIC' && row.authType !== 'TEMPLATE';
}

function matchesUnit(row: ProcRow) {
  const uid = filterUnitId.value;
  if (!uid) return true;
  if (row.authType === 'PUBLIC' || row.authType === 'TEMPLATE' || !row.authType) return true;
  return row.authType === 'UNIT' && row.authId === String(uid);
}

function matchesKeyword(row: ProcRow) {
  const kw = keyword.value.trim().toLowerCase();
  if (!kw) return true;
  return `${row.processName} ${row.processCode} ${row.processId}`.toLowerCase().includes(kw);
}

const unitScoped = computed(() => processes.value.filter(matchesUnit));

const countBase = computed(() => unitScoped.value.filter(matchesKeyword));

const categoryFilters = computed(() => {
  const counts = new Map<string, number>();
  for (const row of countBase.value) {
    const code = row.categoryCode || '';
    counts.set(code, (counts.get(code) || 0) + 1);
  }
  const rows = categories.value
    .slice()
    .sort((a, b) => a.sort - b.sort || a.name.localeCompare(b.name, 'zh'))
    .map((c) => ({ code: c.code, name: c.name, count: counts.get(c.code) || 0 }));
  if ((counts.get('') || 0) > 0 || !rows.length) {
    rows.unshift({ code: '', name: '未分类', count: counts.get('') || 0 });
  }
  return rows;
});

const statusBase = computed(() => {
  return countBase.value.filter((row) => {
    if (selectedCategory.value === null) return true;
    return (row.categoryCode || '') === selectedCategory.value;
  });
});

const statusFilters = computed(() => [
  { code: '', name: '全部', count: statusBase.value.length },
  { code: 'on', name: '启用', count: statusBase.value.filter((r) => r.enabled).length },
  { code: 'off', name: '停用', count: statusBase.value.filter((r) => !r.enabled).length },
  { code: 'debug', name: '调试中', count: statusBase.value.filter((r) => r.debug).length },
  { code: 'unassigned', name: '待分配', count: statusBase.value.filter((r) => !r.authType).length }
]);

const filteredRows = computed(() => {
  return statusBase.value.filter((row) => {
    if (statusFilter.value === 'on' && !row.enabled) return false;
    if (statusFilter.value === 'off' && row.enabled) return false;
    if (statusFilter.value === 'debug' && !row.debug) return false;
    if (statusFilter.value === 'unassigned' && row.authType) return false;
    if (quickFilter.value === 'biz' && isSeed(row)) return false;
    if (quickFilter.value === 'seed' && !isSeed(row)) return false;
    return true;
  });
});

const groupedRows = computed(() => {
  const map = new Map<string, ProcRow[]>();
  for (const row of filteredRows.value) {
    const name = categoryLabel(row);
    if (!map.has(name)) map.set(name, []);
    map.get(name)!.push(row);
  }
  return [...map.entries()].map(([name, items]) => ({ name, items }));
});

const selected = computed(() => {
  return filteredRows.value.find((row) => rowKey(row) === selectedKey.value) || filteredRows.value[0] || null;
});

const scopeLabel = computed(() => {
  const cat = selectedCategory.value === null
    ? '全部流程'
    : selectedCategory.value === ''
      ? '未分类'
      : categories.value.find((c) => c.code === selectedCategory.value)?.name || selectedCategory.value;
  return `${filterUnitId.value ? '已选单位' : '全部组织'} · ${cat} · ${filteredRows.value.length} 条`;
});

function onUnitSelect(unitId: string | null) {
  filterUnitId.value = unitId;
}

function flattenOrgs(nodes: any[], parentId: string | null = null, out: OrgFlat[] = []) {
  for (const n of nodes || []) {
    const id = String(n?.Id ?? n?.id ?? '').trim();
    if (!id) continue;
    const name = String(n?.Name ?? n?.name ?? n?.label ?? id);
    out.push({
      id,
      parentId: (n?.Pid ?? n?.pid ?? n?.parentId ?? parentId) || null,
      name,
      label: name
    });
    flattenOrgs(n?.Children ?? n?.children ?? [], id, out);
  }
  return out;
}

async function loadOrgs() {
  try {
    const data = await getUnitScopeContext();
    const r = unpackSailResult<Record<string, unknown>>(data);
    const entity = (r.entity || (data as any)?.Entity || (data as any)?.entity || {}) as Record<string, unknown>;
    isPlatformAdmin.value = !!(entity.isPlatformAdmin || entity.IsPlatformAdmin);
    const raw = (entity.orgs || entity.Orgs || entity.units || entity.Units || []) as any[];
    const mapped = (Array.isArray(raw) ? raw : [])
      .map((o) => ({
        id: String(o.id ?? o.Id ?? '').trim(),
        parentId: (o.parentId ?? o.ParentId ?? null) as string | null,
        name: String(o.name ?? o.Name ?? o.label ?? ''),
        label: String(o.label ?? o.name ?? o.Name ?? '')
      }))
      .filter((o) => o.id);
    if (mapped.length) {
      orgFlat.value = mapped;
      return;
    }
  } catch {
    isPlatformAdmin.value = false;
  }
  try {
    const tree = await request({ url: '/biz/sysorglist/tree', method: 'post' });
    const list = Array.isArray(tree) ? tree : ((tree as any)?.Data ?? (tree as any)?.data ?? (tree as any)?.Entity ?? (tree as any)?.entity ?? []);
    orgFlat.value = flattenOrgs(Array.isArray(list) ? list : []);
  } catch {
    orgFlat.value = [];
  }
}

async function loadCategories() {
  try {
    const raw = await listCategories(filterUnitId.value || undefined);
    const data = unpackSailResult<Record<string, unknown>[]>(raw);
    const list = Array.isArray(data.entity) ? data.entity : [];
    categories.value = list
      .map((row) => ({
        code: String(pickField(row, 'Code', 'code') || '').trim(),
        name: String(pickField(row, 'Name', 'name') || '').trim(),
        sort: Number(pickField(row, 'SortOrder', 'sortOrder') || 0)
      }))
      .filter((c) => c.code);
  } catch {
    categories.value = [];
  }
}

async function loadProcesses() {
  const raw = await getProcessListSimple('unit');
  const data = unpackSailResult<Record<string, unknown>[]>(raw);
  if ((raw?.Status ?? raw?.status) === -1) throw new Error(data.message || '加载流程失败');
  const list = Array.isArray(data.entity) ? data.entity : [];
  processes.value = list.map(mapProcess).filter((p) => p.processId);
}

async function reload() {
  loading.value = true;
  try {
    await Promise.all([loadCategories(), loadProcesses(), loadOrgs()]);
    if (selected.value) selectedKey.value = rowKey(selected.value);
  } catch (e: unknown) {
    processes.value = [];
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    loading.value = false;
  }
}

function onCreate() {
  editDialogRef.value?.open({ type: 'create' });
}

function goEdit(row: ProcRow) {
  editDialogRef.value?.open({
    type: 'update',
    processId: row.processId,
    version: row.version
  });
}

function goCopy(row: ProcRow) {
  router.push({
    path: '/sail/process-edit',
    query: { type: 'copy', processId: row.processId, version: row.version }
  });
}

function goDesigner(row: ProcRow) {
  designerVueDialogRef.value?.open({
    processId: row.processId,
    version: row.version
  });
}

function goCreateUnitDraft(row: ProcRow) {
  router.push({
    path: '/sail/templates',
    query: { copyFrom: row.processId, version: row.version }
  });
}

function openAssignee(row: ProcRow) {
  assigneeDrawerRef.value?.open({ processId: row.processId, version: row.version });
}

async function setUsing(row: ProcRow, usingState: number) {
  try {
    const data = await pageAPI.updateSailProcessUsingState({
      ProcessId: row.processId,
      Version: row.version,
      UsingState: usingState
    });
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '操作失败');
      return;
    }
    ElMessage.success(usingState === 1 ? '已启用' : '已停用');
    await reload();
  } catch (e) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

async function toggleDebug(row: ProcRow) {
  const on = !row.debug;
  try {
    await ElMessageBox.confirm(
      on
        ? `开启「${row.processName}」调试模式？将抑制门户待办/消息推送，测完请关闭。`
        : `关闭「${row.processName}」调试模式，恢复正常推送？`,
      on ? '开启调试' : '关闭调试',
      { type: on ? 'warning' : 'info' }
    );
  } catch {
    return;
  }
  try {
    const raw = await setProcessDebugMode({
      ProcessId: row.processId,
      Version: row.version,
      DebugMode: on
    });
    const data = unpackSailResult(raw);
    if (!data.ok) {
      ElMessage.error(data.message || '操作失败');
      return;
    }
    ElMessage.success(data.message || (on ? '已开启调试模式' : '已恢复正常模式'));
    await reload();
  } catch (e) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

async function onUpgrade(row: ProcRow) {
  try {
    await ElMessageBox.confirm(`将从版本 ${row.version} 升级到下一版本？`, '升级流程', { type: 'info' });
  } catch {
    return;
  }
  try {
    const data = await pageAPI.upgradeSailProcess({
      ProcessId: row.processId,
      Version: row.version
    });
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '升级失败');
      return;
    }
    ElMessage.success(data?.Message || data?.message || '升级成功');
    await reload();
  } catch (e) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

async function onDelete(row: ProcRow) {
  try {
    await ElMessageBox.confirm(`删除「${row.processName}」？删除后不可恢复。`, '删除流程', {
      type: 'warning',
      confirmButtonText: '删除',
      cancelButtonText: '取消'
    });
  } catch {
    return;
  }
  try {
    const data = await pageAPI.removeSailProcess(row.raw);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '删除失败');
      return;
    }
    ElMessage.success('已删除');
    selectedKey.value = '';
    await reload();
  } catch (e) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

watch(filterUnitId, () => {
  void loadCategories();
});

watch(filteredRows, (rows) => {
  if (!rows.length) {
    selectedKey.value = '';
    return;
  }
  if (!rows.some((row) => rowKey(row) === selectedKey.value)) {
    selectedKey.value = rowKey(rows[0]);
  }
});

onMounted(() => {
  void reload();
});
</script>

<style scoped>
.sf-proc-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-proc-toolbar__primary {
  --el-button-text-color: #fff;
  --el-button-bg-color: var(--oa-accent);
  --el-button-border-color: var(--oa-accent);
  --el-button-hover-text-color: #fff;
  --el-button-hover-bg-color: var(--oa-accent-2);
  --el-button-hover-border-color: var(--oa-accent-2);
}
.sf-proc {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) 332px;
  height: 100%;
  min-height: 0;
}
.sf-proc-side {
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-height: 0;
  overflow: auto;
}
.sf-proc-side__label {
  margin-bottom: 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-proc-side__item {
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
.sf-proc-side__item em {
  font-style: normal;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-proc-side__item.is-active {
  background: #eef3fb;
  color: var(--oa-accent);
  font-weight: 600;
}
.sf-proc-side__note {
  margin: 0;
  padding: 10px 12px;
  border-radius: 10px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.55;
}
.sf-proc :deep(.sail-org-filter) {
  height: auto;
  margin: 4px 0 8px;
}
.sf-proc-main {
  min-width: 0;
  min-height: 0;
  display: flex;
  flex-direction: column;
  border-left: 1px solid var(--el-border-color-lighter);
  background: #f7fafc;
}
.sf-proc-listbar {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  padding: 10px 12px;
  border-bottom: 1px solid var(--el-border-color-lighter);
  background: var(--el-bg-color);
}
.sf-proc-search { width: 240px; }
.sf-proc-chip {
  border: 0;
  background: #f3f5f9;
  color: #5d6780;
  border-radius: 999px;
  padding: 6px 12px;
  font-size: 13px;
  cursor: pointer;
}
.sf-proc-chip.is-active {
  background: var(--oa-accent);
  color: #fff;
  font-weight: 600;
}
.sf-proc-scope {
  margin-left: auto;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-proc-list {
  flex: 1;
  min-height: 0;
  overflow: auto;
  padding: 10px 12px 16px;
}
.sf-proc-group { margin-bottom: 14px; }
.sf-proc-group__head {
  display: flex;
  justify-content: space-between;
  margin: 0 2px 8px;
}
.sf-proc-group__head h3 {
  margin: 0;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-proc-group__head span {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-proc-row {
  width: 100%;
  display: grid;
  grid-template-columns: 36px minmax(0, 1fr) auto;
  gap: 10px;
  align-items: center;
  margin-bottom: 8px;
  padding: 10px 12px;
  border: 1px solid #e6e9f2;
  border-radius: 10px;
  background: #fff;
  text-align: left;
  cursor: pointer;
}
.sf-proc-row:hover { border-color: #c9d7f5; }
.sf-proc-row.is-active {
  border-color: var(--oa-accent);
  background: #eef3fb;
  box-shadow: inset 3px 0 0 var(--oa-accent);
}
.sf-proc-glyph {
  width: 36px;
  height: 36px;
  border-radius: 8px;
  display: grid;
  place-items: center;
  font-weight: 700;
  font-size: 14px;
  background: #e8f0ff;
  color: #2f6fed;
}
.sf-proc-glyph.is-oa { background: #e7f6f2; color: #0f7a6c; }
.sf-proc-glyph.is-crm { background: #efe8ff; color: #6b4cc2; }
.sf-proc-glyph.is-erp { background: #fff4e5; color: #b86a12; }
.sf-proc-glyph.is-lab,
.sf-proc-glyph.is-demo { background: #f3f5f9; color: #4d5b70; }
.sf-proc-row__body { min-width: 0; }
.sf-proc-row__body strong {
  display: block;
  font-size: 14px;
  color: var(--el-text-color-primary);
}
.sf-proc-row__body small {
  display: block;
  margin-top: 3px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-proc-pills {
  display: flex;
  gap: 6px;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
}
.sf-proc-pills.is-start { justify-content: flex-start; }
.sf-proc-tag {
  display: inline-flex;
  align-items: center;
  height: 22px;
  padding: 0 8px;
  border-radius: 999px;
  font-size: 12px;
  background: #f3f5f9;
  color: #4d5b70;
}
.sf-proc-tag.is-on { background: #e7f6f2; color: #0f7a6c; }
.sf-proc-tag.is-off { background: #f3f5f9; color: #8a93a6; }
.sf-proc-tag.is-debug { background: #fdecef; color: #b4234a; }
.sf-proc-tag.is-warn { background: #fff4e5; color: #b86a12; }
.sf-proc-tag.is-public { background: #e8f0ff; color: #2f6fed; }
.sf-proc-tag.is-unit { background: #e7f6f2; color: #0f7a6c; }
.sf-proc-inspector {
  min-width: 0;
  min-height: 0;
  overflow: auto;
  padding: 14px;
  border-left: 1px solid var(--el-border-color-lighter);
  background: var(--el-bg-color);
  display: flex;
  flex-direction: column;
  gap: 12px;
}
.sf-proc-id {
  display: grid;
  grid-template-columns: 40px minmax(0, 1fr);
  gap: 10px;
  align-items: center;
}
.sf-proc-id .sf-proc-glyph { width: 40px; height: 40px; }
.sf-proc-id strong { display: block; font-size: 16px; }
.sf-proc-id span {
  display: block;
  margin-top: 3px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-proc-del {
  width: 22px;
  height: 22px;
  padding: 0;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: var(--el-text-color-secondary);
  opacity: 0.55;
  display: inline-grid;
  place-items: center;
  cursor: pointer;
}
.sf-proc-del:hover,
.sf-proc-del:focus-visible {
  opacity: 1;
  background: #fdecef;
  color: #b4234a;
}
.sf-proc-hint {
  margin: 0;
  padding: 8px 10px;
  border-radius: 8px;
  background: #fff4e5;
  color: #b86a12;
  font-size: 12px;
  line-height: 1.5;
}
.sf-proc-kv {
  display: grid;
  grid-template-columns: 64px minmax(0, 1fr);
  gap: 7px 8px;
  margin: 0;
  font-size: 13px;
}
.sf-proc-kv dt { color: var(--el-text-color-secondary); }
.sf-proc-kv dd { margin: 0; }
.sf-proc-block {
  margin: 4px 0 0;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-proc-blockbtn { width: 100%; }
.sf-proc-pair {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
}
.sf-proc-pair .el-button { width: 100%; margin: 0; }
.sf-proc-btn-warn {
  --el-button-text-color: #c47b12;
  --el-button-bg-color: #fff4e5;
  --el-button-border-color: #efd3a4;
}
.sf-proc-btn-danger {
  --el-button-text-color: #b4234a;
  --el-button-bg-color: #fdecef;
  --el-button-border-color: #f0c2ce;
}
.sf-proc-empty {
  margin: 0;
  padding: 28px 4px;
  color: var(--el-text-color-secondary);
  font-size: 13px;
}

html.dark .sf-proc-toolbar__primary {
  --el-button-bg-color: #3d6cb3;
  --el-button-border-color: #3d6cb3;
  --el-button-hover-bg-color: #4d7cc3;
  --el-button-hover-border-color: #4d7cc3;
}
html.dark .sf-proc-side__item.is-active {
  background: #243044;
  color: #8fb0e8;
}
html.dark .sf-proc-main { background: #12141a; }
html.dark .sf-proc-chip { background: #232833; color: #b7c0d0; }
html.dark .sf-proc-chip.is-active { background: #3d6cb3; color: #fff; }
html.dark .sf-proc-row {
  background: #1c1f27;
  border-color: #2c3140;
}
html.dark .sf-proc-row.is-active {
  border-color: #8fb0e8;
  background: #243044;
  box-shadow: inset 3px 0 0 #8fb0e8;
}
html.dark .sf-proc-glyph { background: #1d2c4d; color: #7aa2ff; }
html.dark .sf-proc-glyph.is-oa { background: #16332e; color: #5dccb8; }
html.dark .sf-proc-glyph.is-crm { background: #2b2444; color: #c2b0ff; }
html.dark .sf-proc-glyph.is-erp { background: #3a2d16; color: #e0b15a; }
html.dark .sf-proc-glyph.is-lab,
html.dark .sf-proc-glyph.is-demo { background: #232833; color: #b7c0d0; }
html.dark .sf-proc-tag { background: #232833; color: #b7c0d0; }
html.dark .sf-proc-tag.is-on { background: #16332e; color: #5dccb8; }
html.dark .sf-proc-tag.is-off { background: #232833; color: #8b95a8; }
html.dark .sf-proc-tag.is-debug { background: #3a1d27; color: #f0a0b4; }
html.dark .sf-proc-tag.is-warn { background: #3a2d16; color: #e0b15a; }
html.dark .sf-proc-tag.is-public { background: #1d2c4d; color: #7aa2ff; }
html.dark .sf-proc-tag.is-unit { background: #16332e; color: #5dccb8; }
html.dark .sf-proc-hint { background: #3a2d16; color: #e0b15a; }
html.dark .sf-proc-del:hover,
html.dark .sf-proc-del:focus-visible { background: #3a1d27; color: #f0a0b4; }
html.dark .sf-proc-btn-warn {
  --el-button-text-color: #e0b15a;
  --el-button-bg-color: #3a2d16;
  --el-button-border-color: #6a5424;
}
html.dark .sf-proc-btn-danger {
  --el-button-text-color: #f0a0b4;
  --el-button-bg-color: #3a1d27;
  --el-button-border-color: #6a3142;
}

@media (max-width: 1180px) {
  .sf-proc {
    grid-template-columns: auto minmax(0, 1fr);
  }
  .sf-proc-inspector {
    grid-column: 1 / -1;
    border-left: 0;
    border-top: 1px solid var(--el-border-color-lighter);
  }
}
</style>
