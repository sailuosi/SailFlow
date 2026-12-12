<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">产品</div>
      <div class="biz-page__actions">
        <CrmNav />
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="open()">新建</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无产品">
        <el-table-column prop="SkuCode" label="编码" width="140" />
        <el-table-column prop="SkuName" label="名称" min-width="160" />
        <el-table-column prop="Unit" label="单位" width="80" />
        <el-table-column prop="Price" label="单价" width="100" />
        <el-table-column label="状态" width="90">
          <template #default="{ row }">{{ Number(row.Status) === 1 ? '在售' : '停用' }}</template>
        </el-table-column>
        <el-table-column label="操作" width="90" fixed="right">
          <template #default="{ row }"><el-button link type="primary" @click="open(row)">编辑</el-button></template>
        </el-table-column>
      </el-table>
    </main>
    <el-dialog v-model="visible" :title="form.SkuId ? '编辑产品' : '新建产品'" width="480px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="编码"><el-input v-model="form.SkuCode" /></el-form-item>
        <el-form-item label="名称" required><el-input v-model="form.SkuName" /></el-form-item>
        <el-form-item label="单位"><el-input v-model="form.Unit" /></el-form-item>
        <el-form-item label="单价"><el-input-number v-model="form.Price" :min="0" /></el-form-item>
        <el-form-item label="在售"><el-switch v-model="onSale" /></el-form-item>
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
import { asRows, guidText, sailFail, type BizRow } from '@sail/api/bizDoc';
import { listSkus, saveSku } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmNav from './CrmNav.vue';

defineOptions({ name: 'CrmSkuPage' });

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<BizRow[]>([]);
const visible = ref(false);
const onSale = ref(true);
const form = reactive<BizRow>({ SkuCode: '', SkuName: '', Unit: '件', Price: 0, Remark: '' });

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listSkus();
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
  form.SkuId = guidText(row?.SkuId) || undefined;
  form.SkuCode = row?.SkuCode || '';
  form.SkuName = row?.SkuName || '';
  form.Unit = row?.Unit || '件';
  form.Price = Number(row?.Price) || 0;
  form.Remark = row?.Remark || '';
  onSale.value = row ? Number(row.Status) === 1 : true;
  visible.value = true;
}

async function save() {
  if (!String(form.SkuName || '').trim()) {
    ElMessage.warning('请填写名称');
    return;
  }
  saving.value = true;
  try {
    const body: BizRow = {
      SkuCode: form.SkuCode,
      SkuName: form.SkuName,
      Unit: form.Unit,
      Price: form.Price,
      Status: onSale.value ? 1 : 0,
      Remark: form.Remark
    };
    if (form.SkuId) body.SkuId = form.SkuId;
    const data = await saveSku(body);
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
