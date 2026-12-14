<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">合同详情</div>
      <div class="biz-page__actions">
        <el-button @click="router.push(CRM_DEAL_LIST_PATH)">列表</el-button>
        <el-button v-if="deal?.ProcInstId" type="primary" @click="goFlow">流程</el-button>
        <el-button v-if="editable" :loading="saving" type="primary" @click="saveHead">保存</el-button>
        <el-button v-if="editable" type="success" @click="openStartKit">提交审批</el-button>
      </div>
    </header>
    <main v-loading="loading" class="biz-page__main">
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <template v-if="deal">
        <el-tag :type="docStatusType(deal.DocStatus)" class="biz-page__alert">{{ docStatusLabel(deal.DocStatus) }} · {{ deal.DealNo }}</el-tag>
        <el-form label-width="90px" class="head-form" :disabled="!editable">
          <el-form-item label="名称"><el-input v-model="deal.DealName" /></el-form-item>
          <el-form-item label="客户">
            <el-select v-model="deal.AccountId" filterable clearable style="width: 280px" @change="onAccount">
              <el-option v-for="a in accounts" :key="String(a.AccountId)" :label="a.AccountName" :value="String(a.AccountId)" />
            </el-select>
          </el-form-item>
          <el-form-item label="金额"><el-input-number v-model="deal.Amount" :min="0" /></el-form-item>
          <el-form-item label="折扣%"><el-input-number v-model="deal.DiscountPct" :min="0" :max="100" /></el-form-item>
          <el-form-item label="甲方"><el-input v-model="deal.SignPartyA" /></el-form-item>
          <el-form-item label="乙方"><el-input v-model="deal.SignPartyB" /></el-form-item>
          <el-form-item label="备注"><el-input v-model="deal.Remark" type="textarea" :rows="2" /></el-form-item>
        </el-form>

        <div class="line-bar">
          <span>明细</span>
          <el-button v-if="editable" size="small" type="primary" @click="openLine()">加一行</el-button>
        </div>
        <el-table :data="lines" border size="small" empty-text="无明细">
          <el-table-column prop="SkuName" label="产品" min-width="140" />
          <el-table-column prop="Qty" label="数量" width="90" />
          <el-table-column prop="Price" label="单价" width="100" />
          <el-table-column prop="DiscountPct" label="折扣%" width="90" />
          <el-table-column prop="Amount" label="金额" width="110" />
          <el-table-column v-if="editable" label="操作" width="90">
            <template #default="{ row }"><el-button link type="primary" @click="openLine(row)">编辑</el-button></template>
          </el-table-column>
        </el-table>
      </template>
    </main>

    <CrmDealStartDialog
      v-model="startVisible"
      :deal-id="dealId"
      :org-id="String(deal?.OrgId || '')"
      :amount="Number(deal?.Amount ?? 0)"
      @done="onStartDone"
    />

    <el-dialog v-model="lineVisible" title="合同明细" width="480px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="产品">
          <el-select v-model="line.SkuId" filterable clearable style="width: 100%" @change="onSku">
            <el-option v-for="s in skus" :key="String(s.SkuId)" :label="s.SkuName" :value="String(s.SkuId)" />
          </el-select>
        </el-form-item>
        <el-form-item label="名称"><el-input v-model="line.SkuName" /></el-form-item>
        <el-form-item label="数量"><el-input-number v-model="line.Qty" :min="0" /></el-form-item>
        <el-form-item label="单价"><el-input-number v-model="line.Price" :min="0" /></el-form-item>
        <el-form-item label="折扣%"><el-input-number v-model="line.DiscountPct" :min="0" :max="100" /></el-form-item>
        <el-form-item label="备注"><el-input v-model="line.Remark" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="lineVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="saveLine">保存明细</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { asOne, asRows, canDraftEdit, docStatusLabel, docStatusType, guidText, sailFail, type BizRow } from '@sail/api/bizDoc';
import {
  CRM_DEAL_LIST_PATH,
  getDeal,
  listAccounts,
  listDealLines,
  listSkus,
  saveDeal,
  saveDealLine
} from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmDealStartDialog from './CrmDealStartDialog.vue';

defineOptions({ name: 'CrmDealDetailPage' });

const route = useRoute();
const router = useRouter();
const dealId = computed(() => String(route.query.id || '').trim());
const loading = ref(false);
const saving = ref(false);
const err = ref('');
const deal = ref<BizRow | null>(null);
const lines = ref<BizRow[]>([]);
const accounts = ref<BizRow[]>([]);
const skus = ref<BizRow[]>([]);
const lineVisible = ref(false);
const startVisible = ref(false);
const line = reactive<BizRow>({ SkuId: '', SkuName: '', Qty: 1, Price: 0, DiscountPct: 0, Remark: '', SortNo: 1 });

const editable = computed(() => canDraftEdit(deal.value?.DocStatus));

function onAccount(id: string) {
  if (!deal.value) return;
  deal.value.AccountName = accounts.value.find((a) => String(a.AccountId) === id)?.AccountName || '';
}
function onSku(id: string) {
  const hit = skus.value.find((s) => String(s.SkuId) === id);
  if (!hit) return;
  line.SkuName = hit.SkuName;
  line.Price = Number(hit.Price) || line.Price;
}

async function load() {
  const id = dealId.value;
  deal.value = null;
  lines.value = [];
  if (!id) {
    err.value = '缺少合同 id';
    return;
  }
  loading.value = true;
  err.value = '';
  try {
    const [d, ln, ac, sk] = await Promise.all([getDeal(id), listDealLines(id), listAccounts(), listSkus()]);
    const dp = unpackSailResult<BizRow>(d);
    if (sailFail(d)) {
      err.value = dp.message || '加载失败';
      return;
    }
    deal.value = asOne(dp.entity);
    if (deal.value?.AccountId) deal.value.AccountId = String(deal.value.AccountId);
    const lp = unpackSailResult<BizRow[]>(ln);
    lines.value = sailFail(ln) ? [] : asRows(lp.entity);
    accounts.value = sailFail(ac) ? [] : asRows(unpackSailResult(ac).entity);
    skus.value = sailFail(sk) ? [] : asRows(unpackSailResult(sk).entity);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

async function saveHead() {
  if (!deal.value) return false;
  saving.value = true;
  try {
    const data = await saveDeal({
      DealId: deal.value.DealId,
      DealName: deal.value.DealName,
      AccountId: deal.value.AccountId || null,
      AccountName: deal.value.AccountName,
      OppId: deal.value.OppId || null,
      Amount: deal.value.Amount,
      DiscountPct: deal.value.DiscountPct,
      SignPartyA: deal.value.SignPartyA,
      SignPartyB: deal.value.SignPartyB,
      Remark: deal.value.Remark
    });
    const packed = unpackSailResult<BizRow>(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return false;
    }
    ElMessage.success('已保存');
    deal.value = asOne(packed.entity) || deal.value;
    return true;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
    return false;
  } finally {
    saving.value = false;
  }
}

function openLine(row?: BizRow) {
  line.LineId = guidText(row?.LineId) || undefined;
  line.SkuId = guidText(row?.SkuId) || '';
  line.SkuName = row?.SkuName || '';
  line.Qty = Number(row?.Qty ?? 1);
  line.Price = Number(row?.Price ?? 0);
  line.DiscountPct = Number(row?.DiscountPct ?? 0);
  line.Remark = row?.Remark || '';
  line.SortNo = Number(row?.SortNo ?? lines.value.length + 1);
  lineVisible.value = true;
}

async function saveLine() {
  if (!dealId.value) return;
  const qty = Number(line.Qty) || 0;
  const price = Number(line.Price) || 0;
  const discount = Number(line.DiscountPct) || 0;
  const amount = Math.round(qty * price * (1 - discount / 100) * 100) / 100;
  saving.value = true;
  try {
    const body: BizRow = {
      DealId: dealId.value,
      SkuId: line.SkuId || null,
      SkuName: line.SkuName,
      Qty: qty,
      Price: price,
      DiscountPct: discount,
      Amount: amount,
      Remark: line.Remark,
      SortNo: line.SortNo
    };
    if (line.LineId) body.LineId = line.LineId;
    const data = await saveDealLine(body);
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存明细失败');
      return;
    }
    ElMessage.success('明细已保存');
    lineVisible.value = false;
    const ln = await listDealLines(dealId.value);
    lines.value = sailFail(ln) ? lines.value : asRows(unpackSailResult(ln).entity);
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function openStartKit() {
  if (!dealId.value) return;
  if (editable.value) {
    const ok = await saveHead();
    if (!ok) return;
  }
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

function goFlow() {
  router.push({ path: '/sail/process-detail', query: { processInstanceId: String(deal.value?.ProcInstId) } });
}

watch(dealId, load, { immediate: true });
</script>

<style scoped>
.biz-page { min-height: 100vh; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: #fff; flex-wrap: wrap; }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__actions { display: flex; gap: 8px; flex-wrap: wrap; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
.head-form { max-width: 640px; background: #fff; padding: 12px; margin-bottom: 12px; }
.line-bar { display: flex; justify-content: space-between; align-items: center; margin: 8px 0; font-weight: 600; }
</style>
