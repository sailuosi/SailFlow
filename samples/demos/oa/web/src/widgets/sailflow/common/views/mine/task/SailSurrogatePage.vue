<template>
  <formcard title="流程委托" width="" flex stretch>
    <template #toolbar>
      <div class="sf-surr-toolbar">
        <el-checkbox v-model="notifyOnReset">短消息通知</el-checkbox>
        <el-button :loading="resetting" @click="onReset">重置全部代理</el-button>
        <el-button type="primary" @click="onAdd">新增委托</el-button>
        <el-button :loading="reloading" @click="reloadAll">刷新</el-button>
      </div>
    </template>
    <div class="sf-surr">
      <OrgTreeSidePane
        storage-key="sail-surrogate"
        title="规则筛选"
        :default-expanded="true"
        :default-width="260"
      >
        <div class="sf-surr-side">
          <div>
            <div class="sf-surr-side__label">规则状态</div>
            <button
              v-for="item in statusFilters"
              :key="item.code"
              type="button"
              class="sf-surr-side__item"
              :class="{ 'is-active': statusFilter === item.code }"
              @click="statusFilter = item.code"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <div>
            <div class="sf-surr-side__label">流程范围</div>
            <el-input v-model="processKeyword" clearable placeholder="筛选流程" size="small" />
            <button
              type="button"
              class="sf-surr-side__item"
              :class="{ 'is-active': processFilter === null }"
              @click="processFilter = null"
            >
              <span>不限流程</span>
              <em>{{ rules.length }}</em>
            </button>
            <button
              v-for="p in visibleProcessFilters"
              :key="p.id === '' ? '__all__' : p.id"
              type="button"
              class="sf-surr-side__item"
              :class="{ 'is-active': processFilter === p.id }"
              @click="processFilter = p.id"
            >
              <span>{{ p.name }}</span>
              <em>{{ p.count }}</em>
            </button>
          </div>
          <p class="sf-surr-note">指定流程优先于全部流程；部门规则优先于默认规则。同档取最近更新。不能委托给自己。</p>
        </div>
      </OrgTreeSidePane>

      <div class="sf-surr-main">
        <div class="sf-surr-hero">
          <div>
            <strong>今天谁在替你批？</strong>
            <p>部门规则只匹配发起人所在部门。空流程类型表示全部流程。</p>
          </div>
          <el-input
            v-model="keyword"
            clearable
            placeholder="搜索代理人、流程、部门"
            class="sf-surr-search"
          />
        </div>

        <div class="sf-surr-stats">
          <div class="sf-surr-stat"><span>生效规则</span><b>{{ liveCount }}</b></div>
          <div class="sf-surr-stat"><span>即将到期</span><b>{{ endingCount }}</b></div>
          <div class="sf-surr-stat"><span>我代别人办</span><b>{{ agentTotal }}</b></div>
          <div class="sf-surr-stat"><span>别人代我办</span><b>{{ proxiedTotal }}</b></div>
        </div>

        <div class="sf-surr-tabs">
          <button
            type="button"
            class="sf-surr-tab"
            :class="{ 'is-active': activeTab === 'setup' }"
            @click="activeTab = 'setup'"
          >
            设置代理
          </button>
          <button
            type="button"
            class="sf-surr-tab"
            :class="{ 'is-active': activeTab === 'agent' }"
            @click="activeTab = 'agent'"
          >
            我的代理
          </button>
          <button
            type="button"
            class="sf-surr-tab"
            :class="{ 'is-active': activeTab === 'proxied' }"
            @click="activeTab = 'proxied'"
          >
            被代理的
          </button>
          <span class="sf-surr-scope">{{ scopeLabel }}</span>
        </div>

        <section v-if="activeTab === 'setup'" class="sf-surr-cover">
          <header>
            <h3>当前覆盖</h3>
            <span>生效窗口内的规则</span>
          </header>
          <div v-if="coverChips.length" class="sf-surr-cover__row">
            <span v-for="chip in coverChips" :key="chip.key" class="sf-surr-chip">
              <b>{{ chip.process }}</b> → {{ chip.agent }}{{ chip.dept ? ' · ' + chip.dept : '' }}
            </span>
          </div>
          <el-empty v-else description="当前没有生效中的委托" :image-size="56" />
        </section>

        <SailSurrogateSetupPanel
          v-show="activeTab === 'setup'"
          ref="setupRef"
          :keyword="keyword"
          :status-filter="statusFilter"
          :process-filter="processFilter"
          @change="onRulesChange"
        />
        <SailSurrogateTodoList
          v-show="activeTab === 'agent'"
          ref="agentRef"
          mode="agent"
          @total="agentTotal = $event"
        />
        <SailSurrogateTodoList
          v-show="activeTab === 'proxied'"
          ref="proxiedRef"
          mode="proxied"
          @total="proxiedTotal = $event"
        />
      </div>
    </div>
  </formcard>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue';
import formcard from '@/ui/panels/formcard.vue';
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';
import SailSurrogateSetupPanel from './surrogate/SailSurrogateSetupPanel.vue';
import SailSurrogateTodoList from './surrogate/SailSurrogateTodoList.vue';

defineOptions({ name: 'SailSurrogatePage' });

type RuleRow = Record<string, unknown>;

const setupRef = ref<InstanceType<typeof SailSurrogateSetupPanel> | null>(null);
const agentRef = ref<InstanceType<typeof SailSurrogateTodoList> | null>(null);
const proxiedRef = ref<InstanceType<typeof SailSurrogateTodoList> | null>(null);

const activeTab = ref('setup');
const notifyOnReset = ref(true);
const resetting = ref(false);
const reloading = ref(false);
const keyword = ref('');
const processKeyword = ref('');
const statusFilter = ref('all');
const processFilter = ref<string | null>(null);
const rules = ref<RuleRow[]>([]);
const processOptions = ref<Array<{ id: string; name: string }>>([]);
const agentTotal = ref(0);
const proxiedTotal = ref(0);

function pick(row: RuleRow, ...keys: string[]) {
  for (const k of keys) {
    if (row[k] !== undefined && row[k] !== null && row[k] !== '') return row[k];
  }
  return undefined;
}

function parseAt(raw: unknown) {
  if (!raw) return null;
  const d = new Date(String(raw));
  return Number.isNaN(d.getTime()) ? null : d;
}

function statusOf(row: RuleRow) {
  if (Number(pick(row, 'enabled', 'Enabled') ?? 1) !== 1) return 'off';
  const now = Date.now();
  const start = parseAt(pick(row, 'startAt', 'StartAt'));
  const end = parseAt(pick(row, 'endAt', 'EndAt'));
  if (start && now < start.getTime()) return 'soon';
  if (end && now > end.getTime()) return 'expired';
  if (end && (end.getTime() - now) / 86400000 <= 5) return 'ending';
  return 'active';
}

const statusFilters = computed(() => {
  const counts = { all: rules.value.length, active: 0, soon: 0, expired: 0, off: 0 };
  for (const row of rules.value) {
    const s = statusOf(row);
    if (s === 'active' || s === 'ending') counts.active += 1;
    else counts[s as 'soon' | 'expired' | 'off'] += 1;
  }
  return [
    { code: 'all', name: '全部规则', count: counts.all },
    { code: 'active', name: '生效中', count: counts.active },
    { code: 'soon', name: '未开始', count: counts.soon },
    { code: 'expired', name: '已过期', count: counts.expired },
    { code: 'off', name: '已停用', count: counts.off }
  ];
});

const processFilters = computed(() => {
  const counts = new Map<string, number>();
  for (const row of rules.value) {
    const id = String(pick(row, 'processId', 'ProcessId') || '');
    counts.set(id, (counts.get(id) || 0) + 1);
  }
  const rows = [{ id: '', name: '全部流程', count: counts.get('') || 0 }];
  for (const p of processOptions.value) {
    rows.push({ id: p.id, name: p.name, count: counts.get(p.id) || 0 });
  }
  return rows;
});

const visibleProcessFilters = computed(() => {
  const kw = processKeyword.value.trim();
  if (!kw) return processFilters.value;
  return processFilters.value.filter(p => p.name.includes(kw));
});

const liveCount = computed(() =>
  rules.value.filter(r => {
    const s = statusOf(r);
    return s === 'active' || s === 'ending';
  }).length
);

const endingCount = computed(() => rules.value.filter(r => statusOf(r) === 'ending').length);

const coverChips = computed(() =>
  rules.value
    .filter(r => {
      const s = statusOf(r);
      return s === 'active' || s === 'ending';
    })
    .map((r, i) => {
      const pid = String(pick(r, 'processId', 'ProcessId') || '');
      const process = pid
        ? processOptions.value.find(p => p.id === pid)?.name || pid
        : '全部流程';
      const dept = String(pick(r, 'starterDeptNames', 'StarterDeptNames') || pick(r, 'starterDeptCodes', 'StarterDeptCodes') || '');
      return {
        key: String(pick(r, 'id', 'Id') || i),
        process,
        agent: String(pick(r, 'agentName', 'AgentName') || pick(r, 'agentId', 'AgentId') || '-'),
        dept
      };
    })
);

const scopeLabel = computed(() => {
  if (activeTab.value === 'agent') return '我的代理';
  if (activeTab.value === 'proxied') return '被代理的';
  return '设置代理';
});

function onRulesChange(payload: { rules: RuleRow[]; processes: Array<{ id: string; name: string }> }) {
  rules.value = payload.rules || [];
  processOptions.value = payload.processes || [];
}

function onAdd() {
  activeTab.value = 'setup';
  setupRef.value?.openEdit();
}

async function onReset() {
  resetting.value = true;
  try {
    await setupRef.value?.resetAll(notifyOnReset.value);
    await Promise.all([agentRef.value?.reload(), proxiedRef.value?.reload()]);
  } finally {
    resetting.value = false;
  }
}

async function reloadAll() {
  reloading.value = true;
  try {
    await Promise.all([
      setupRef.value?.reload(),
      agentRef.value?.reload(),
      proxiedRef.value?.reload()
    ]);
  } finally {
    reloading.value = false;
  }
}
</script>

<style scoped>
.sf-surr-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-surr {
  display: flex;
  min-height: 0;
  flex: 1;
  height: 100%;
}
.sf-surr-side {
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-height: 0;
  overflow: auto;
}
.sf-surr-side__label {
  margin-bottom: 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-surr-side__item {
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
.sf-surr-side__item em {
  font-style: normal;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-surr-side__item.is-active {
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-weight: 600;
}
.sf-surr-note {
  margin: 0;
  padding: 10px 12px;
  border-radius: 10px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.55;
}
.sf-surr-main {
  flex: 1;
  min-width: 0;
  min-height: 0;
  padding: 0 4px 12px 12px;
  overflow: auto;
}
.sf-surr-hero {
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
.sf-surr-hero p {
  margin: 6px 0 0;
  color: rgba(255, 255, 255, 0.78);
  font-size: 13px;
}
.sf-surr-search { width: 100%; }
.sf-surr-hero :deep(.el-input__wrapper) {
  background: #fff;
  box-shadow: none;
}
.sf-surr-hero :deep(.el-input__inner) {
  color: var(--el-text-color-primary);
}
.sf-surr-stats {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 10px;
  margin-bottom: 14px;
}
.sf-surr-stat {
  padding: 12px 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-fill-color-blank);
}
.sf-surr-stat span {
  display: block;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-surr-stat b {
  display: block;
  margin-top: 4px;
  font-size: 22px;
}
.sf-surr-tabs {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 16px;
}
.sf-surr-tab {
  border: 0;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  border-radius: 999px;
  padding: 7px 14px;
  font-size: 13px;
  cursor: pointer;
}
.sf-surr-tab.is-active {
  background: var(--oa-accent);
  color: #fff;
  font-weight: 600;
}
.sf-surr-scope {
  margin-left: auto;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-surr-cover { margin-bottom: 16px; }
.sf-surr-cover header {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  margin-bottom: 10px;
}
.sf-surr-cover h3 {
  margin: 0;
  font-size: 14px;
}
.sf-surr-cover span {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-surr-cover__row {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}
.sf-surr-chip {
  padding: 6px 10px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 999px;
  background: #fff;
  font-size: 12px;
  color: var(--el-text-color-regular);
}
@media (max-width: 900px) {
  .sf-surr-hero,
  .sf-surr-stats {
    grid-template-columns: 1fr;
  }
}
</style>
