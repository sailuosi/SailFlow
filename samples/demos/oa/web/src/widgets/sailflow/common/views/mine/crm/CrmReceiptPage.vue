<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">回款</div>
      <div class="biz-page__actions">
        <CrmNav />
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="open()">新建草稿</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert title="FormCode=CrmReceipt · 必须关联合同 DealId。先草稿再提交。" type="info" show-icon :closable="false" class="biz-page__alert" />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无回款">
        <el-table-column prop="ReceiptNo" label="编号" width="160" />
        <el-table-column prop="DealName" label="合同" min-width="140" />
        <el-table-column prop="AccountName" label="客户" width="120" />
        <el-table-column prop="Amount" label="金额" width="100" />
        <el-table-column label="方式" width="80">
          <template #default="{ row }">{{ payWayLabel(row.PayWay) }}</template>
        </el-table-column>
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="docStatusType(row.DocStatus)" size="small">{{ docStatusLabel(row.DocStatus) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="240" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="goDetail(row)">详情</el-button>
            <el-button v-if="canDraftEdit(row.DocStatus)" link type="primary" @click="submit(row)">提交</el-button>
            <el-button v-if="Number(row.DocStatus) === 0" link type="danger" @click="remove(row)">删除</el-button>
            <el-button v-if="row.ProcInstId" link type="primary" @click="goFlow(row)">流程</el-button>
          </template>
        </el-table-column>
      </el-table>
    </main>
    <el-dialog v-model="visible" title="新建回款草稿" width="520px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="合同" required>
          <el-select v-model="form.DealId" filterable style="width: 100%" @change="onDeal">
            <el-option v-for="d in deals" :key="String(d.DealId)" :label="d.DealName || d.DealNo" :value="String(d.DealId)" />
          </el-select>
        </el-form-item>
        <el-form-item label="客户"><el-input v-model="form.AccountName" /></el-form-item>
        <el-form-item label="金额"><el-input-number v-model="form.Amount" :min="0" /></el-form-item>
        <el-form-item label="方式">
          <el-select v-model="form.PayWay" style="width: 160px">
            <el-option v-for="p in PAY_WAYS" :key="p.value" :label="p.label" :value="p.value" />
          </el-select>
        </el-form-item>
        <el-form-item label="备注"><el-input v-model="form.Remark" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="visible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="create">保存草稿</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { asRows, canDraftEdit, docStatusLabel, docStatusType, sailFail, type BizRow } from '@sail/api/bizDoc';
import {
  CRM_RECEIPT_DETAIL_PATH,
  PAY_WAYS,
  deleteReceipt,
  listDeals,
  listReceipts,
  payWayLabel,
  saveReceipt,
  submitReceipt
} from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmNav from './CrmNav.vue';

defineOptions({ name: 'CrmReceiptPage' });

const router = useRouter();
const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<BizRow[]>([]);
const deals = ref<BizRow[]>([]);
const visible = ref(false);
const form = reactive<BizRow>({ DealId: '', DealName: '', AccountName: '', Amount: 0, PayWay: 2, Remark: '' });

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listReceipts();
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
  form.DealId = '';
  form.DealName = '';
  form.AccountName = '';
  form.Amount = 0;
  form.PayWay = 2;
  form.Remark = '';
  visible.value = true;
  if (!deals.value.length) {
    const data = await listDeals();
    deals.value = sailFail(data) ? [] : asRows(unpackSailResult(data).entity);
  }
}

function onDeal(id: string) {
  const hit = deals.value.find((d) => String(d.DealId) === id);
  form.DealName = hit?.DealName || '';
  form.AccountName = hit?.AccountName || form.AccountName;
}

async function create() {
  if (!form.DealId) {
    ElMessage.warning('请选择合同');
    return;
  }
  saving.value = true;
  try {
    const data = await saveReceipt({
      DealId: form.DealId,
      DealName: form.DealName,
      AccountName: form.AccountName,
      Amount: form.Amount,
      PayWay: form.PayWay,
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

async function submit(row: BizRow) {
  const data = await submitReceipt(String(row.ReceiptId));
  const packed = unpackSailResult(data);
  if (sailFail(data)) {
    ElMessage.error(packed.message || '提交失败');
    return;
  }
  ElMessage.success('已提交审批');
  await load();
}

async function remove(row: BizRow) {
  try {
    await ElMessageBox.confirm('删除该草稿回款？', '确认', { type: 'warning' });
  } catch {
    return;
  }
  const data = await deleteReceipt(String(row.ReceiptId));
  const packed = unpackSailResult(data);
  if (sailFail(data)) {
    ElMessage.error(packed.message || '删除失败');
    return;
  }
  ElMessage.success('已删除');
  await load();
}

function goDetail(row: BizRow) {
  router.push({ path: CRM_RECEIPT_DETAIL_PATH, query: { id: String(row.ReceiptId) } });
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
