<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">回款计划</div>
      <div class="biz-page__actions">
        <CrmNav />
        <el-select v-model="dealId" filterable clearable placeholder="按合同筛选" style="width: 240px" @change="load">
          <el-option v-for="d in deals" :key="String(d.DealId)" :label="dealLabel(d)" :value="String(d.DealId)" />
        </el-select>
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="open()">新建</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert title="计划必须挂在合同上（DealId）。" type="info" show-icon :closable="false" class="biz-page__alert" />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无计划">
        <el-table-column label="合同" min-width="180">
          <template #default="{ row }">{{ dealLabel(deals.find((d) => String(d.DealId) === String(row.DealId)) || { DealId: row.DealId }) }}</template>
        </el-table-column>
        <el-table-column prop="PeriodNo" label="期次" width="80" />
        <el-table-column prop="PlanAmount" label="计划金额" width="120" />
        <el-table-column label="计划日" width="140">
          <template #default="{ row }">{{ fmtTime(row.PlanDate).slice(0, 10) }}</template>
        </el-table-column>
        <el-table-column prop="Remark" label="备注" min-width="160" show-overflow-tooltip />
        <el-table-column label="操作" width="90" fixed="right">
          <template #default="{ row }"><el-button link type="primary" @click="open(row)">编辑</el-button></template>
        </el-table-column>
      </el-table>
    </main>
    <el-dialog v-model="visible" :title="form.PlanId ? '编辑计划' : '新建计划'" width="480px" destroy-on-close>
      <el-form label-width="90px">
        <el-form-item label="合同" required>
          <el-select v-model="form.DealId" filterable style="width: 100%">
            <el-option v-for="d in deals" :key="String(d.DealId)" :label="dealLabel(d)" :value="String(d.DealId)" />
          </el-select>
        </el-form-item>
        <el-form-item label="期次"><el-input-number v-model="form.PeriodNo" :min="1" /></el-form-item>
        <el-form-item label="金额"><el-input-number v-model="form.PlanAmount" :min="0" /></el-form-item>
        <el-form-item label="日期">
          <el-date-picker v-model="form.PlanDate" type="date" value-format="YYYY-MM-DD" />
        </el-form-item>
        <el-form-item label="备注"><el-input v-model="form.Remark" type="textarea" :rows="2" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="visible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="save">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import { asRows, fmtTime, guidText, sailFail, type BizRow } from '@sail/api/bizDoc';
import { listDeals, listPlans, savePlan } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmNav from './CrmNav.vue';

defineOptions({ name: 'CrmPlanPage' });

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const dealId = ref('');
const deals = ref<BizRow[]>([]);
const rows = ref<BizRow[]>([]);
const visible = ref(false);
const form = reactive<BizRow>({ DealId: '', PeriodNo: 1, PlanAmount: 0, PlanDate: '', Remark: '' });

function dealLabel(d: BizRow) {
  return String(d.DealName || d.DealNo || d.DealId || '');
}

async function loadDeals() {
  const data = await listDeals();
  const packed = unpackSailResult<BizRow[]>(data);
  deals.value = sailFail(data) ? [] : asRows(packed.entity);
}

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listPlans(dealId.value || undefined);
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

function open(row?: BizRow) {
  form.PlanId = guidText(row?.PlanId) || undefined;
  form.DealId = guidText(row?.DealId) || dealId.value || '';
  form.PeriodNo = Number(row?.PeriodNo) || 1;
  form.PlanAmount = Number(row?.PlanAmount) || 0;
  form.PlanDate = row?.PlanDate ? String(row.PlanDate).slice(0, 10) : '';
  form.Remark = row?.Remark || '';
  visible.value = true;
}

async function save() {
  if (!guidText(form.DealId)) {
    ElMessage.warning('请选择合同');
    return;
  }
  saving.value = true;
  try {
    const body: BizRow = {
      DealId: form.DealId,
      PeriodNo: form.PeriodNo,
      PlanAmount: form.PlanAmount,
      PlanDate: form.PlanDate || null,
      Remark: form.Remark
    };
    if (form.PlanId) body.PlanId = form.PlanId;
    const data = await savePlan(body);
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return;
    }
    ElMessage.success('已保存');
    visible.value = false;
    dealId.value = String(form.DealId);
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

onMounted(async () => {
  await loadDeals();
  await load();
});
</script>

<style scoped>
.biz-page { min-height: 100%; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: #fff; flex-wrap: wrap; }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__actions { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
</style>
