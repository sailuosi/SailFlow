<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">ERP 单据 · {{ kindTitle }}</div>
      <div class="biz-page__actions">
        <el-button @click="router.push(ERP_MASTERS_PATH)">主数据</el-button>
        <el-select v-model="kind" style="width: 160px" @change="onKind">
          <el-option v-for="k in kinds" :key="k.Kind" :label="k.Title" :value="k.Kind" />
        </el-select>
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="open()">新建草稿</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert title="统一 erp_bill · 按种类提交对应 FormCode。仅草稿可删除。" type="info" show-icon :closable="false" class="biz-page__alert" />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无单据">
        <el-table-column prop="BillNo" label="单号" width="180" />
        <el-table-column prop="Title" label="标题" min-width="140" />
        <el-table-column prop="PartnerName" label="往来" width="140" />
        <el-table-column prop="WhName" label="仓库" width="100" />
        <el-table-column prop="Amount" label="金额" width="100" />
        <el-table-column prop="Qty" label="数量" width="80" />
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
    <el-dialog v-model="visible" title="新建单据草稿" width="520px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="标题"><el-input v-model="form.Title" :placeholder="kindTitle" /></el-form-item>
        <el-form-item label="往来"><el-input v-model="form.PartnerName" /></el-form-item>
        <el-form-item label="仓库"><el-input v-model="form.WhName" /></el-form-item>
        <el-form-item label="金额"><el-input-number v-model="form.Amount" :min="0" /></el-form-item>
        <el-form-item label="数量"><el-input-number v-model="form.Qty" :min="0" /></el-form-item>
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
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { asRows, canDraftEdit, docStatusLabel, docStatusType, sailFail, type BizRow } from '@sail/api/bizDoc';
import {
  ERP_BILL_DETAIL_PATH,
  ERP_KINDS,
  ERP_MASTERS_PATH,
  deleteBill,
  erpKinds,
  listBills,
  saveBill,
  submitBill
} from '@sail/api/erp';
import { unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'ErpBillPage' });

const route = useRoute();
const router = useRouter();

function resolveKindFromRoute() {
  const q = String(route.query.kind || '').toLowerCase();
  if (q) return q;
  const seg = String(route.path || '').split('/').filter(Boolean).pop()?.toLowerCase() || '';
  const map: Record<string, string> = {
    po: 'po',
    so: 'so',
    stock: 'xin',
    pay: 'pay',
    collect: 'collect',
    bills: 'po'
  };
  return map[seg] || 'po';
}

const kind = ref(resolveKindFromRoute());
const kinds = ref(ERP_KINDS.map((x) => ({ ...x })));
const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<BizRow[]>([]);
const visible = ref(false);
const form = reactive({ Title: '', PartnerName: '', WhName: '', Amount: 0, Qty: 1, Remark: '' });

const kindTitle = computed(() => kinds.value.find((k) => k.Kind === kind.value)?.Title || kind.value);

async function loadKinds() {
  try {
    const data = await erpKinds();
    const packed = unpackSailResult<BizRow[]>(data);
    const list = sailFail(data) ? [] : asRows(packed.entity);
    if (list.length) {
      kinds.value = list.map((x) => ({
        Kind: String(x.Kind || '').toLowerCase(),
        Title: String(x.Title || x.Kind || ''),
        FormCode: String(x.FormCode || '')
      }));
    }
  } catch {
    kinds.value = ERP_KINDS.map((x) => ({ ...x }));
  }
  if (!kinds.value.some((k) => k.Kind === kind.value)) kind.value = kinds.value[0]?.Kind || 'po';
}

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listBills(kind.value);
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

function onKind() {
  router.replace({ path: route.path, query: { ...route.query, kind: kind.value } });
  load();
}

function open() {
  form.Title = '';
  form.PartnerName = '';
  form.WhName = '';
  form.Amount = 0;
  form.Qty = 1;
  form.Remark = '';
  visible.value = true;
}

async function create() {
  saving.value = true;
  try {
    const data = await saveBill({
      BillKind: kind.value,
      Title: form.Title || kindTitle.value,
      PartnerName: form.PartnerName,
      WhName: form.WhName,
      Amount: form.Amount,
      Qty: form.Qty,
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
  const data = await submitBill(String(row.BillId));
  const packed = unpackSailResult(data);
  if (sailFail(data)) {
    ElMessage.error(packed.message || '提交失败');
    return;
  }
  ElMessage.success('已提交');
  await load();
}

async function remove(row: BizRow) {
  try {
    await ElMessageBox.confirm('删除该草稿单据？', '确认', { type: 'warning' });
  } catch {
    return;
  }
  const data = await deleteBill(String(row.BillId));
  const packed = unpackSailResult(data);
  if (sailFail(data)) {
    ElMessage.error(packed.message || '删除失败');
    return;
  }
  ElMessage.success('已删除');
  await load();
}

function goDetail(row: BizRow) {
  router.push({ path: ERP_BILL_DETAIL_PATH, query: { id: String(row.BillId), kind: kind.value } });
}
function goFlow(row: BizRow) {
  router.push({ path: '/sail/process-detail', query: { processInstanceId: String(row.ProcInstId) } });
}

watch(
  () => [route.query.kind, route.path],
  () => {
    const next = resolveKindFromRoute();
    if (next && next !== kind.value) {
      kind.value = next;
      load();
    }
  }
);

onMounted(async () => {
  await loadKinds();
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
