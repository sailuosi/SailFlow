<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">单据详情 · {{ erpKindTitle(bill?.BillKind || kind) }}</div>
      <div class="biz-page__actions">
        <el-button @click="back">列表</el-button>
        <el-button v-if="bill?.ProcInstId" type="primary" @click="goFlow">流程</el-button>
        <el-button v-if="editable" :loading="saving" type="primary" @click="saveHead">保存</el-button>
        <el-button v-if="editable" :loading="submitting" @click="submit">提交审批</el-button>
      </div>
    </header>
    <main v-loading="loading" class="biz-page__main">
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <template v-if="bill">
        <el-tag :type="docStatusType(bill.DocStatus)" class="biz-page__alert">{{ docStatusLabel(bill.DocStatus) }} · {{ bill.BillNo }}</el-tag>
        <el-form label-width="90px" class="head-form" :disabled="!editable">
          <el-form-item label="标题"><el-input v-model="bill.Title" /></el-form-item>
          <el-form-item label="往来"><el-input v-model="bill.PartnerName" /></el-form-item>
          <el-form-item label="仓库"><el-input v-model="bill.WhName" /></el-form-item>
          <el-form-item label="金额"><el-input-number v-model="bill.Amount" :min="0" /></el-form-item>
          <el-form-item label="数量"><el-input-number v-model="bill.Qty" :min="0" /></el-form-item>
          <el-form-item label="备注"><el-input v-model="bill.Remark" type="textarea" :rows="2" /></el-form-item>
        </el-form>
        <div class="line-bar">
          <span>明细</span>
          <el-button v-if="editable" size="small" type="primary" @click="openLine()">加一行</el-button>
        </div>
        <el-table :data="lines" border size="small" empty-text="无明细">
          <el-table-column prop="ItemName" label="物料" min-width="140" />
          <el-table-column prop="Qty" label="数量" width="90" />
          <el-table-column prop="Price" label="单价" width="100" />
          <el-table-column prop="Amount" label="金额" width="110" />
          <el-table-column prop="WhName" label="仓库" width="120" />
          <el-table-column v-if="editable" label="操作" width="90">
            <template #default="{ row }"><el-button link type="primary" @click="openLine(row)">编辑</el-button></template>
          </el-table-column>
        </el-table>
      </template>
    </main>
    <el-dialog v-model="lineVisible" title="单据明细" width="480px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="物料">
          <el-select v-model="line.ItemId" filterable clearable style="width: 100%" @change="onItem">
            <el-option v-for="it in items" :key="String(it.ItemId)" :label="it.ItemName" :value="String(it.ItemId)" />
          </el-select>
        </el-form-item>
        <el-form-item label="名称"><el-input v-model="line.ItemName" /></el-form-item>
        <el-form-item label="数量"><el-input-number v-model="line.Qty" :min="0" /></el-form-item>
        <el-form-item label="单价"><el-input-number v-model="line.Price" :min="0" /></el-form-item>
        <el-form-item label="仓库"><el-input v-model="line.WhName" /></el-form-item>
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
  ERP_BILL_LIST_PATH,
  erpKindTitle,
  erpMasters,
  getBill,
  listBillLines,
  saveBill,
  saveBillLine,
  submitBill
} from '@sail/api/erp';
import { unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'ErpBillDetailPage' });

const route = useRoute();
const router = useRouter();
const billId = computed(() => String(route.query.id || '').trim());
const loading = ref(false);
const saving = ref(false);
const submitting = ref(false);
const err = ref('');
const bill = ref<BizRow | null>(null);
const kind = computed(() => String(route.query.kind || bill.value?.BillKind || 'po'));
const lines = ref<BizRow[]>([]);
const items = ref<BizRow[]>([]);
const lineVisible = ref(false);
const line = reactive<BizRow>({ ItemId: '', ItemName: '', Qty: 1, Price: 0, WhName: '', Remark: '', SortNo: 1 });

const editable = computed(() => canDraftEdit(bill.value?.DocStatus));

function onItem(id: string) {
  const hit = items.value.find((x) => String(x.ItemId) === id);
  if (!hit) return;
  line.ItemName = hit.ItemName;
  line.Price = Number(hit.Price) || line.Price;
}

async function load() {
  const id = billId.value;
  bill.value = null;
  lines.value = [];
  if (!id) {
    err.value = '缺少单据 id';
    return;
  }
  loading.value = true;
  err.value = '';
  try {
    const [b, ln, masters] = await Promise.all([getBill(id), listBillLines(id), erpMasters()]);
    const bp = unpackSailResult<BizRow>(b);
    if (sailFail(b)) {
      err.value = bp.message || '加载失败';
      return;
    }
    bill.value = asOne(bp.entity);
    lines.value = sailFail(ln) ? [] : asRows(unpackSailResult(ln).entity);
    const bag = sailFail(masters) ? {} : asOne<BizRow>(unpackSailResult(masters).entity) || {};
    items.value = asRows(bag.Items);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

async function saveHead() {
  if (!bill.value) return;
  saving.value = true;
  try {
    const data = await saveBill({
      BillId: bill.value.BillId,
      BillKind: bill.value.BillKind,
      Title: bill.value.Title,
      PartnerId: bill.value.PartnerId || null,
      PartnerName: bill.value.PartnerName,
      WhId: bill.value.WhId || null,
      WhName: bill.value.WhName,
      AccountId: bill.value.AccountId || null,
      Amount: bill.value.Amount,
      Qty: bill.value.Qty,
      Remark: bill.value.Remark
    });
    const packed = unpackSailResult<BizRow>(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return;
    }
    ElMessage.success('已保存');
    bill.value = asOne(packed.entity) || bill.value;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

function openLine(row?: BizRow) {
  line.LineId = guidText(row?.LineId) || undefined;
  line.ItemId = guidText(row?.ItemId) || '';
  line.ItemName = row?.ItemName || '';
  line.Qty = Number(row?.Qty ?? 1);
  line.Price = Number(row?.Price ?? 0);
  line.WhName = row?.WhName || bill.value?.WhName || '';
  line.Remark = row?.Remark || '';
  line.SortNo = Number(row?.SortNo ?? lines.value.length + 1);
  lineVisible.value = true;
}

async function saveLine() {
  if (!billId.value) return;
  const qty = Number(line.Qty) || 0;
  const price = Number(line.Price) || 0;
  saving.value = true;
  try {
    const body: BizRow = {
      BillId: billId.value,
      ItemId: line.ItemId || null,
      ItemName: line.ItemName,
      Qty: qty,
      Price: price,
      Amount: Math.round(qty * price * 100) / 100,
      WhName: line.WhName,
      Remark: line.Remark,
      SortNo: line.SortNo
    };
    if (line.LineId) body.LineId = line.LineId;
    const data = await saveBillLine(body);
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存明细失败');
      return;
    }
    ElMessage.success('明细已保存');
    lineVisible.value = false;
    const ln = await listBillLines(billId.value);
    lines.value = sailFail(ln) ? lines.value : asRows(unpackSailResult(ln).entity);
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function submit() {
  if (!billId.value) return;
  submitting.value = true;
  try {
    const data = await submitBill(billId.value);
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '提交失败');
      return;
    }
    ElMessage.success('已提交');
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    submitting.value = false;
  }
}

function back() {
  router.push({ path: ERP_BILL_LIST_PATH, query: { kind: String(bill.value?.BillKind || kind.value) } });
}
function goFlow() {
  router.push({ path: '/sail/process-detail', query: { processInstanceId: String(bill.value?.ProcInstId) } });
}

watch(billId, load, { immediate: true });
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
