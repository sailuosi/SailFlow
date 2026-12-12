<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">回款详情</div>
      <div class="biz-page__actions">
        <el-button @click="router.push(CRM_RECEIPT_LIST_PATH)">列表</el-button>
        <el-button v-if="row?.ProcInstId" type="primary" @click="goFlow">流程</el-button>
        <el-button v-if="editable" :loading="saving" type="primary" @click="save">保存</el-button>
        <el-button v-if="editable" :loading="submitting" @click="submit">提交审批</el-button>
      </div>
    </header>
    <main v-loading="loading" class="biz-page__main">
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-form v-if="row" label-width="90px" class="head-form" :disabled="!editable">
        <el-form-item label="状态">
          <el-tag :type="docStatusType(row.DocStatus)">{{ docStatusLabel(row.DocStatus) }} · {{ row.ReceiptNo }}</el-tag>
        </el-form-item>
        <el-form-item label="合同" required>
          <el-select v-model="row.DealId" filterable style="width: 320px" @change="onDeal">
            <el-option v-for="d in deals" :key="String(d.DealId)" :label="d.DealName || d.DealNo" :value="String(d.DealId)" />
          </el-select>
        </el-form-item>
        <el-form-item label="客户"><el-input v-model="row.AccountName" /></el-form-item>
        <el-form-item label="金额"><el-input-number v-model="row.Amount" :min="0" /></el-form-item>
        <el-form-item label="方式">
          <el-select v-model="row.PayWay" style="width: 160px">
            <el-option v-for="p in PAY_WAYS" :key="p.value" :label="p.label" :value="p.value" />
          </el-select>
        </el-form-item>
        <el-form-item label="到账">
          <el-date-picker v-model="row.ReceivedAt" type="datetime" value-format="YYYY-MM-DDTHH:mm:ss" />
        </el-form-item>
        <el-form-item label="计划">
          <el-select v-model="row.PlanId" clearable filterable style="width: 320px">
            <el-option v-for="p in plans" :key="String(p.PlanId)" :label="planLabel(p)" :value="String(p.PlanId)" />
          </el-select>
        </el-form-item>
        <el-form-item label="备注"><el-input v-model="row.Remark" type="textarea" :rows="2" /></el-form-item>
      </el-form>
    </main>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { asRows, canDraftEdit, docStatusLabel, docStatusType, fmtTime, guidText, sailFail, type BizRow } from '@sail/api/bizDoc';
import { CRM_RECEIPT_LIST_PATH, PAY_WAYS, listDeals, listPlans, listReceipts, saveReceipt, submitReceipt } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'CrmReceiptDetailPage' });

const route = useRoute();
const router = useRouter();
const receiptId = computed(() => String(route.query.id || '').trim());
const loading = ref(false);
const saving = ref(false);
const submitting = ref(false);
const err = ref('');
const row = ref<BizRow | null>(null);
const deals = ref<BizRow[]>([]);
const plans = ref<BizRow[]>([]);

const editable = computed(() => canDraftEdit(row.value?.DocStatus));

function planLabel(p: BizRow) {
  return `第${p.PeriodNo}期 ${p.PlanAmount} ${fmtTime(p.PlanDate).slice(0, 10)}`;
}

function onDeal(id: string) {
  if (!row.value) return;
  const hit = deals.value.find((d) => String(d.DealId) === id);
  row.value.DealName = hit?.DealName || '';
  row.value.AccountName = hit?.AccountName || row.value.AccountName;
  loadPlans(id);
}

async function loadPlans(dealId?: string) {
  if (!dealId) {
    plans.value = [];
    return;
  }
  const data = await listPlans(dealId);
  plans.value = sailFail(data) ? [] : asRows(unpackSailResult(data).entity);
}

async function load() {
  const id = receiptId.value;
  row.value = null;
  if (!id) {
    err.value = '缺少回款 id';
    return;
  }
  loading.value = true;
  err.value = '';
  try {
    const [listData, dealData] = await Promise.all([listReceipts(), listDeals()]);
    const packed = unpackSailResult<BizRow[]>(listData);
    if (sailFail(listData)) {
      err.value = packed.message || '加载失败';
      return;
    }
    const hit = asRows(packed.entity).find((x) => String(x.ReceiptId) === id);
    if (!hit) {
      err.value = '未找到回款单';
      return;
    }
    hit.DealId = guidText(hit.DealId);
    hit.PlanId = guidText(hit.PlanId);
    if (hit.ReceivedAt) hit.ReceivedAt = String(hit.ReceivedAt).slice(0, 19);
    row.value = hit;
    deals.value = sailFail(dealData) ? [] : asRows(unpackSailResult(dealData).entity);
    await loadPlans(hit.DealId);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

async function save() {
  if (!row.value) return false;
  if (!guidText(row.value.DealId)) {
    ElMessage.warning('请选择合同');
    return false;
  }
  saving.value = true;
  try {
    const data = await saveReceipt({
      ReceiptId: row.value.ReceiptId,
      DealId: row.value.DealId,
      DealName: row.value.DealName,
      PlanId: row.value.PlanId || null,
      AccountName: row.value.AccountName,
      Amount: row.value.Amount,
      PayWay: row.value.PayWay,
      ReceivedAt: row.value.ReceivedAt || null,
      Remark: row.value.Remark
    });
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return false;
    }
    ElMessage.success('已保存');
    await load();
    return true;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
    return false;
  } finally {
    saving.value = false;
  }
}

async function submit() {
  if (!receiptId.value) return;
  if (editable.value) {
    const ok = await save();
    if (!ok) return;
  }
  submitting.value = true;
  try {
    const data = await submitReceipt(receiptId.value);
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '提交失败');
      return;
    }
    ElMessage.success('已提交审批');
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    submitting.value = false;
  }
}

function goFlow() {
  router.push({ path: '/sail/process-detail', query: { processInstanceId: String(row.value?.ProcInstId) } });
}

watch(receiptId, load, { immediate: true });
</script>

<style scoped>
.biz-page { min-height: 100vh; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: #fff; flex-wrap: wrap; }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__actions { display: flex; gap: 8px; flex-wrap: wrap; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
.head-form { max-width: 720px; background: #fff; padding: 12px; }
</style>
