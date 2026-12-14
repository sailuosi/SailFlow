<template>
  <div class="sf-biz-start-kit" :class="{ 'is-dialog': mode === 'dialog' }">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-biz-start-kit__alert" />
    <el-empty v-if="!loading && !candidates.length" description="未配置可发起流程" />

    <template v-else>
      <div v-if="candidates.length > 1" class="sf-biz-start-kit__pick">
        <div class="sf-biz-start-kit__label">选择流程</div>
        <el-radio-group v-model="selectedKey" class="sf-biz-start-kit__radios">
          <el-radio v-for="c in candidates" :key="bindKey(c)" :value="bindKey(c)" :disabled="c.Resolvable === false">
            {{ optionLabel(c) }}
          </el-radio>
        </el-radio-group>
      </div>

      <div v-if="current" class="sf-biz-start-kit__meta">
        <el-alert
          v-if="current.Tip"
          :title="current.Tip"
          type="info"
          show-icon
          :closable="false"
          class="sf-biz-start-kit__tip"
        />
        <el-collapse v-if="current.Description" class="sf-biz-start-kit__desc">
          <el-collapse-item title="说明" name="desc">
            <pre class="sf-biz-start-kit__desc-body">{{ current.Description }}</pre>
          </el-collapse-item>
        </el-collapse>
        <el-tag v-if="current.Resolvable === false" type="danger" size="small" effect="plain">
          流程键无法解析到启用定义
        </el-tag>
      </div>

      <KeepAlive :max="keepAliveMax">
        <SailStartLaunchPanel
          v-if="current && current.Resolvable !== false && current.ProcessId"
          :key="bindKey(current)"
          ref="panelRef"
          :process-id="String(current.ProcessId)"
          :version="String(current.Version || '1')"
          :conditions="mergedConditions"
          :start-unit-id="orgId || ''"
          :show-start-unit="showStartUnit"
          :hide-submit="false"
          :submit-label="submitLabel"
          @submit="onPanelSubmit"
        />
      </KeepAlive>
    </template>

    <div v-if="loading" class="sf-biz-start-kit__loading" v-loading="true" />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import {
  listStartBindForBiz,
  startByBind,
  type StartBindCandidate,
  type StartBindBizQuery
} from '@sail/api/startBind';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import SailStartLaunchPanel from './SailStartLaunchPanel.vue';

defineOptions({ name: 'SailBizStartKit' });

const props = withDefaults(
  defineProps<{
    bizKey: string;
    orgId?: string;
    contextQuery?: string | Record<string, string>;
    bizPk?: string;
    appInstanceCode?: string;
    conditions?: Record<string, string>;
    mode?: 'embed' | 'dialog';
    showStartUnit?: boolean;
    submitLabel?: string;
    keepAliveMax?: number;
  }>(),
  {
    orgId: '',
    mode: 'embed',
    showStartUnit: false,
    submitLabel: '提交审批',
    keepAliveMax: 8
  }
);

const emit = defineEmits<{
  started: [payload: { processInstanceId: string; bind: StartBindCandidate }];
}>();

const loading = ref(false);
const err = ref('');
const candidates = ref<StartBindCandidate[]>([]);
const selectedKey = ref('');
const panelRef = ref<InstanceType<typeof SailStartLaunchPanel> | null>(null);

const current = computed(() =>
  candidates.value.find((c) => bindKey(c) === selectedKey.value) || null
);

const contextMap = computed(() => {
  if (!props.contextQuery) return undefined;
  if (typeof props.contextQuery === 'string') return undefined;
  return props.contextQuery;
});
const contextQueryStr = computed(() =>
  typeof props.contextQuery === 'string' ? props.contextQuery : undefined
);

const mergedConditions = computed(() => ({ ...(props.conditions || {}) }));

function bindKey(c: StartBindCandidate) {
  if (c.Id) return String(c.Id);
  return `${c.ProcessKey || ''}@${c.OrgId || ''}@${c.MatchQuery || ''}`;
}

function optionLabel(c: StartBindCandidate) {
  const alias = String(c.Alias || '').trim();
  if (alias) return alias;
  const name = String(c.ProcessName || c.ProcessKey || '').trim();
  return name || bindKey(c);
}

function normalizeCandidate(raw: Record<string, unknown>): StartBindCandidate {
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
    ProcessId: String(pickField(raw, 'ProcessId', 'processId') ?? ''),
    Version: String(pickField(raw, 'Version', 'version') ?? '1'),
    ProcessName: String(pickField(raw, 'ProcessName', 'processName') ?? ''),
    Resolvable: (() => {
      const v = pickField(raw, 'Resolvable', 'resolvable');
      if (v === false || v === 0 || v === '0') return false;
      return true;
    })()
  };
}

async function reload() {
  if (!props.bizKey?.trim()) {
    candidates.value = [];
    return;
  }
  loading.value = true;
  err.value = '';
  try {
    const data = await listStartBindForBiz({
      BizKey: props.bizKey.trim(),
      OrgId: props.orgId?.trim() || undefined,
      ContextQuery: contextQueryStr.value,
      Context: contextMap.value
    });
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    if ((data as any)?.Status === -1 || (data as any)?.status === -1) {
      err.value = r.message || '加载可发起流程失败';
      candidates.value = [];
      return;
    }
    const list = Array.isArray(r.entity) ? r.entity : [];
    candidates.value = list.map((x) => normalizeCandidate(x as Record<string, unknown>));
    const keys = new Set(candidates.value.map(bindKey));
    if (!selectedKey.value || !keys.has(selectedKey.value)) {
      selectedKey.value = candidates.value.length ? bindKey(candidates.value[0]) : '';
    }
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    candidates.value = [];
  } finally {
    loading.value = false;
  }
}

async function onPanelSubmit(launch: Record<string, unknown>) {
  const edge = current.value;
  if (!edge) return;
  const bizPk = String(props.bizPk || props.appInstanceCode || '').trim();
  const body: StartBindBizQuery = {
    BizKey: props.bizKey.trim(),
    OrgId: props.orgId?.trim() || undefined,
    ContextQuery: contextQueryStr.value,
    Context: contextMap.value,
    ProcessKey: edge.ProcessKey,
    BindId: edge.Id || undefined,
    BizPk: bizPk || undefined,
    AppInstanceCode: bizPk || undefined,
    Conditions: props.conditions,
    StartUnitId: String(launch.StartUnitId || props.orgId || '') || undefined,
    StartUnitCode: String(launch.StartUnitCode || '') || undefined,
    StartUnitName: String(launch.StartUnitName || '') || undefined,
    Hurry: Number(launch.Hurry || 0) || undefined,
    Tips: launch.Tips ? String(launch.Tips) : undefined,
    RowPara: launch.RowPara ? String(launch.RowPara) : undefined,
    NextActivityPerformers: launch.NextActivityPerformers as StartBindBizQuery['NextActivityPerformers'],
    NextPerformerType: launch.NextPerformerType as number | undefined
  };
  try {
    const data = await startByBind(body);
    const r = unpackSailResult<Record<string, unknown>>(data);
    if ((data as any)?.Status === -1 || (data as any)?.status === -1) {
      ElMessage.error(r.message || '发起失败');
      return;
    }
    const entity = (r.entity || {}) as Record<string, unknown>;
    const piId = String(
      pickField(entity, 'processInstanceId', 'ProcessInstanceId') || r.newId || ''
    );
    if (piId && panelRef.value?.persistPreselect) {
      try {
        await panelRef.value.persistPreselect(piId);
      } catch (pe: unknown) {
        ElMessage.warning(
          pe instanceof Error
            ? `流程已发起，但预选写入失败：${pe.message}`
            : '流程已发起，但预选写入失败'
        );
      }
    }
    ElMessage.success(r.message || '已发起');
    emit('started', { processInstanceId: piId, bind: edge });
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

watch(
  () => [props.bizKey, props.orgId, props.contextQuery] as const,
  () => {
    void reload();
  }
);

onMounted(() => {
  void reload();
});

defineExpose({ reload });
</script>

<style scoped>
.sf-biz-start-kit {
  width: 100%;
}
.sf-biz-start-kit__alert {
  margin-bottom: 12px;
}
.sf-biz-start-kit__pick {
  margin-bottom: 12px;
}
.sf-biz-start-kit__label {
  margin-bottom: 6px;
  font-size: 13px;
  color: var(--el-text-color-regular);
}
.sf-biz-start-kit__radios {
  display: flex;
  flex-wrap: wrap;
  gap: 8px 16px;
}
.sf-biz-start-kit__meta {
  margin-bottom: 12px;
}
.sf-biz-start-kit__tip {
  margin-bottom: 8px;
}
.sf-biz-start-kit__desc-body {
  margin: 0;
  white-space: pre-wrap;
  font-family: inherit;
  font-size: 13px;
  color: var(--el-text-color-regular);
}
.sf-biz-start-kit__loading {
  min-height: 80px;
}
</style>
