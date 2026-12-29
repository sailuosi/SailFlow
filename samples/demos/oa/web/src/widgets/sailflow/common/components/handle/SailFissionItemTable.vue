<template>
  <section v-if="visible" class="sf-fission-table sf-no-print">
    <header class="sf-fission-table__head">
      <strong>裂变明细</strong>
      <span class="sf-fission-table__hint">未选任何行时整群办理。选择行结论后，其余行{{ unnamed }}。已通过行只读。</span>
    </header>
    <p v-if="progressText" class="sf-fission-table__progress">{{ progressText }}</p>
    <el-table :data="rows" size="small" border max-height="360">
      <el-table-column prop="itemBizPK" label="行主键" min-width="120" />
      <el-table-column prop="title" label="标题" min-width="140" />
      <el-table-column label="状态" width="110">
        <template #default="{ row }">
          <el-tag v-if="row.frozen" type="success" size="small" effect="plain">已通过</el-tag>
          <el-tag v-else size="small" effect="plain">{{ stateLabel(row.state) }}</el-tag>
        </template>
      </el-table-column>
      <el-table-column v-if="editable" label="本行结论" width="160">
        <template #default="{ row }">
          <el-select
            v-if="!row.readonly"
            v-model="row.verb"
            clearable
            placeholder="未选择"
            style="width: 130px"
          >
            <el-option v-for="opt in verbOptions" :key="opt.value" :label="opt.label" :value="opt.value" />
          </el-select>
          <span v-else class="sf-fission-table__muted">只读</span>
        </template>
      </el-table-column>
      <el-table-column v-if="editable && targets.length && rows.some(r => r.verb === 'SendBack')" label="退回到" min-width="150">
        <template #default="{ row }">
          <el-select v-if="row.verb === 'SendBack' && !row.readonly" v-model="row.target" clearable placeholder="默认上一岗">
            <el-option v-for="n in targets" :key="n.id" :value="n.id" :label="n.name" />
          </el-select>
        </template>
      </el-table-column>
      <el-table-column v-if="editable" label="行意见" min-width="170">
        <template #default="{ row }">
          <el-input v-if="row.verb && !row.readonly" v-model="row.opinion" maxlength="500" clearable />
        </template>
      </el-table-column>
    </el-table>
    <ul v-if="otherCohorts.length" class="sf-fission-table__others">
      <li v-for="c in otherCohorts" :key="c.cohortId">
        其它活群 {{ c.direction || '-' }} · {{ c.itemCount }} 条
        <template v-if="c.joinHold">（汇聚等待）</template>
      </li>
    </ul>
  </section>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { pickField } from '@sail/utils/sailResult';

export type SailFissionDecisionPayload = {
  ItemId: string;
  ItemBizPK: string;
  Verb: string;
  Opinion?: string;
  SendBackTargetActivityId?: string;
};

type Row = {
  itemId: string;
  itemBizPK: string;
  title: string;
  state: string;
  frozen: boolean;
  readonly: boolean;
  verb: string;
  opinion: string;
  target: string;
};

const props = withDefaults(
  defineProps<{
    fission?: Record<string, unknown> | null;
    previousNodes?: Record<string, unknown>[];
    canHandle?: boolean;
    hasBackSrc?: boolean;
  }>(),
  {
    fission: null,
    canHandle: false,
    hasBackSrc: false
  }
);

const targets = computed(() => (props.previousNodes || []).map(n => {
  const id = String(pickField(n, 'ActivityId', 'activityId') || '');
  return { id, name: String(pickField(n, 'ActivityName', 'activityName') || id) };
}).filter(n => n.id));
const rows = ref<Row[]>([]);
const otherCohorts = ref<Array<{ cohortId: string; direction: string; itemCount: number; joinHold: boolean }>>([]);

const visible = computed(() => {
  const f = props.fission || {};
  const enabled = Boolean(pickField(f, 'Enabled', 'enabled'));
  return enabled && rows.value.length > 0;
});

const unnamed = computed(() => pickField(props.fission || {}, 'UnnamedDefault', 'unnamedDefault') === 'Approve' ? '自动通过' : '暂不处理');

const progressText = computed(() => {
  const f = props.fission || {};
  const live = Number(pickField(f, 'LiveCount', 'liveCount') || 0);
  if (!live && !rows.value.length) return '';
  const arrived = Number(pickField(f, 'ArrivedCount', 'arrivedCount') || 0);
  const returned = Number(pickField(f, 'ReturnedCount', 'returnedCount') || 0);
  const rejected = Number(pickField(f, 'RejectedCount', 'rejectedCount') || 0);
  const released = Number(pickField(f, 'ReleasedCount', 'releasedCount') || 0);
  const cohorts = Number(pickField(f, 'LiveCohortCount', 'liveCohortCount') || 0);
  const gen = Number(pickField(f, 'MaxGeneration', 'maxGeneration') || 0);
  const policy = String(pickField(f, 'JoinPolicy', 'joinPolicy') || '');
  const cohortLimit = Number(pickField(f, 'MaxLiveCohorts', 'maxLiveCohorts') || 32);
  const genLimit = Number(pickField(f, 'MaxGenerationLimit', 'maxGenerationLimit') ?? 8);
  return `存活 ${live} · 待汇聚 ${arrived} · 回改 ${returned} · 已放行 ${released} · 驳回 ${rejected} · 活群 ${cohorts}/${cohortLimit} · 世代 ${gen}/${genLimit}${policy ? ' · ' + policy : ''}`;
});

const editable = computed(() => Boolean(props.canHandle) && visible.value);

const verbOptions = computed(() =>
  props.hasBackSrc
    ? [
        { value: 'Resend', label: '返送' },
        { value: 'Approve', label: '通过' },
        { value: 'SendBack', label: '退回' },
        { value: 'Reject', label: '驳回' },
        { value: 'Hold', label: '暂不处理' }
      ]
    : [
        { value: 'Approve', label: '通过' },
        { value: 'SendBack', label: '退回' },
        { value: 'Reject', label: '驳回' },
        { value: 'Hold', label: '暂不处理' }
      ]
);

function stateLabel(state: string) {
  if (state === 'Returned') return '已退回';
  if (state === 'PassedHold') return '待汇聚';
  if (state === 'Released') return '已放行';
  if (state === 'Rejected') return '已驳回';
  if (state === 'Cancelled') return '已作废';
  return '办理中';
}

function applyFission(raw: Record<string, unknown> | null | undefined) {
  const f = raw || {};
  const items = (pickField<Record<string, unknown>[]>(f, 'Items', 'items') || []) as Record<string, unknown>[];
  rows.value = items.map(it => ({
    itemId: String(pickField(it, 'ItemId', 'itemId') || ''),
    itemBizPK: String(pickField(it, 'ItemBizPK', 'itemBizPK') || ''),
    title: String(pickField(it, 'Title', 'title') || ''),
    state: String(pickField(it, 'State', 'state') || ''),
    frozen: Boolean(pickField(it, 'Frozen', 'frozen')),
    readonly: Boolean(pickField(it, 'Readonly', 'readonly')),
    target: '',
    opinion: '',
    verb: ''
  }));
  const others = (pickField<Record<string, unknown>[]>(f, 'OtherCohorts', 'otherCohorts') || []) as Record<
    string,
    unknown
  >[];
  otherCohorts.value = others.map(c => ({
    cohortId: String(pickField(c, 'CohortId', 'cohortId') || ''),
    direction: String(pickField(c, 'Direction', 'direction') || ''),
    itemCount: Number(pickField(c, 'ItemCount', 'itemCount') || 0),
    joinHold: Boolean(pickField(c, 'JoinHold', 'joinHold'))
  }));
}

watch(
  () => props.fission,
  v => applyFission(v),
  { immediate: true, deep: true }
);

function collect(_toolbarVerb: string): SailFissionDecisionPayload[] {
  if (!visible.value) return [];
  const editableRows = rows.value.filter(r => !r.readonly && !r.frozen);
  if (!editableRows.length) return [];
  const anyNamed = editableRows.some(r => Boolean(r.verb));
  if (!anyNamed) return [];
  return editableRows.filter(r => r.verb).map(r => ({
    ItemId: r.itemId,
    ItemBizPK: r.itemBizPK,
    Opinion: r.opinion.trim() || undefined,
    SendBackTargetActivityId: r.verb === 'SendBack' && r.target ? r.target : undefined,
    Verb: r.verb
  }));
}

function currentCohortId() {
  return String(pickField(props.fission || {}, 'CurrentCohortId', 'currentCohortId') || '');
}

defineExpose({ collect, currentCohortId, visible });
</script>

<style scoped>
.sf-fission-table {
  margin-top: 16px;
  padding-top: 12px;
  border-top: 1px dashed var(--el-border-color-lighter);
}
.sf-fission-table__head {
  display: flex;
  align-items: baseline;
  gap: 8px;
  margin-bottom: 8px;
}
.sf-fission-table__hint {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-fission-table__progress {
  margin: 0 0 8px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-fission-table__muted {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-fission-table__others {
  margin: 8px 0 0;
  padding-left: 18px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>
