<template>
  <formcard title="发起大厅" width="" flex stretch>
    <template #toolbar>
      <div class="sf-hub-toolbar">
        <el-button @click="router.push('/sail/process-create')">经典发起页</el-button>
        <el-button :loading="loading" @click="reload">刷新</el-button>
      </div>
    </template>
    <div class="sf-hub" v-loading="loading">
      <OrgTreeSidePane
        storage-key="sail-start-hub"
        title="组织与分类"
        :default-expanded="true"
        :default-width="260"
      >
        <div class="sf-hub-side">
          <div>
            <div class="sf-hub-side__label">组织筛选</div>
            <div
              class="sf-hub-side__item"
              :class="{ 'is-active': !selectedUnitId }"
              @click="selectedUnitId = null"
            >
              <span>全部组织</span>
              <em>{{ countBase.length }}</em>
            </div>
            <SailOrgFilterTree :orgs="orgFlat" @select="onOrgSelect" />
          </div>
          <div>
            <div class="sf-hub-side__label">流程分类</div>
            <button
              type="button"
              class="sf-hub-side__item"
              :class="{ 'is-active': !selectedCategory }"
              @click="selectedCategory = null"
            >
              <span>全部流程</span>
              <em>{{ countBase.length }}</em>
            </button>
            <button
              v-for="cat in categoryFilters"
              :key="cat.code || '__none__'"
              type="button"
              class="sf-hub-side__item"
              :class="{ 'is-active': selectedCategory === cat.code }"
              @click="selectedCategory = cat.code"
            >
              <span>{{ cat.name }}</span>
              <em>{{ cat.count }}</em>
            </button>
          </div>
        </div>
      </OrgTreeSidePane>

      <div class="sf-hub-main">
        <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-hub-alert" />

        <div class="sf-hub-hero">
          <div>
            <strong>今天要办哪一类申请？</strong>
            <p>公共流程始终可见。选定单位后，只隐藏其他单位的流程。</p>
          </div>
          <el-input
            v-model="keyword"
            clearable
            placeholder="搜索流程名称、编码"
            class="sf-hub-search"
          />
        </div>

        <div class="sf-hub-tabs">
          <button
            type="button"
            class="sf-hub-tab"
            :class="{ 'is-active': activeTab === 'all' }"
            @click="activeTab = 'all'"
          >
            全部流程
          </button>
          <button
            type="button"
            class="sf-hub-tab"
            :class="{ 'is-active': activeTab === 'favorites' }"
            @click="activeTab = 'favorites'"
          >
            常用流程
          </button>
          <span class="sf-hub-scope">{{ scopeLabel }}</span>
        </div>

        <template v-if="activeTab === 'favorites'">
          <section class="sf-hub-section">
            <header class="sf-hub-section__head">
              <h3>我的收藏</h3>
              <span>星标后会出现在这里</span>
            </header>
            <div v-if="favoriteCards.length" class="sf-hub-grid">
              <article
                v-for="p in favoriteCards"
                :key="cardKey(p)"
                class="sf-hub-card"
                @click="openCreate(p)"
              >
                <div class="sf-hub-card__icon" :class="'is-' + domainOf(p)">{{ glyphOf(p.processName) }}</div>
                <div class="sf-hub-card__body">
                  <div class="sf-hub-card__name">{{ p.processName }}</div>
                  <div class="sf-hub-card__meta">{{ p.processCode || p.processId }} · v{{ p.version || '1' }}</div>
                  <div class="sf-hub-card__tags">
                    <span>{{ categoryName(p.categoryCode) }}</span>
                    <span>{{ p.unitId ? '单位流程' : '公共' }}</span>
                  </div>
                </div>
                <button
                  type="button"
                  class="sf-hub-card__star is-on"
                  title="取消常用"
                  @click.stop="toggleFavorite(p)"
                >
                  <StarFilled />
                </button>
                <div class="sf-hub-card__go"><span>进入发起页</span><span>→</span></div>
              </article>
            </div>
            <el-empty v-else description="暂无收藏" :image-size="72" />
          </section>
          <section class="sf-hub-section">
            <header class="sf-hub-section__head">
              <h3>最近发起</h3>
              <span>已收藏的流程不再重复列出</span>
            </header>
            <div v-if="recentCards.length" class="sf-hub-grid">
              <article
                v-for="p in recentCards"
                :key="'r-' + cardKey(p)"
                class="sf-hub-card"
                @click="openCreate(p)"
              >
                <div class="sf-hub-card__icon" :class="'is-' + domainOf(p)">{{ glyphOf(p.processName) }}</div>
                <div class="sf-hub-card__body">
                  <div class="sf-hub-card__name">{{ p.processName }}</div>
                  <div class="sf-hub-card__meta">{{ p.recentLabel || '最近发起' }}</div>
                  <div class="sf-hub-card__tags">
                    <span>{{ categoryName(p.categoryCode) }}</span>
                    <span>{{ p.unitId ? '单位流程' : '公共' }}</span>
                  </div>
                </div>
                <button
                  type="button"
                  class="sf-hub-card__star"
                  :class="{ 'is-on': isFavorite(p) }"
                  :title="isFavorite(p) ? '取消常用' : '设为常用'"
                  @click.stop="toggleFavorite(p)"
                >
                  <StarFilled v-if="isFavorite(p)" />
                  <Star v-else />
                </button>
                <div class="sf-hub-card__go"><span>进入发起页</span><span>→</span></div>
              </article>
            </div>
            <el-empty v-else description="暂无最近发起" :image-size="72" />
          </section>
        </template>

        <template v-else>
          <section v-if="quickCards.length" class="sf-hub-section">
            <header class="sf-hub-section__head">
              <h3>快捷办理</h3>
              <span>当前可直接发起的未分类业务</span>
            </header>
            <div class="sf-hub-quick">
              <button
                v-for="p in quickCards"
                :key="'q-' + cardKey(p)"
                type="button"
                class="sf-hub-quick__card"
                @click="openCreate(p)"
              >
                <div class="sf-hub-card__icon" :class="'is-' + domainOf(p)">{{ glyphOf(p.processName) }}</div>
                <strong>{{ p.processName }}</strong>
                <small>{{ p.processCode || p.processId }}</small>
              </button>
            </div>
          </section>

          <section class="sf-hub-section">
            <header class="sf-hub-section__head">
              <h3>最近发起</h3>
              <span>按本人最近一次发起时间</span>
            </header>
            <div v-if="recentLane.length" class="sf-hub-recent">
              <button
                v-for="p in recentLane"
                :key="'chip-' + cardKey(p)"
                type="button"
                class="sf-hub-recent__chip"
                @click="openCreate(p)"
              >
                <span>{{ p.processName }}</span>
                <time>{{ p.recentShort || '最近' }}</time>
              </button>
            </div>
            <el-empty v-else description="暂无最近发起" :image-size="56" />
          </section>

          <section class="sf-hub-section">
            <header class="sf-hub-section__head">
              <h3>流程目录</h3>
              <span>{{ filteredAll.length }} 条可发起</span>
            </header>
            <section
              v-for="group in groupedAll"
              :key="group.name"
              class="sf-hub-group"
            >
              <header class="sf-hub-section__head">
                <h3>{{ group.name }}</h3>
                <span>{{ group.items.length }}</span>
              </header>
              <div class="sf-hub-grid">
                <article
                  v-for="p in group.items"
                  :key="cardKey(p)"
                  class="sf-hub-card"
                  @click="openCreate(p)"
                >
                  <div class="sf-hub-card__icon" :class="'is-' + domainOf(p)">{{ glyphOf(p.processName) }}</div>
                  <div class="sf-hub-card__body">
                    <div class="sf-hub-card__name">{{ p.processName }}</div>
                    <div class="sf-hub-card__meta">{{ p.processCode || p.processId }} · v{{ p.version || '1' }}</div>
                    <div class="sf-hub-card__tags">
                      <span>{{ categoryName(p.categoryCode) }}</span>
                      <span>{{ p.unitId ? '单位流程' : '公共' }}</span>
                    </div>
                  </div>
                  <button
                    type="button"
                    class="sf-hub-card__star"
                    :class="{ 'is-on': isFavorite(p) }"
                    :title="isFavorite(p) ? '取消常用' : '设为常用'"
                    @click.stop="toggleFavorite(p)"
                  >
                    <StarFilled v-if="isFavorite(p)" />
                    <Star v-else />
                  </button>
                  <div class="sf-hub-card__go"><span>进入发起页</span><span>→</span></div>
                </article>
              </div>
            </section>
            <el-empty v-if="!groupedAll.length" description="暂无可发起流程" :image-size="96" />
          </section>
        </template>
      </div>
    </div>
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { Star, StarFilled } from '@element-plus/icons-vue';
import formcard from '@/ui/panels/formcard.vue';
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';
import SailOrgFilterTree from '@sail/components/shared/SailOrgFilterTree.vue';
import { getProcessListSimple } from '@sail/api/process';
import { listCategories } from '@sail/api/category';
import { getUnitScopeContext } from '@sail/api/unitScope';
import request from '@/utils/requestAPI6.js';
import {
  addProcessFavorite,
  listProcessFavorites,
  listRecentStarts,
  removeProcessFavorite
} from '@sail/api/processFavorite';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { formatTime } from '@sail/utils/formatTime';

defineOptions({ name: 'SailProcessStartHubPage' });

type ProcCard = {
  processId: string;
  processName: string;
  processCode: string;
  version: string;
  unitId?: string;
  categoryCode?: string;
  recentLabel?: string;
  recentShort?: string;
};

type CatRow = { code: string; name: string; sort: number };
type OrgFlat = { id: string; parentId?: string | null; name?: string; label?: string };

const router = useRouter();
const loading = ref(false);
const err = ref('');
const keyword = ref('');
const activeTab = ref('all');
const selectedUnitId = ref<string | null>(null);
const selectedCategory = ref<string | null>(null);
const processes = ref<ProcCard[]>([]);
const categories = ref<CatRow[]>([]);
const orgFlat = ref<OrgFlat[]>([]);
const favoriteIds = ref<Set<string>>(new Set());
const recent = ref<ProcCard[]>([]);

function cardKey(p: ProcCard) {
  return `${p.processId}|${p.unitId || ''}`;
}

function favKey(processId: string, unitId?: string) {
  return `${processId}|${unitId || ''}`;
}

function isFavorite(p: ProcCard) {
  return favoriteIds.value.has(favKey(p.processId, p.unitId));
}

function onOrgSelect(id: string | null) {
  selectedUnitId.value = id;
}

function glyphOf(name: string) {
  const hit = String(name || '').match(/[\u4e00-\u9fff]/);
  return hit ? hit[0] : (name || '?').slice(0, 1).toUpperCase();
}

function domainOf(p: ProcCard) {
  const code = (p.processCode || '').toUpperCase();
  if (code.startsWith('CRM')) return 'crm';
  if (code.startsWith('ERP')) return 'erp';
  if (code.startsWith('SEED') || code.includes('UAT')) return 'lab';
  if (p.categoryCode) return 'demo';
  return 'oa';
}

function categoryName(code?: string) {
  if (!code) return '未分类';
  return categories.value.find(c => c.code === code)?.name || code;
}

function shortTime(raw: unknown) {
  const s = formatTime(raw);
  if (!s || s === '-') return '';
  return s.slice(5, 16);
}

function matchesKeywordAndUnit(p: ProcCard) {
  const kw = keyword.value.trim().toLowerCase();
  if (
    kw &&
    !(p.processName || '').toLowerCase().includes(kw) &&
    !(p.processId || '').toLowerCase().includes(kw) &&
    !(p.processCode || '').toLowerCase().includes(kw)
  ) {
    return false;
  }
  if (selectedUnitId.value) {
    // 单位过滤：有 unitId 的须匹配；无 unitId 的公共流程始终可见
    if (p.unitId && p.unitId !== selectedUnitId.value) return false;
  }
  return true;
}

function matchesFilter(p: ProcCard) {
  if (!matchesKeywordAndUnit(p)) return false;
  if (selectedCategory.value !== null && (p.categoryCode || '') !== selectedCategory.value) return false;
  return true;
}

const countBase = computed(() => processes.value.filter(matchesKeywordAndUnit));

const categoryFilters = computed(() => {
  const counts = new Map<string, number>();
  for (const p of countBase.value) {
    const code = p.categoryCode || '';
    counts.set(code, (counts.get(code) || 0) + 1);
  }
  const rows = categories.value
    .slice()
    .sort((a, b) => a.sort - b.sort || a.name.localeCompare(b.name, 'zh'))
    .map(c => ({ code: c.code, name: c.name, count: counts.get(c.code) || 0 }));
  if ((counts.get('') || 0) > 0 || !rows.length) {
    rows.unshift({ code: '', name: '未分类', count: counts.get('') || 0 });
  }
  return rows;
});

const filteredAll = computed(() => processes.value.filter(matchesFilter));

const groupedAll = computed(() => {
  const map = new Map<string, ProcCard[]>();
  for (const p of filteredAll.value) {
    const cat = categoryName(p.categoryCode);
    if (!map.has(cat)) map.set(cat, []);
    map.get(cat)!.push(p);
  }
  return [...map.entries()].map(([name, items]) => ({ name, items }));
});

const favoriteCards = computed(() => filteredAll.value.filter(p => isFavorite(p)));

const recentCards = computed(() => {
  const fav = favoriteIds.value;
  return recent.value
    .filter(p => matchesFilter(p) && !fav.has(favKey(p.processId, p.unitId)))
    .slice(0, 8);
});

const recentLane = computed(() => recent.value.filter(p => matchesFilter(p)).slice(0, 8));

const quickCards = computed(() => filteredAll.value.filter(p => !p.categoryCode).slice(0, 8));

const scopeLabel = computed(() => {
  const cat = selectedCategory.value === null ? '全部流程' : categoryName(selectedCategory.value);
  return `${selectedUnitId.value ? '已选单位' : '全部组织'} · ${cat}`;
});

function mapProcess(row: Record<string, unknown>): ProcCard {
  const authType = String(pickField(row, 'AuthType', 'authType') || '').toUpperCase();
  const authId = String(pickField(row, 'AuthId', 'authId') || '').trim();
  const unitFromRow = String(pickField(row, 'UnitId', 'unitId') || '').trim();
  return {
    processId: String(pickField(row, 'ProcessId', 'processId') || ''),
    processName: String(
      pickField(row, 'ProcessName', 'processName', 'AppName', 'appName') ||
        pickField(row, 'ProcessId', 'processId') ||
        ''
    ),
    processCode: String(pickField(row, 'ProcessCode', 'processCode') || ''),
    version: String(pickField(row, 'Version', 'version') || '1'),
    unitId: unitFromRow || (authType === 'UNIT' && authId ? authId : undefined),
    categoryCode: String(pickField(row, 'AppType', 'appType', 'Category', 'category') || '').trim() || undefined
  };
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
    const entity = (r.entity || data?.Entity || data?.entity || {}) as Record<string, unknown>;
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
    /* 单位上下文无组织时回落 SysOrg 树 */
  }
  try {
    const tree = await request({ url: '/biz/sysorglist/tree', method: 'post' });
    const list = Array.isArray(tree) ? tree : (tree?.Data ?? tree?.data ?? tree?.Entity ?? tree?.entity ?? []);
    orgFlat.value = flattenOrgs(Array.isArray(list) ? list : []);
  } catch {
    orgFlat.value = [];
  }
}

async function loadCategories() {
  try {
    const data = await listCategories();
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    const list = Array.isArray(r.entity) ? r.entity : [];
    categories.value = list
      .map(row => ({
        code: String(pickField(row, 'Code', 'code') || '').trim(),
        name: String(pickField(row, 'Name', 'name') || '').trim(),
        sort: Number(pickField(row, 'SortOrder', 'sortOrder') || 0)
      }))
      .filter(c => c.code);
  } catch {
    categories.value = [];
  }
}

async function loadProcesses() {
  const data = await getProcessListSimple('unit');
  const r = unpackSailResult<Record<string, unknown>[]>(data);
  if ((data?.Status ?? data?.status) === -1) throw new Error(r.message || '加载流程失败');
  const list = Array.isArray(r.entity) ? r.entity : [];
  processes.value = list.map(mapProcess).filter(p => p.processId);
}

async function loadFavorites() {
  const data = await listProcessFavorites();
  const r = unpackSailResult<Record<string, unknown>[]>(data);
  const list = Array.isArray(r.entity) ? r.entity : [];
  const set = new Set<string>();
  for (const row of list) {
    const pid = String(pickField(row, 'ProcessId', 'processId') || '');
    if (!pid) continue;
    const unit = String(pickField(row, 'UnitId', 'unitId') || '');
    set.add(favKey(pid, unit || undefined));
  }
  favoriteIds.value = set;
}

async function loadRecent() {
  const data = await listRecentStarts(8);
  const r = unpackSailResult<Record<string, unknown>[]>(data);
  const list = Array.isArray(r.entity) ? r.entity : [];
  const byId = new Map(processes.value.map(p => [p.processId, p]));
  recent.value = list
    .map(row => {
      const pid = String(pickField(row, 'ProcessId', 'processId') || '');
      const base = byId.get(pid);
      if (!base) return null;
      const at = pickField(row, 'LastStartAt', 'lastStartAt');
      const short = at ? shortTime(at) : '';
      return {
        ...base,
        version: String(pickField(row, 'Version', 'version') || base.version || '1'),
        recentLabel: at ? `最近：${formatTime(at as any)}` : '最近发起',
        recentShort: short || '最近'
      } as ProcCard;
    })
    .filter((x): x is ProcCard => !!x);
}

async function reload() {
  loading.value = true;
  err.value = '';
  try {
    await Promise.all([loadCategories(), loadProcesses(), loadOrgs()]);
    await Promise.all([loadFavorites(), loadRecent()]);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

function openCreate(p: ProcCard) {
  router.push({
    path: '/sail/process-create',
    query: {
      processId: p.processId,
      version: p.version || '1',
      ...(p.unitId ? { unitId: p.unitId } : {})
    }
  });
}

async function toggleFavorite(p: ProcCard) {
  try {
    if (isFavorite(p)) {
      await removeProcessFavorite({ ProcessId: p.processId, UnitId: p.unitId || null });
      ElMessage.success('已取消常用');
    } else {
      await addProcessFavorite({
        ProcessId: p.processId,
        ProcessName: p.processName,
        UnitId: p.unitId || null
      });
      ElMessage.success('已设为常用');
    }
    await loadFavorites();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

onMounted(reload);
</script>

<style scoped>
.sf-hub-toolbar {
  display: flex;
  gap: 8px;
}
.sf-hub {
  display: flex;
  gap: 0;
  min-height: 0;
  flex: 1;
  height: 100%;
}
.sf-hub-side {
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-height: 0;
  overflow: auto;
}
.sf-hub-side__label {
  margin-bottom: 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-hub-side__item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  width: 100%;
  margin-bottom: 4px;
  padding: 8px 10px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-regular);
  cursor: pointer;
  font-size: 13px;
  text-align: left;
}
.sf-hub-side__item em {
  font-style: normal;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-hub-side__item.is-active {
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-weight: 600;
}
.sf-hub :deep(.sail-org-filter) {
  height: auto;
  margin: 4px 0 8px;
}
.sf-hub :deep(.sail-org-body) {
  overflow: auto;
}
.sf-hub-main {
  flex: 1;
  min-width: 0;
  min-height: 0;
  padding: 0 4px 12px 12px;
  overflow: auto;
}
.sf-hub-alert {
  margin-bottom: 8px;
}
.sf-hub-hero {
  display: grid;
  grid-template-columns: minmax(0, 1.2fr) minmax(220px, 280px);
  gap: 12px;
  align-items: center;
  margin-bottom: 14px;
  padding: 16px 18px;
  border-radius: 12px;
  background: linear-gradient(120deg, var(--oa-accent), var(--oa-accent-2) 58%, var(--oa-accent-2));
  color: #fff;
}
.sf-hub-hero p {
  margin: 6px 0 0;
  color: rgba(255, 255, 255, 0.78);
  font-size: 13px;
}
.sf-hub-search {
  width: 100%;
}
.sf-hub-hero :deep(.el-input__wrapper) {
  background: #fff;
  box-shadow: none;
}
.sf-hub-hero :deep(.el-input__inner) {
  color: var(--el-text-color-primary);
}
.sf-hub-tabs {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 16px;
}
.sf-hub-tab {
  border: 0;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  border-radius: 999px;
  padding: 7px 14px;
  font-size: 13px;
  cursor: pointer;
}
.sf-hub-tab.is-active {
  background: var(--oa-accent);
  color: #fff;
  font-weight: 600;
}
.sf-hub-scope {
  margin-left: auto;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-hub-section {
  margin-bottom: 20px;
}
.sf-hub-section__head {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 8px;
  margin-bottom: 10px;
}
.sf-hub-section__head h3 {
  margin: 0;
  font-size: 14px;
  font-weight: 700;
}
.sf-hub-section__head span {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-hub-group {
  margin-top: 12px;
}
.sf-hub-quick {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(140px, 1fr));
  gap: 10px;
}
.sf-hub-quick__card {
  display: flex;
  flex-direction: column;
  gap: 8px;
  min-height: 108px;
  padding: 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-fill-color-blank);
  text-align: left;
  cursor: pointer;
}
.sf-hub-quick__card:hover {
  border-color: var(--el-color-primary-light-5);
  background: #fff;
}
.sf-hub-quick__card strong {
  font-size: 14px;
}
.sf-hub-quick__card small {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-hub-recent {
  display: flex;
  gap: 8px;
  overflow: auto;
  padding-bottom: 2px;
}
.sf-hub-recent__chip {
  flex: 0 0 auto;
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 7px 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 999px;
  background: #fff;
  cursor: pointer;
  font-size: 13px;
}
.sf-hub-recent__chip time {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-hub-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(230px, 1fr));
  gap: 12px;
}
.sf-hub-card {
  display: grid;
  grid-template-columns: 42px 1fr auto;
  gap: 10px;
  align-items: start;
  padding: 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-bg-color);
  cursor: pointer;
  transition: box-shadow 0.15s ease, border-color 0.15s ease, transform 0.15s ease;
}
.sf-hub-card:hover {
  transform: translateY(-1px);
  border-color: var(--el-color-primary-light-5);
  box-shadow: 0 8px 18px rgba(22, 50, 92, 0.08);
}
.sf-hub-card__icon {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  color: #fff;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 15px;
  font-weight: 700;
  flex-shrink: 0;
}
.sf-hub-card__icon.is-oa { background: #0f7a6c; }
.sf-hub-card__icon.is-crm { background: #b86a12; }
.sf-hub-card__icon.is-erp { background: #2f6fed; }
.sf-hub-card__icon.is-demo { background: #3d4f6f; }
.sf-hub-card__icon.is-lab { background: #6b5b8c; }
.sf-hub-card__body {
  min-width: 0;
}
.sf-hub-card__name {
  font-size: 14px;
  font-weight: 600;
  line-height: 1.35;
}
.sf-hub-card__meta {
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-hub-card__tags {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  margin-top: 8px;
}
.sf-hub-card__tags span {
  padding: 2px 7px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 11px;
}
.sf-hub-card__star {
  border: none;
  background: transparent;
  padding: 2px;
  cursor: pointer;
  line-height: 0;
  color: var(--el-text-color-secondary);
}
.sf-hub-card__star :deep(svg) {
  width: 16px;
  height: 16px;
}
.sf-hub-card__star.is-on {
  color: var(--el-color-warning);
}
.sf-hub-card__go {
  grid-column: 1 / -1;
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-top: 2px;
  padding-top: 10px;
  border-top: 1px dashed var(--el-border-color-lighter);
  color: var(--el-color-primary);
  font-size: 12px;
  font-weight: 600;
}
@media (max-width: 900px) {
  .sf-hub-hero {
    grid-template-columns: 1fr;
  }
}
</style>
