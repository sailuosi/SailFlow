<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">跟进</div>
      <div class="biz-page__actions">
        <CrmNav />
        <el-input v-model="bizId" placeholder="按 BizId 筛选" clearable style="width: 260px" @clear="load" @keyup.enter="load" />
        <el-button :loading="loading" @click="load">查询</el-button>
        <el-button type="primary" @click="open()">新建</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无跟进">
        <el-table-column label="对象" width="90">
          <template #default="{ row }">{{ kindLabel(row.BizKind) }}</template>
        </el-table-column>
        <el-table-column prop="BizId" label="业务 Id" min-width="180" show-overflow-tooltip />
        <el-table-column prop="Content" label="内容" min-width="200" show-overflow-tooltip />
        <el-table-column label="下次" width="170">
          <template #default="{ row }">{{ fmtTime(row.NextAt) }}</template>
        </el-table-column>
        <el-table-column prop="OwnerName" label="跟进人" width="100" />
        <el-table-column label="操作" width="90" fixed="right">
          <template #default="{ row }"><el-button link type="primary" @click="open(row)">编辑</el-button></template>
        </el-table-column>
      </el-table>
    </main>
    <el-dialog v-model="visible" :title="form.FollowId ? '编辑跟进' : '新建跟进'" width="520px" destroy-on-close>
      <el-form label-width="90px">
        <el-form-item label="对象类型" required>
          <el-select v-model="form.BizKind" style="width: 100%">
            <el-option v-for="k in FOLLOW_KINDS" :key="k.value" :label="k.label" :value="k.value" />
          </el-select>
        </el-form-item>
        <el-form-item label="业务 Id" required><el-input v-model="form.BizId" /></el-form-item>
        <el-form-item label="内容" required><el-input v-model="form.Content" type="textarea" :rows="3" /></el-form-item>
        <el-form-item label="下次跟进">
          <el-date-picker v-model="form.NextAt" type="datetime" value-format="YYYY-MM-DDTHH:mm:ss" />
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
import { asRows, fmtTime, guidText, sailFail, type BizRow } from '@sail/api/bizDoc';
import { FOLLOW_KINDS, listFollows, saveFollow } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmNav from './CrmNav.vue';

defineOptions({ name: 'CrmFollowPage' });

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const bizId = ref('');
const rows = ref<BizRow[]>([]);
const visible = ref(false);
const form = reactive<BizRow>({ BizKind: 'account', BizId: '', Content: '', NextAt: '' });

function kindLabel(kind?: string) {
  return FOLLOW_KINDS.find((x) => x.value === kind)?.label || kind || '-';
}

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listFollows(bizId.value.trim() || undefined);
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
  form.FollowId = guidText(row?.FollowId) || undefined;
  form.BizKind = row?.BizKind || 'account';
  form.BizId = guidText(row?.BizId) || bizId.value || '';
  form.Content = row?.Content || '';
  form.NextAt = row?.NextAt ? String(row.NextAt).slice(0, 19) : '';
  form.OwnerId = row?.OwnerId;
  form.OwnerName = row?.OwnerName;
  visible.value = true;
}

async function save() {
  if (!form.BizKind || !guidText(form.BizId) || !String(form.Content || '').trim()) {
    ElMessage.warning('请填写对象、业务 Id 与内容');
    return;
  }
  saving.value = true;
  try {
    const body: BizRow = {
      BizKind: form.BizKind,
      BizId: form.BizId,
      Content: form.Content,
      NextAt: form.NextAt || null,
      OwnerId: form.OwnerId,
      OwnerName: form.OwnerName
    };
    if (form.FollowId) body.FollowId = form.FollowId;
    const data = await saveFollow(body);
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return;
    }
    ElMessage.success('已保存');
    visible.value = false;
    bizId.value = String(form.BizId);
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
