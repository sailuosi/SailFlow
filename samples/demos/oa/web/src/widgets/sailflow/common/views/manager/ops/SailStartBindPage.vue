<template>
  <formcard title="发起绑定" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-input
          v-model="filterBizKey"
          clearable
          placeholder="业务键 BizKey"
          style="width: 180px"
          @keyup.enter="reload"
        />
        <el-input
          v-model="filterOrgId"
          clearable
          placeholder="组织 OrgId（精确）"
          style="width: 180px"
          @keyup.enter="reload"
        />
        <el-checkbox v-model="enabledOnly">仅启用</el-checkbox>
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-button type="primary" @click="openCreate">新建绑定</el-button>
      </div>
    </template>

    <el-alert
      title="配置业务侧「单据填好 → 可启动哪些流程」。不驱动发起大厅；与 sf_effective_source 并列。"
      type="info"
      show-icon
      :closable="false"
      class="sf-sb-alert"
    />
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-sb-alert" />

    <el-table
      v-loading="loading"
      :data="rows"
      stripe
      border
      empty-text="暂无发起绑定"
      height="100%"
      class="sf-sb-table"
    >
      <el-table-column prop="SortNo" label="排序" width="70" />
      <el-table-column prop="BizKey" label="业务键" width="120" />
      <el-table-column prop="ProcessKey" label="流程键" min-width="140" show-overflow-tooltip />
      <el-table-column prop="Alias" label="别名" width="120" show-overflow-tooltip>
        <template #default="{ row }">{{ row.Alias || '—' }}</template>
      </el-table-column>
      <el-table-column prop="OrgId" label="组织" width="120" show-overflow-tooltip>
        <template #default="{ row }">{{ row.OrgId || '（公共）' }}</template>
      </el-table-column>
      <el-table-column prop="MatchQuery" label="条件" min-width="120" show-overflow-tooltip>
        <template #default="{ row }">{{ row.MatchQuery || '—' }}</template>
      </el-table-column>
      <el-table-column label="启用" width="70" align="center">
        <template #default="{ row }">
          <el-tag :type="row.Enabled === 1 ? 'success' : 'info'" size="small" effect="plain">
            {{ row.Enabled === 1 ? '是' : '否' }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="Tip" label="提示" min-width="120" show-overflow-tooltip />
      <el-table-column label="操作" width="140" fixed="right">
        <template #default="{ row }">
          <el-button link type="primary" @click="openEdit(row)">编辑</el-button>
          <el-button link type="danger" @click="onDelete(row)">删除</el-button>
        </template>
      </el-table-column>
    </el-table>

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
import { computed, onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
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
const rows = ref<StartBindRow[]>([]);
const filterBizKey = ref('');
const filterOrgId = ref('');
const enabledOnly = ref(false);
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

async function reload() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listStartBinds({
      BizKey: filterBizKey.value.trim() || undefined,
      OrgId: filterOrgId.value.trim() || undefined,
      EnabledOnly: enabledOnly.value || undefined
    });
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    if ((data as any)?.Status === -1 || (data as any)?.status === -1) {
      err.value = r.message || '加载失败';
      rows.value = [];
      return;
    }
    const list = Array.isArray(r.entity) ? r.entity : [];
    rows.value = list.map((x) => normalize(x as Record<string, unknown>));
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    rows.value = [];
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

onMounted(async () => {
  await loadProcesses();
  await reload();
});
</script>

<style scoped>
.sf-formcard-toolbar {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  align-items: center;
}
.sf-sb-alert {
  margin-bottom: 12px;
}
.sf-sb-table {
  width: 100%;
}
</style>
