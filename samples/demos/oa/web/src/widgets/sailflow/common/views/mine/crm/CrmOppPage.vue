<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">商机</div>
      <div class="biz-page__actions">
        <CrmNav />
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button @click="openStage()">阶段</el-button>
        <el-button type="primary" @click="open()">新建商机</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="stages" size="small" border class="biz-page__alert" empty-text="暂无阶段">
        <el-table-column prop="SortNo" label="序" width="70" />
        <el-table-column prop="StageName" label="阶段" min-width="140" />
        <el-table-column prop="WinPct" label="赢单%" width="90" />
        <el-table-column label="操作" width="90">
          <template #default="{ row }"><el-button link type="primary" @click="openStage(row)">编辑</el-button></template>
        </el-table-column>
      </el-table>
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无商机">
        <el-table-column prop="OppName" label="商机" min-width="160" />
        <el-table-column prop="AccountName" label="客户" width="140" />
        <el-table-column prop="Amount" label="金额" width="110" />
        <el-table-column prop="StageName" label="阶段" width="120" />
        <el-table-column prop="OwnerName" label="负责人" width="100" />
        <el-table-column label="操作" width="90" fixed="right">
          <template #default="{ row }"><el-button link type="primary" @click="open(row)">编辑</el-button></template>
        </el-table-column>
      </el-table>
    </main>

    <el-dialog v-model="visible" :title="form.OppId ? '编辑商机' : '新建商机'" width="520px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="名称" required><el-input v-model="form.OppName" /></el-form-item>
        <el-form-item label="客户">
          <el-select v-model="form.AccountId" filterable clearable style="width: 100%" @change="onAccount">
            <el-option v-for="a in accounts" :key="String(a.AccountId)" :label="a.AccountName" :value="String(a.AccountId)" />
          </el-select>
        </el-form-item>
        <el-form-item label="金额"><el-input-number v-model="form.Amount" :min="0" /></el-form-item>
        <el-form-item label="阶段">
          <el-select v-model="form.StageId" clearable style="width: 100%" @change="onStage">
            <el-option v-for="s in stages" :key="String(s.StageId)" :label="s.StageName" :value="String(s.StageId)" />
          </el-select>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="visible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="save">保存</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="stageVisible" :title="stage.StageId ? '编辑阶段' : '新建阶段'" width="420px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="名称" required><el-input v-model="stage.StageName" /></el-form-item>
        <el-form-item label="排序"><el-input-number v-model="stage.SortNo" :min="0" /></el-form-item>
        <el-form-item label="赢单%"><el-input-number v-model="stage.WinPct" :min="0" :max="100" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="stageVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="saveStageRow">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import { asRows, guidText, sailFail, type BizRow } from '@sail/api/bizDoc';
import { listAccounts, listOpps, listStages, saveOpp, saveStage } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmNav from './CrmNav.vue';

defineOptions({ name: 'CrmOppPage' });

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<BizRow[]>([]);
const stages = ref<BizRow[]>([]);
const accounts = ref<BizRow[]>([]);
const visible = ref(false);
const stageVisible = ref(false);
const form = reactive<BizRow>({ OppName: '', AccountId: '', AccountName: '', Amount: 0, StageId: '', StageName: '' });
const stage = reactive<BizRow>({ StageName: '', SortNo: 1, WinPct: 10 });

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const [o, s, a] = await Promise.all([listOpps(), listStages(), listAccounts()]);
    const op = unpackSailResult<BizRow[]>(o);
    const sp = unpackSailResult<BizRow[]>(s);
    const ap = unpackSailResult<BizRow[]>(a);
    if (sailFail(o)) err.value = op.message || '加载失败';
    rows.value = sailFail(o) ? [] : asRows(op.entity);
    stages.value = sailFail(s) ? [] : asRows(sp.entity);
    accounts.value = sailFail(a) ? [] : asRows(ap.entity);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

function onAccount(id: string) {
  const hit = accounts.value.find((x) => String(x.AccountId) === id);
  form.AccountName = hit?.AccountName || '';
}
function onStage(id: string) {
  const hit = stages.value.find((x) => String(x.StageId) === id);
  form.StageName = hit?.StageName || '';
}

function open(row?: BizRow) {
  form.OppId = guidText(row?.OppId) || undefined;
  form.OppName = row?.OppName || '';
  form.AccountId = guidText(row?.AccountId) || '';
  form.AccountName = row?.AccountName || '';
  form.Amount = Number(row?.Amount) || 0;
  form.StageId = guidText(row?.StageId) || '';
  form.StageName = row?.StageName || '';
  form.OwnerId = row?.OwnerId;
  form.OwnerName = row?.OwnerName;
  visible.value = true;
}

function openStage(row?: BizRow) {
  stage.StageId = guidText(row?.StageId) || undefined;
  stage.StageName = row?.StageName || '';
  stage.SortNo = Number(row?.SortNo ?? stages.value.length + 1);
  stage.WinPct = Number(row?.WinPct ?? 10);
  stageVisible.value = true;
}

async function save() {
  if (!String(form.OppName || '').trim()) {
    ElMessage.warning('请填写名称');
    return;
  }
  saving.value = true;
  try {
    const body: BizRow = {
      OppName: form.OppName,
      AccountId: form.AccountId || null,
      AccountName: form.AccountName,
      Amount: form.Amount,
      StageId: form.StageId || null,
      StageName: form.StageName,
      OwnerId: form.OwnerId,
      OwnerName: form.OwnerName
    };
    if (form.OppId) body.OppId = form.OppId;
    const data = await saveOpp(body);
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return;
    }
    ElMessage.success('已保存');
    visible.value = false;
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function saveStageRow() {
  if (!String(stage.StageName || '').trim()) {
    ElMessage.warning('请填写阶段名');
    return;
  }
  saving.value = true;
  try {
    const body: BizRow = { StageName: stage.StageName, SortNo: stage.SortNo, WinPct: stage.WinPct };
    if (stage.StageId) body.StageId = stage.StageId;
    const data = await saveStage(body);
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return;
    }
    ElMessage.success('阶段已保存');
    stageVisible.value = false;
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

onMounted(load);
</script>

<style scoped>
.biz-page { min-height: 100%; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: #fff; flex-wrap: wrap; }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__actions { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
</style>
