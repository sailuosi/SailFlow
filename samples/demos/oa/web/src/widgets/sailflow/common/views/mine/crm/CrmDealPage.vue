<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">合同</div>
      <div class="biz-page__actions">
        <CrmNav />
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="open()">新建草稿</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert
        title="FormCode=CrmDeal · 先草稿再经发起绑定启流。仅草稿可删除。"
        type="info"
        show-icon
        :closable="false"
        class="biz-page__alert"
      />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无合同">
        <el-table-column prop="DealNo" label="编号" width="160" />
        <el-table-column prop="DealName" label="名称" min-width="140" />
        <el-table-column prop="AccountName" label="客户" width="140" />
        <el-table-column prop="Amount" label="金额" width="110" />
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="docStatusType(row.DocStatus)" size="small">{{ docStatusLabel(row.DocStatus) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="240" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="goDetail(row)">详情</el-button>
            <el-button v-if="canDraftEdit(row.DocStatus)" link type="primary" @click="openStart(row)">提交</el-button>
            <el-button v-if="Number(row.DocStatus) === 0" link type="danger" @click="remove(row)">删除</el-button>
            <el-button v-if="row.ProcInstId" link type="primary" @click="goFlow(row)">流程</el-button>
          </template>
        </el-table-column>
      </el-table>
    </main>
    <el-dialog v-model="visible" title="新建合同草稿" width="520px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="名称" required><el-input v-model="form.DealName" /></el-form-item>
        <el-form-item label="客户">
          <el-select v-model="form.AccountId" filterable clearable style="width: 100%" @change="onAccount">
            <el-option
              v-for="a in accounts"
              :key="String(a.AccountId)"
              :label="a.AccountName"
              :value="String(a.AccountId)"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="金额"><el-input-number v-model="form.Amount" :min="0" /></el-form-item>
        <el-form-item label="备注"><el-input v-model="form.Remark" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="visible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="create">保存草稿</el-button>
      </template>
    </el-dialog>

    <CrmDealStartDialog
      v-model="startVisible"
      :deal-id="startDealId"
      :org-id="startOrgId"
      :amount="startAmount"
      @done="onStartDone"
    />
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { asRows, canDraftEdit, docStatusLabel, docStatusType, sailFail, type BizRow } from '@sail/api/bizDoc';
import { CRM_DEAL_DETAIL_PATH, deleteDeal, listAccounts, listDeals, saveDeal } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmNav from './CrmNav.vue';
import CrmDealStartDialog from './CrmDealStartDialog.vue';

defineOptions({ name: 'CrmDealPage' });

const router = useRouter();
const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<BizRow[]>([]);
const accounts = ref<BizRow[]>([]);
const visible = ref(false);
const form = reactive<BizRow>({ DealName: '', AccountId: '', AccountName: '', Amount: 0, Remark: '' });

const startVisible = ref(false);
const startDealId = ref('');
const startOrgId = ref('');
const startAmount = ref(0);

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listDeals();
    const packed = unpackSailResult<BizRow[]>(data);
    if (sailFail(data)) {
      err.value = packed.message || '加载失败';
      rows.value = [];
      return;
    }
    rows.value = asRows(packed.entity);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

async function open() {
  form.DealName = '';
  form.AccountId = '';
  form.AccountName = '';
  form.Amount = 0;
  form.Remark = '';
  visible.value = true;
  if (!accounts.value.length) {
    const data = await listAccounts();
    const packed = unpackSailResult<BizRow[]>(data);
    accounts.value = sailFail(data) ? [] : asRows(packed.entity);
  }
}

function onAccount(id: string) {
  form.AccountName = accounts.value.find((a) => String(a.AccountId) === id)?.AccountName || '';
}

async function create() {
  if (!String(form.DealName || '').trim()) {
    ElMessage.warning('请填写名称');
    return;
  }
  saving.value = true;
  try {
    const data = await saveDeal({
      DealName: form.DealName,
      AccountId: form.AccountId || null,
      AccountName: form.AccountName,
      Amount: form.Amount,
      Remark: form.Remark
    });
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return;
    }
    ElMessage.success('已建草稿');
    visible.value = false;
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

function openStart(row: BizRow) {
  const id = String(row.DealId || '').trim();
  if (!id) {
    ElMessage.warning('缺少合同 Id');
    return;
  }
  startDealId.value = id;
  startOrgId.value = String(row.OrgId || '');
  startAmount.value = Number(row.Amount) || 0;
  startVisible.value = true;
}

async function onStartDone(payload: { processInstanceId: string }) {
  await load();
  if (payload.processInstanceId) {
    router.push({
      path: '/sail/process-detail',
      query: { processInstanceId: payload.processInstanceId }
    });
  }
}

async function remove(row: BizRow) {
  try {
    await ElMessageBox.confirm('删除该草稿合同？', '确认', { type: 'warning' });
  } catch {
    return;
  }
  const data = await deleteDeal(String(row.DealId));
  const packed = unpackSailResult(data);
  if (sailFail(data)) {
    ElMessage.error(packed.message || '删除失败');
    return;
  }
  ElMessage.success('已删除');
  await load();
}

function goDetail(row: BizRow) {
  router.push({ path: CRM_DEAL_DETAIL_PATH, query: { id: String(row.DealId) } });
}
function goFlow(row: BizRow) {
  router.push({ path: '/sail/process-detail', query: { processInstanceId: String(row.ProcInstId) } });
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
