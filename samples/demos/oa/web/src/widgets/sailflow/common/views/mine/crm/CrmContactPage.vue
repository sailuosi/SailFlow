<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">联系人</div>
      <div class="biz-page__actions">
        <CrmNav />
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="open()">新建</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无联系人">
        <el-table-column prop="ContactName" label="姓名" min-width="120" />
        <el-table-column prop="Mobile" label="手机" width="140" />
        <el-table-column prop="Title" label="职务" width="120" />
        <el-table-column label="客户" min-width="160">
          <template #default="{ row }">{{ accountName(row.AccountId) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="100" fixed="right">
          <template #default="{ row }"><el-button link type="primary" @click="open(row)">编辑</el-button></template>
        </el-table-column>
      </el-table>
    </main>
    <el-dialog v-model="visible" :title="form.ContactId ? '编辑联系人' : '新建联系人'" width="480px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="姓名" required><el-input v-model="form.ContactName" /></el-form-item>
        <el-form-item label="手机"><el-input v-model="form.Mobile" /></el-form-item>
        <el-form-item label="职务"><el-input v-model="form.Title" /></el-form-item>
        <el-form-item label="客户">
          <el-select v-model="form.AccountId" filterable clearable style="width: 100%">
            <el-option v-for="a in accounts" :key="String(a.AccountId)" :label="a.AccountName" :value="String(a.AccountId)" />
          </el-select>
        </el-form-item>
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
import { listAccounts, listContacts, saveContact } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmNav from './CrmNav.vue';

defineOptions({ name: 'CrmContactPage' });

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<BizRow[]>([]);
const accounts = ref<BizRow[]>([]);
const visible = ref(false);
const form = reactive<BizRow>({ ContactName: '', Mobile: '', Title: '', AccountId: '' });

function accountName(id?: string) {
  const hit = accounts.value.find((a) => String(a.AccountId) === String(id || ''));
  return hit?.AccountName || id || '-';
}

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const [cData, aData] = await Promise.all([listContacts(), listAccounts()]);
    const cPacked = unpackSailResult<BizRow[]>(cData);
    const aPacked = unpackSailResult<BizRow[]>(aData);
    if (sailFail(cData)) {
      err.value = cPacked.message || '加载失败';
      rows.value = [];
    } else {
      rows.value = asRows(cPacked.entity);
    }
    accounts.value = sailFail(aData) ? [] : asRows(aPacked.entity);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

function open(row?: BizRow) {
  form.ContactId = guidText(row?.ContactId) || undefined;
  form.ContactName = row?.ContactName || '';
  form.Mobile = row?.Mobile || '';
  form.Title = row?.Title || '';
  form.AccountId = guidText(row?.AccountId) || '';
  form.OwnerId = row?.OwnerId;
  visible.value = true;
}

async function save() {
  if (!String(form.ContactName || '').trim()) {
    ElMessage.warning('请填写姓名');
    return;
  }
  saving.value = true;
  try {
    const body: BizRow = {
      ContactName: form.ContactName,
      Mobile: form.Mobile,
      Title: form.Title,
      AccountId: form.AccountId || null,
      OwnerId: form.OwnerId
    };
    if (form.ContactId) body.ContactId = form.ContactId;
    const data = await saveContact(body);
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
