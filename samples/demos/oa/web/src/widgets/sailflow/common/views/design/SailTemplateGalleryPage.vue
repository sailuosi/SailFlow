<template>
  <formcard title="流程模板中心" width="" flex stretch>
    <template #toolbar>
      <div class="sf-tpl-toolbar">
        <el-button @click="router.push('/sail/processes')">流程设计</el-button>
        <el-button :loading="loadingCatalog" @click="loadCatalog">刷新目录</el-button>
        <el-button @click="router.push('/sail/designer')">打开设计器</el-button>
      </div>
    </template>

    <div class="sf-tpl" v-loading="loadingCatalog || creating">
      <OrgTreeSidePane
        storage-key="templates"
        title="筛选"
        :default-expanded="true"
        :default-width="260"
      >
        <div class="sf-tpl-side">
          <div>
            <div class="sf-tpl-side__label">来源</div>
            <button
              type="button"
              class="sf-tpl-side__item"
              :class="{ 'is-active': source === 'catalog' }"
              @click="source = 'catalog'"
            >
              <span>已发布目录</span>
              <em>{{ catalogRows.length }}</em>
            </button>
            <button
              type="button"
              class="sf-tpl-side__item"
              :class="{ 'is-active': source === 'std' }"
              @click="source = 'std'"
            >
              <span>标准图种</span>
              <em>{{ STD_TEMPLATES.length }}</em>
            </button>
            <button
              type="button"
              class="sf-tpl-side__item"
              :class="{ 'is-active': source === 'biz' }"
              @click="source = 'biz'"
            >
              <span>业务样例</span>
              <em>{{ BIZ_TEMPLATES.length }}</em>
            </button>
          </div>
          <template v-if="source === 'catalog'">
            <div>
              <div class="sf-tpl-side__label">分类</div>
              <button
                type="button"
                class="sf-tpl-side__item"
                :class="{ 'is-active': selectedCategory === null }"
                @click="selectedCategory = null"
              >
                <span>全部流程</span>
                <em>{{ catalogKeyworded.length }}</em>
              </button>
              <button
                v-for="cat in categoryFilters"
                :key="cat.code || '__none__'"
                type="button"
                class="sf-tpl-side__item"
                :class="{ 'is-active': selectedCategory === cat.code }"
                @click="selectedCategory = cat.code"
              >
                <span>{{ cat.name }}</span>
                <em>{{ cat.count }}</em>
              </button>
            </div>
            <div>
              <div class="sf-tpl-side__label">归属</div>
              <button
                v-for="item in authFilters"
                :key="item.code || '__all__'"
                type="button"
                class="sf-tpl-side__item"
                :class="{ 'is-active': authFilter === item.code }"
                @click="authFilter = item.code"
              >
                <span>{{ item.name }}</span>
                <em>{{ item.count }}</em>
              </button>
            </div>
            <div>
              <div class="sf-tpl-side__label">状态</div>
              <button
                v-for="item in statusFilters"
                :key="item.code || '__all__'"
                type="button"
                class="sf-tpl-side__item"
                :class="{ 'is-active': statusFilter === item.code }"
                @click="statusFilter = item.code"
              >
                <span>{{ item.name }}</span>
                <em>{{ item.count }}</em>
              </button>
            </div>
          </template>
          <p class="sf-tpl-side__note">
            目录里的 TEMPLATE / PUBLIC 是单位草稿的来源。归属为空时显示「待分配」，仍可创建单位草稿。
          </p>
        </div>
      </OrgTreeSidePane>

      <div class="sf-tpl-main">
        <div class="sf-tpl-listbar">
          <el-input
            v-model="keyword"
            clearable
            :placeholder="source === 'catalog' ? '搜索名称或编码' : '搜索图种名称'"
            class="sf-tpl-search"
          />
          <template v-if="source === 'catalog'">
            <button
              type="button"
              class="sf-tpl-chip"
              :class="{ 'is-active': quickFilter === '' }"
              @click="quickFilter = ''"
            >全部</button>
            <button
              type="button"
              class="sf-tpl-chip"
              :class="{ 'is-active': quickFilter === 'biz' }"
              @click="quickFilter = 'biz'"
            >业务审批</button>
            <button
              type="button"
              class="sf-tpl-chip"
              :class="{ 'is-active': quickFilter === 'seed' }"
              @click="quickFilter = 'seed'"
            >联调种子</button>
          </template>
          <span class="sf-tpl-scope">{{ scopeLabel }}</span>
        </div>

        <div v-if="source === 'catalog'" class="sf-tpl-list">
          <section v-for="group in groupedRows" :key="group.name" class="sf-tpl-group">
            <header class="sf-tpl-group__head">
              <h3>{{ group.name }}</h3>
              <span>{{ group.items.length }}</span>
            </header>
            <button
              v-for="row in group.items"
              :key="rowKey(row)"
              type="button"
              class="sf-tpl-row"
              :class="{ 'is-active': selectedKey === rowKey(row) }"
              @click="selectedKey = rowKey(row)"
            >
              <span class="sf-tpl-glyph" :class="'is-' + domainOf(row)">{{ glyphOf(row.processName) }}</span>
              <span class="sf-tpl-row__body">
                <strong>{{ row.processName }}</strong>
                <small>{{ row.processCode }} · v{{ row.version }} · {{ categoryLabel(row) }}</small>
              </span>
              <span class="sf-tpl-pills">
                <span class="sf-tpl-tag" :class="row.enabled ? 'is-on' : 'is-off'">{{ row.enabled ? '启用' : '停用' }}</span>
                <span class="sf-tpl-tag" :class="authTagClass(row)">{{ authLabel(row) }}</span>
              </span>
            </button>
          </section>
          <el-empty
            v-if="!filteredRows.length"
            description="当前筛选下没有模板。换一个分类、归属、状态，或清空搜索。"
            :image-size="72"
          />
        </div>

        <div v-else class="sf-tpl-gallery">
          <button
            v-for="item in visibleTemplates"
            :key="item.name"
            type="button"
            class="sf-tpl-card"
            :class="{ 'is-active': selectedTplName === item.name }"
            :disabled="creating"
            @click="selectedTplName = item.name"
          >
            <span class="sf-tpl-glyph" :class="source === 'biz' ? 'is-oa' : 'is-demo'">{{ glyphOf(item.label) }}</span>
            <strong>{{ item.label }}</strong>
            <small>{{ item.name }}</small>
            <em>{{ item.hint }}</em>
          </button>
          <el-empty
            v-if="!visibleTemplates.length"
            description="没有匹配的图种。清空搜索后再试。"
            :image-size="72"
          />
        </div>
      </div>

      <aside class="sf-tpl-inspector">
        <template v-if="source === 'catalog' && selected">
          <div class="sf-tpl-id">
            <span class="sf-tpl-glyph" :class="'is-' + domainOf(selected)">{{ glyphOf(selected.processName) }}</span>
            <div>
              <strong>{{ selected.processName }}</strong>
              <span>{{ selected.processCode }} · v{{ selected.version }}</span>
            </div>
          </div>
          <div class="sf-tpl-pills is-start">
            <span class="sf-tpl-tag" :class="selected.enabled ? 'is-on' : 'is-off'">{{ selected.enabled ? '启用' : '停用' }}</span>
            <span class="sf-tpl-tag" :class="authTagClass(selected)">{{ authLabel(selected) }}</span>
          </div>
          <p v-if="!isPlatformAdmin" class="sf-tpl-hint">公共 / 模板流程对单位管理员只读。可查看设计，或创建本单位草稿。</p>
          <p v-else-if="!selected.authType" class="sf-tpl-hint">当前归属仍是「待分配」。可先创建单位草稿，再在流程设计里补归属。</p>
          <dl class="sf-tpl-kv">
            <dt>分类</dt><dd>{{ categoryLabel(selected) }}</dd>
            <dt>归属</dt><dd>{{ authLabel(selected) }}</dd>
            <dt>状态</dt><dd>{{ selected.enabled ? '启用' : '停用' }}</dd>
            <dt>用途</dt><dd>{{ selected.description || '单位草稿来源' }}</dd>
          </dl>

          <p class="sf-tpl-block">落到单位</p>
          <el-button
            class="sf-tpl-toolbar__primary sf-tpl-blockbtn"
            :disabled="!selected.enabled"
            @click="openCopy(selected)"
          >创建单位草稿</el-button>
          <p class="sf-tpl-note">创建后写入 AuthType=UNIT，再进入编辑页补业务标识。</p>

          <p class="sf-tpl-block">源流程</p>
          <div v-if="isPlatformAdmin" class="sf-tpl-pair">
            <el-button @click="goEdit(selected)">编辑</el-button>
            <el-button @click="goDesigner(selected)">打开设计</el-button>
          </div>
          <el-button v-else class="sf-tpl-blockbtn" @click="goDesigner(selected)">查看设计</el-button>
        </template>

        <template v-else-if="selectedTpl">
          <div class="sf-tpl-id">
            <span class="sf-tpl-glyph" :class="source === 'biz' ? 'is-oa' : 'is-demo'">{{ glyphOf(selectedTpl.label) }}</span>
            <div>
              <strong>{{ selectedTpl.label }}</strong>
              <span>{{ selectedTpl.name }}</span>
            </div>
          </div>
          <p class="sf-tpl-hint">{{ selectedTpl.hint }}。创建后请到编辑页补归属与业务标识。</p>
          <dl class="sf-tpl-kv">
            <dt>来源</dt><dd>{{ source === 'biz' ? '业务样例' : '标准图种' }}</dd>
            <dt>编码</dt><dd>{{ selectedTpl.name }}</dd>
            <dt>用途</dt><dd>{{ selectedTpl.hint }}</dd>
          </dl>
          <p class="sf-tpl-block">从图种创建</p>
          <el-button
            class="sf-tpl-toolbar__primary sf-tpl-blockbtn"
            :loading="creating"
            @click="pick(selectedTpl.name)"
          >用此模板创建</el-button>
        </template>

        <p v-else class="sf-tpl-empty">
          {{ source === 'catalog' ? '从中间目录选一条模板，右侧创建单位草稿。' : '从图种画廊选一块，右侧再用此模板创建。' }}
        </p>
      </aside>
    </div>

    <el-drawer v-model="copyVisible" title="创建单位流程草稿" size="400px">
      <el-form label-width="90px">
        <el-form-item label="源流程">
          <span>{{ copySource?.processName || '公共流程' }}</span>
        </el-form-item>
        <el-form-item label="目标单位" required>
          <el-select
            v-model="copyUnitId"
            filterable
            clearable
            placeholder="选择单位"
            style="width: 100%"
          >
            <el-option
              v-for="u in unitOptions"
              :key="u.id"
              :label="u.label"
              :value="u.id"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="流程名称">
          <el-input v-model="copyName" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="copyVisible = false">取消</el-button>
        <el-button class="sf-tpl-toolbar__primary" :loading="copying" @click="doCopy">创建草稿</el-button>
      </template>
    </el-drawer>
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';
import { createProcessByTemplate, getProcessListSimple } from '@sail/api/process';
import { copyProcessToUnit, getUnitScopeContext } from '@sail/api/unitScope';
import { listCategories } from '@sail/api/category';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import request from '@/utils/requestAPI6.js';

defineOptions({ name: 'SailTemplateGalleryPage' });

type CatalogRow = {
  processId: string;
  processName: string;
  processCode: string;
  version: string;
  enabled: boolean;
  authType: string;
  categoryCode: string;
  description: string;
};

type TplItem = { name: string; label: string; hint: string };
type CatRow = { code: string; name: string; sort: number };

const STD_TEMPLATES: TplItem[] = [
  { name: 'Blank', label: '空白', hint: '从空画布开始' },
  { name: 'Sequence', label: '顺序', hint: '线性审批' },
  { name: 'Gateway', label: '网关', hint: '条件分支' },
  { name: 'MultipleInstance', label: '会签', hint: '多人同时办理' },
  { name: 'AndSplitMI', label: '并行会签', hint: '并行后会签汇合' },
  { name: 'SubProcess', label: '子流程', hint: '嵌套一段子图' },
  { name: 'Complex', label: '综合', hint: '常见节点组合' },
  { name: 'ComplexCond', label: '复杂条件', hint: '多条件路由' },
  { name: 'NestedSub', label: '嵌套子流程', hint: '子流程再嵌套' },
  { name: 'RefSubChild', label: '引用子件', hint: '被父流程引用' },
  { name: 'RefSubParent', label: '引用父流程', hint: '引用已有子图' },
  { name: 'ComplexRoute', label: '综合复杂路由', hint: '多路径汇合' }
];

const BIZ_TEMPLATES: TplItem[] = [
  { name: 'AskforLeave', label: '请假', hint: '请假审批样例' },
  { name: 'EOrder', label: '订单', hint: '订单流转样例' },
  { name: 'Reimbursement', label: '报销', hint: '费用报销样例' },
  { name: 'Warehousing', label: '入库', hint: '仓储入库样例' },
  { name: 'OfficeIn', label: '入职', hint: '人事入职样例' },
  { name: 'Contract', label: '合同', hint: '合同审批样例' }
];

const route = useRoute();
const router = useRouter();
const source = ref<'catalog' | 'std' | 'biz'>('catalog');
const keyword = ref('');
const quickFilter = ref('');
const selectedCategory = ref<string | null>(null);
const authFilter = ref('');
const statusFilter = ref('');
const selectedKey = ref('');
const selectedTplName = ref('');
const creating = ref(false);
const loadingCatalog = ref(false);
const catalogRows = ref<CatalogRow[]>([]);
const categories = ref<CatRow[]>([]);
const isPlatformAdmin = ref(false);
const copyVisible = ref(false);
const copying = ref(false);
const copyUnitId = ref('');
const copyName = ref('');
const copySource = ref<CatalogRow | null>(null);
const unitOptions = ref<Array<{ id: string; label: string }>>([]);

function field(row: Record<string, unknown>, ...keys: string[]) {
  return pickField(row, ...keys) ?? '';
}

function mapCatalog(row: Record<string, unknown>): CatalogRow {
  const status = Number(field(row, 'Status', 'status') || 0);
  return {
    processId: String(field(row, 'ProcessId', 'processId') || ''),
    processName: String(field(row, 'ProcessName', 'processName') || field(row, 'ProcessId', 'processId') || ''),
    processCode: String(field(row, 'ProcessCode', 'processCode') || ''),
    version: String(field(row, 'Version', 'version') || '1'),
    enabled: status === 1,
    authType: String(field(row, 'AuthType', 'authType') || '').toUpperCase(),
    categoryCode: String(field(row, 'AppType', 'appType') || '').trim(),
    description: String(field(row, 'Description', 'description') || '')
  };
}

function rowKey(row: CatalogRow) {
  return `${row.processId}|${row.version}`;
}

function glyphOf(name: string) {
  const hit = String(name || '').match(/[\u4e00-\u9fff]/);
  return hit ? hit[0] : (name || '?').slice(0, 1).toUpperCase();
}

function domainOf(row: CatalogRow) {
  const code = (row.processCode || '').toUpperCase();
  if (code.startsWith('CRM')) return 'crm';
  if (code.startsWith('ERP')) return 'erp';
  if (code.startsWith('SEED') || code.includes('UAT') || code === 'DEMOFLOW') return 'lab';
  if (row.categoryCode) return 'demo';
  return 'oa';
}

function isSeed(row: CatalogRow) {
  const code = (row.processCode || '').toUpperCase();
  return code.startsWith('SEED') || code.includes('UAT') || code === 'DEMOFLOW';
}

function categoryLabel(row: CatalogRow) {
  if (!row.categoryCode) return '未分类';
  return categories.value.find((c) => c.code === row.categoryCode)?.name || row.categoryCode;
}

function authLabel(row: CatalogRow) {
  if (row.authType === 'PUBLIC') return '公共';
  if (row.authType === 'UNIT') return '单位';
  if (row.authType === 'TEMPLATE') return '模板';
  return '待分配';
}

function authTagClass(row: CatalogRow) {
  if (row.authType === 'PUBLIC' || row.authType === 'TEMPLATE') return 'is-public';
  if (row.authType === 'UNIT') return 'is-unit';
  return 'is-warn';
}

function matchesKeyword(row: CatalogRow) {
  const kw = keyword.value.trim().toLowerCase();
  if (!kw) return true;
  return `${row.processName} ${row.processCode} ${row.processId}`.toLowerCase().includes(kw);
}

const catalogKeyworded = computed(() => catalogRows.value.filter(matchesKeyword));

const categoryFilters = computed(() => {
  const counts = new Map<string, number>();
  for (const row of catalogKeyworded.value) {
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

const authBase = computed(() => {
  return catalogKeyworded.value.filter((row) => {
    if (selectedCategory.value === null) return true;
    return (row.categoryCode || '') === selectedCategory.value;
  });
});

const authFilters = computed(() => [
  { code: '', name: '全部', count: authBase.value.length },
  { code: 'PUBLIC', name: '公共', count: authBase.value.filter((r) => r.authType === 'PUBLIC').length },
  { code: 'TEMPLATE', name: '模板', count: authBase.value.filter((r) => r.authType === 'TEMPLATE').length },
  { code: 'none', name: '待分配', count: authBase.value.filter((r) => !r.authType).length }
]);

const statusBase = computed(() => {
  return authBase.value.filter((row) => {
    if (authFilter.value === 'PUBLIC' && row.authType !== 'PUBLIC') return false;
    if (authFilter.value === 'TEMPLATE' && row.authType !== 'TEMPLATE') return false;
    if (authFilter.value === 'none' && row.authType) return false;
    return true;
  });
});

const statusFilters = computed(() => [
  { code: '', name: '全部', count: statusBase.value.length },
  { code: 'on', name: '启用', count: statusBase.value.filter((r) => r.enabled).length },
  { code: 'off', name: '停用', count: statusBase.value.filter((r) => !r.enabled).length }
]);

const filteredRows = computed(() => {
  return statusBase.value.filter((row) => {
    if (statusFilter.value === 'on' && !row.enabled) return false;
    if (statusFilter.value === 'off' && row.enabled) return false;
    if (quickFilter.value === 'biz' && isSeed(row)) return false;
    if (quickFilter.value === 'seed' && !isSeed(row)) return false;
    return true;
  });
});

const groupedRows = computed(() => {
  const map = new Map<string, CatalogRow[]>();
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

const activeTemplates = computed(() => (source.value === 'biz' ? BIZ_TEMPLATES : STD_TEMPLATES));

const visibleTemplates = computed(() => {
  const kw = keyword.value.trim().toLowerCase();
  if (!kw) return activeTemplates.value;
  return activeTemplates.value.filter((item) => `${item.label} ${item.name} ${item.hint}`.toLowerCase().includes(kw));
});

const selectedTpl = computed(() => {
  if (source.value === 'catalog') return null;
  return visibleTemplates.value.find((item) => item.name === selectedTplName.value) || visibleTemplates.value[0] || null;
});

const scopeLabel = computed(() => {
  if (source.value === 'std') return `标准图种 · ${visibleTemplates.value.length} 项`;
  if (source.value === 'biz') return `业务样例 · ${visibleTemplates.value.length} 项`;
  const cat = selectedCategory.value === null
    ? '全部流程'
    : selectedCategory.value === ''
      ? '未分类'
      : categories.value.find((c) => c.code === selectedCategory.value)?.name || selectedCategory.value;
  return `已发布目录 · ${cat} · ${filteredRows.value.length} 条`;
});

function flattenOrgs(nodes: any[], parentId: string | null = null, out: Array<{ id: string; label: string }> = []) {
  for (const n of nodes || []) {
    const id = String(n?.Id ?? n?.id ?? '').trim();
    if (!id) continue;
    const label = String(n?.Name ?? n?.name ?? n?.label ?? id);
    out.push({ id, label });
    flattenOrgs(n?.Children ?? n?.children ?? [], id, out);
  }
  return out;
}

async function loadUnitOptions() {
  try {
    const raw = await getUnitScopeContext();
    const data = unpackSailResult(raw);
    const entity = (pickField(data, 'Entity', 'entity') || data) as Record<string, unknown>;
    isPlatformAdmin.value = !!(entity.isPlatformAdmin || entity.IsPlatformAdmin);
    const orgs = (pickField(entity, 'orgs', 'units') || []) as Array<Record<string, unknown>>;
    const mapped = (orgs || [])
      .map((o) => ({
        id: String(o.id ?? o.Id ?? ''),
        label: String(o.label ?? o.name ?? o.Name ?? o.id ?? '')
      }))
      .filter((o) => o.id);
    if (mapped.length) {
      unitOptions.value = mapped;
      return;
    }
  } catch {
    isPlatformAdmin.value = false;
    unitOptions.value = [];
  }
  try {
    const tree = await request({ url: '/biz/sysorglist/tree', method: 'post' });
    const list = Array.isArray(tree) ? tree : ((tree as any)?.Data ?? (tree as any)?.data ?? (tree as any)?.Entity ?? (tree as any)?.entity ?? []);
    unitOptions.value = flattenOrgs(Array.isArray(list) ? list : []);
  } catch {
    unitOptions.value = [];
  }
}

async function loadCategories() {
  try {
    const raw = await listCategories();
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

async function loadCatalog() {
  loadingCatalog.value = true;
  try {
    const raw = await getProcessListSimple('templates');
    const data = unpackSailResult(raw);
    const list = (pickField(data, 'Entity', 'entity') || data) as unknown;
    catalogRows.value = Array.isArray(list)
      ? (list as Array<Record<string, unknown>>).map(mapCatalog).filter((row) => row.processId)
      : [];
    if (selected.value) selectedKey.value = rowKey(selected.value);
  } catch (e: unknown) {
    catalogRows.value = [];
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    loadingCatalog.value = false;
  }
}

function goEdit(row: CatalogRow) {
  router.push({
    path: '/sail/process-edit',
    query: {
      type: 'update',
      processId: row.processId,
      version: row.version
    }
  });
}

function goDesigner(row: CatalogRow) {
  router.push({
    path: '/sail/designer',
    query: { processId: row.processId, version: row.version }
  });
}

function openCopy(row: CatalogRow) {
  copySource.value = row;
  copyName.value = `${row.processName}-单位草稿`;
  copyUnitId.value = '';
  copyVisible.value = true;
}

async function doCopy() {
  if (!copySource.value || !copyUnitId.value.trim()) {
    ElMessage.warning('请选择目标单位');
    return;
  }
  copying.value = true;
  try {
    const raw = await copyProcessToUnit({
      SourceProcessId: copySource.value.processId,
      SourceVersion: copySource.value.version || '1',
      TargetUnitId: copyUnitId.value.trim(),
      ProcessName: copyName.value || undefined
    });
    const data = unpackSailResult(raw);
    if ((data as { Status?: number })?.Status === -1) {
      ElMessage.error((data as { Message?: string })?.Message || '复制失败');
      return;
    }
    const entity = (pickField(data, 'Entity', 'entity') || data) as Record<string, unknown>;
    const process = (pickField(entity, 'Process', 'process') || {}) as Record<string, unknown>;
    ElMessage.success('已创建单位草稿');
    copyVisible.value = false;
    router.push({
      path: '/sail/process-edit',
      query: {
        type: 'update',
        processId: String(process.ProcessId || process.processId || ''),
        version: String(process.Version || process.version || '1')
      }
    });
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    copying.value = false;
  }
}

async function pick(templateName: string) {
  creating.value = true;
  try {
    const data = await createProcessByTemplate(templateName);
    if (data?.Status === -1 || data?.Status === '-1') {
      throw new Error(data?.Message || '创建失败');
    }
    const entity = data?.Entity ?? data?.entity ?? data;
    ElMessage.success('已从模板创建');
    if (entity?.ProcessId) {
      router.push({
        path: '/sail/process-edit',
        query: {
          type: 'update',
          processId: String(entity.ProcessId),
          version: String(entity.Version || '1')
        }
      });
    }
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    creating.value = false;
  }
}

watch(source, (next) => {
  keyword.value = '';
  if (next === 'catalog') {
    quickFilter.value = '';
    statusFilter.value = '';
    authFilter.value = '';
    selectedCategory.value = null;
    if (selected.value) selectedKey.value = rowKey(selected.value);
    return;
  }
  const first = (next === 'biz' ? BIZ_TEMPLATES : STD_TEMPLATES)[0];
  selectedTplName.value = first?.name || '';
});

watch(filteredRows, (rows) => {
  if (source.value !== 'catalog') return;
  if (!rows.length) {
    selectedKey.value = '';
    return;
  }
  if (!rows.some((row) => rowKey(row) === selectedKey.value)) {
    selectedKey.value = rowKey(rows[0]);
  }
});

watch(visibleTemplates, (rows) => {
  if (source.value === 'catalog') return;
  if (!rows.length) {
    selectedTplName.value = '';
    return;
  }
  if (!rows.some((item) => item.name === selectedTplName.value)) {
    selectedTplName.value = rows[0].name;
  }
});

onMounted(async () => {
  await Promise.all([loadCatalog(), loadCategories(), loadUnitOptions()]);
  const copyFrom = String(route.query.copyFrom || '').trim();
  if (copyFrom) {
    source.value = 'catalog';
    const ver = String(route.query.version || '1');
    const hit = catalogRows.value.find((r) => r.processId === copyFrom) || {
      processId: copyFrom,
      version: ver,
      processName: '公共流程',
      processCode: '',
      enabled: true,
      authType: '',
      categoryCode: '',
      description: ''
    };
    selectedKey.value = rowKey(hit);
    openCopy(hit);
  } else if (selected.value) {
    selectedKey.value = rowKey(selected.value);
  }
});
</script>

<style scoped>
.sf-tpl-toolbar {
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
  align-items: center;
}
.sf-tpl-toolbar__primary {
  --el-button-text-color: #fff;
  --el-button-bg-color: var(--oa-accent);
  --el-button-border-color: var(--oa-accent);
  --el-button-hover-text-color: #fff;
  --el-button-hover-bg-color: var(--oa-accent-2);
  --el-button-hover-border-color: var(--oa-accent-2);
}
.sf-tpl {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) 332px;
  height: 100%;
  min-height: 0;
}
.sf-tpl-side {
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-height: 0;
  overflow: auto;
}
.sf-tpl-side__label {
  margin-bottom: 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-tpl-side__item {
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
.sf-tpl-side__item em {
  font-style: normal;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-tpl-side__item.is-active {
  background: #eef3fb;
  color: var(--oa-accent);
  font-weight: 600;
}
.sf-tpl-side__note {
  margin: 0;
  padding: 10px 12px;
  border-radius: 10px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.55;
}
.sf-tpl-main {
  min-width: 0;
  min-height: 0;
  display: flex;
  flex-direction: column;
  border-left: 1px solid var(--el-border-color-lighter);
  background: #f7fafc;
}
.sf-tpl-listbar {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  padding: 10px 12px;
  border-bottom: 1px solid var(--el-border-color-lighter);
  background: var(--el-bg-color);
}
.sf-tpl-search { width: 240px; }
.sf-tpl-chip {
  border: 0;
  background: #f3f5f9;
  color: #5d6780;
  border-radius: 999px;
  padding: 6px 12px;
  font-size: 13px;
  cursor: pointer;
}
.sf-tpl-chip.is-active {
  background: var(--oa-accent);
  color: #fff;
  font-weight: 600;
}
.sf-tpl-scope {
  margin-left: auto;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-tpl-list,
.sf-tpl-gallery {
  flex: 1;
  min-height: 0;
  overflow: auto;
  padding: 10px 12px 16px;
}
.sf-tpl-gallery {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(168px, 1fr));
  gap: 10px;
  align-content: start;
}
.sf-tpl-group { margin-bottom: 14px; }
.sf-tpl-group__head {
  display: flex;
  justify-content: space-between;
  margin: 0 2px 8px;
}
.sf-tpl-group__head h3 {
  margin: 0;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-tpl-group__head span {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-tpl-row {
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
.sf-tpl-row:hover { border-color: #c9d7f5; }
.sf-tpl-row.is-active {
  border-color: var(--oa-accent);
  background: #eef3fb;
  box-shadow: inset 3px 0 0 var(--oa-accent);
}
.sf-tpl-card {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 6px;
  min-height: 132px;
  padding: 12px;
  border: 1px solid #e6e9f2;
  border-radius: 10px;
  background: #fff;
  text-align: left;
  cursor: pointer;
}
.sf-tpl-card:hover:not(:disabled) { border-color: #c9d7f5; }
.sf-tpl-card.is-active {
  border-color: var(--oa-accent);
  background: #eef3fb;
  box-shadow: inset 3px 0 0 var(--oa-accent);
}
.sf-tpl-card:disabled {
  opacity: 0.6;
  cursor: wait;
}
.sf-tpl-card strong { font-size: 14px; }
.sf-tpl-card small,
.sf-tpl-card em {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  font-style: normal;
}
.sf-tpl-glyph {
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
.sf-tpl-glyph.is-oa { background: #e7f6f2; color: #0f7a6c; }
.sf-tpl-glyph.is-crm { background: #efe8ff; color: #6b4cc2; }
.sf-tpl-glyph.is-erp { background: #fff4e5; color: #b86a12; }
.sf-tpl-glyph.is-lab,
.sf-tpl-glyph.is-demo { background: #f3f5f9; color: #4d5b70; }
.sf-tpl-row__body { min-width: 0; }
.sf-tpl-row__body strong {
  display: block;
  font-size: 14px;
  color: var(--el-text-color-primary);
}
.sf-tpl-row__body small {
  display: block;
  margin-top: 3px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-tpl-pills {
  display: flex;
  gap: 6px;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
}
.sf-tpl-pills.is-start { justify-content: flex-start; }
.sf-tpl-tag {
  display: inline-flex;
  align-items: center;
  height: 22px;
  padding: 0 8px;
  border-radius: 999px;
  font-size: 12px;
  background: #f3f5f9;
  color: #4d5b70;
}
.sf-tpl-tag.is-on { background: #e7f6f2; color: #0f7a6c; }
.sf-tpl-tag.is-off { background: #f3f5f9; color: #8a93a6; }
.sf-tpl-tag.is-warn { background: #fff4e5; color: #b86a12; }
.sf-tpl-tag.is-public { background: #e8f0ff; color: #2f6fed; }
.sf-tpl-tag.is-unit { background: #e7f6f2; color: #0f7a6c; }
.sf-tpl-inspector {
  min-width: 0;
  min-height: 0;
  overflow: auto;
  padding: 14px;
  border-left: 1px solid var(--el-border-color-lighter);
  background: var(--el-bg-color);
  display: flex;
  flex-direction: column;
}
.sf-tpl-id {
  display: flex;
  gap: 10px;
  align-items: center;
  margin-bottom: 10px;
}
.sf-tpl-id .sf-tpl-glyph { width: 40px; height: 40px; }
.sf-tpl-id strong { display: block; font-size: 16px; }
.sf-tpl-id span {
  display: block;
  margin-top: 3px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-tpl-hint {
  margin: 10px 0 0;
  padding: 8px 10px;
  border-radius: 8px;
  background: #fff8eb;
  color: #8a5a12;
  font-size: 12px;
  line-height: 1.5;
}
.sf-tpl-kv {
  display: grid;
  grid-template-columns: 48px minmax(0, 1fr);
  gap: 6px 10px;
  margin: 12px 0 0;
  font-size: 13px;
}
.sf-tpl-kv dt { color: var(--el-text-color-secondary); }
.sf-tpl-kv dd { margin: 0; }
.sf-tpl-block {
  margin: 16px 0 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-tpl-blockbtn { width: 100%; }
.sf-tpl-note {
  margin: 8px 0 0;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.5;
}
.sf-tpl-pair {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
}
.sf-tpl-pair .el-button { width: 100%; margin: 0; }
.sf-tpl-empty {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 13px;
  line-height: 1.6;
}
html.dark .sf-tpl-toolbar__primary {
  --el-button-bg-color: #3d6cb3;
  --el-button-border-color: #3d6cb3;
  --el-button-hover-bg-color: #4d7cc4;
  --el-button-hover-border-color: #4d7cc4;
}
html.dark .sf-tpl-side__item.is-active {
  background: #1d2c4d;
  color: #d6e2ff;
}
html.dark .sf-tpl-main { background: #12141a; }
html.dark .sf-tpl-chip { background: #232833; color: #b7c0d0; }
html.dark .sf-tpl-chip.is-active { background: #3d6cb3; color: #fff; }
html.dark .sf-tpl-row,
html.dark .sf-tpl-card {
  background: #1a1e27;
  border-color: #2c3342;
}
html.dark .sf-tpl-row.is-active,
html.dark .sf-tpl-card.is-active {
  border-color: #7aa2ff;
  background: #1d2c4d;
  box-shadow: inset 3px 0 0 #7aa2ff;
}
html.dark .sf-tpl-glyph { background: #1d2c4d; color: #7aa2ff; }
html.dark .sf-tpl-glyph.is-oa { background: #16332e; color: #5dccb8; }
html.dark .sf-tpl-glyph.is-crm { background: #2b2444; color: #c2b0ff; }
html.dark .sf-tpl-glyph.is-erp { background: #3a2d16; color: #e0b15a; }
html.dark .sf-tpl-glyph.is-lab,
html.dark .sf-tpl-glyph.is-demo { background: #232833; color: #b7c0d0; }
html.dark .sf-tpl-tag { background: #232833; color: #b7c0d0; }
html.dark .sf-tpl-tag.is-on { background: #16332e; color: #5dccb8; }
html.dark .sf-tpl-tag.is-off { background: #232833; color: #8b95a8; }
html.dark .sf-tpl-tag.is-warn { background: #3a2d16; color: #e0b15a; }
html.dark .sf-tpl-tag.is-public { background: #1d2c4d; color: #7aa2ff; }
html.dark .sf-tpl-tag.is-unit { background: #16332e; color: #5dccb8; }
html.dark .sf-tpl-hint { background: #3a2d16; color: #e0b15a; }

@media (max-width: 1180px) {
  .sf-tpl {
    grid-template-columns: auto minmax(0, 1fr);
  }
  .sf-tpl-inspector {
    grid-column: 1 / -1;
    border-left: 0;
    border-top: 1px solid var(--el-border-color-lighter);
  }
}
</style>
