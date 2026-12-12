<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">线索</div>
      <div class="biz-page__actions">
        <CrmNav />
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="open()">新建</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert title="无流程。转化为客户后不可再转。" type="info" show-icon :closable="false" class="biz-page__alert" />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无线索">
        <el-table-column prop="LeadName" label="名称" min-width="140" />
        <el-table-column prop="Mobile" label="手机" width="130" />
        <el-table-column prop="Source" label="来源" width="120" />
        <el-table-column prop="OwnerName" label="负责人" width="100" />
        <el-table-column label="已转化" width="90">
          <template #default="{ row }">{{ row.Converted ? '是' : '否' }}</template>
        </el-table-column>
        <el-table-column label="操作" width="180" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="open(row)">编辑</el-button>
            <el-button v-if="!row.Converted" link type="primary" @click="convert(row)">转化</el-button>
          </template>
        </el-table-column>
      </el-table>
    </main>
    <el-dialog v-model="visible" :title="form.LeadId ? '编辑线索' : '新建线索'" width="480px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="名称" required><el-input v-model="form.LeadName" /></el-form-item>
        <el-form-item label="手机"><el-input v-model="form.Mobile" /></el-form-item>
        <el-form-item label="来源"><el-input v-model="form.Source" /></el-form-item>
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
import { convertLead, listLeads, saveLead } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmNav from './CrmNav.vue';

defineOptions({ name: 'CrmLeadPage' });

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<BizRow[]>([]);
const visible = ref(false);
const form = reactive<BizRow>({ LeadName: '', Mobile: '', Source: '', Remark: '' });

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listLeads();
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
  form.LeadId = guidText(row?.LeadId) || undefined;
  form.LeadName = row?.LeadName || '';
  form.Mobile = row?.Mobile || '';
  form.Source = row?.Source || '';
  form.Remark = row?.Remark || '';
  form.OwnerId = row?.OwnerId;
  form.OwnerName = row?.OwnerName;
  form.Converted = row?.Converted;
  form.AccountId = row?.AccountId;
  visible.value = true;
}

async function save() {
  if (!String(form.LeadName || '').trim()) {
    ElMessage.warning('请填写名称');
    return;
  }
  saving.value = true;
  try {
    const body: BizRow = {
      LeadName: form.LeadName,
      Mobile: form.Mobile,
      Source: form.Source,
      Remark: form.Remark,
      OwnerId: form.OwnerId,
      OwnerName: form.OwnerName,
      Converted: !!form.Converted,
      AccountId: form.AccountId || null
    };
    if (form.LeadId) body.LeadId = form.LeadId;
    const data = await saveLead(body);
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

async function convert(row: BizRow) {
  try {
    const data = await convertLead(String(row.LeadId));
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '转化失败');
      return;
    }
    ElMessage.success('已转化为客户');
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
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
